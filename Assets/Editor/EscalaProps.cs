using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Achica autos, contenedores y tachos que habian quedado a ~1,5x del tamaño real (el soldado esta a escala real
// y al lado de ellos se veia chico). Cada pieza se escala hasta una altura objetivo (~1,1x lo real), desde el
// piso y hacia el centro de su carril, asi sigue tapando el mismo carril. Los colliders de la pieza la siguen;
// MuroAlto y HitboxSalto achican solo su huella (alto intacto, se juega igual) y Bloqueo no se toca.
// Idempotente: mide la altura actual contra el objetivo, asi que correrlo otra vez no achica de nuevo.
public static class EscalaProps
{
    const float Carril = 2.5f;

    // nombre del objeto hijo -> altura objetivo en metros
    static readonly Dictionary<string, float> Objetivo = new Dictionary<string, float>
    {
        { "Sedan", 1.5f }, { "Sedan2", 1.5f }, { "Sedan_creased", 1.5f }, { "sidan", 1.71f },
        { "minibus", 1.95f }, { "covered_car", 1.47f }, { "destroyed_car_03", 1.1f }, { "burned_out_cars", 1.25f },
        { "uaz_469", 1.86f }, { "uaz_452_furgon", 2.05f }, { "propane_tank", 0.7f }, { "small_lpg_tank", 0.95f },
        { "bus", 2.9f }, { "container_001", 1.65f }, { "volquete_viejo", 1.65f },
        { "trashbag", 0.7f }, { "metal_trash_can", 1.1f }, { "tacho_basura_metal", 1.1f }, { "barrel_002", 1.0f },
    };
    static readonly HashSet<string> Siguen = new HashSet<string> { "police_flasher" }; // van montados sobre el auto

    [MenuItem("Tools/Remaster/Escalar autos y tachos")]
    public static void Correr()
    {
        var log = new System.Text.StringBuilder();
        foreach (var carpeta in new[] { "Assets/Prefabs/Obstacles", "Assets/Prefabs/SideContent/Veredas" })
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { carpeta }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(g);
                var cambios = Prefab(ruta, carpeta.EndsWith("Obstacles"));
                if (cambios != null) log.AppendLine(ruta.Replace("Assets/Prefabs/", "") + ": " + cambios);
            }
        AssetDatabase.SaveAssets();
        Debug.Log("Escalar autos y tachos:\n" + (log.Length > 0 ? log.ToString() : "nada para cambiar"));
    }

    struct Escala { public float f; public Vector3 pivote; }

    static string Prefab(string ruta, bool conCarriles)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        bool tiene = false;
        foreach (Transform t in asset.transform) if (Objetivo.ContainsKey(t.name)) { tiene = true; break; }
        if (!tiene) return null;

        var raiz = PrefabUtility.LoadPrefabContents(ruta);
        var r = raiz.transform;
        var hechos = new Dictionary<string, Escala>();
        Escala principal = default; float mayor = -1f; bool principalHecho = false; // los que siguen al auto solo se mueven si el auto se escalo ahora
        var txt = new List<string>();

        foreach (Transform t in r)
        {
            if (!Objetivo.TryGetValue(t.name, out float alto)) continue;
            var b = BoundsLocal(r, t);
            if (b.size.y < 0.01f) continue;
            float f = alto / (b.size.y * r.localScale.y); // objetivo en metros de mundo (V_Basura tiene la raiz a 0.85)
            float vol = b.size.x * b.size.y * b.size.z;
            bool esMayor = vol > mayor; if (esMayor) { mayor = vol; principalHecho = false; }
            if (Mathf.Abs(f - 1f) < 0.03f) continue; // ya esta
            float px = b.center.x;
            if (conCarriles)
            {
                float esc = r.localScale.x;
                px = Mathf.Clamp(Mathf.Round(b.center.x * esc / Carril), -1f, 1f) * Carril / esc;
            }
            var e = new Escala { f = f, pivote = new Vector3(px, b.min.y, b.center.z) };
            Aplicar(t, e);
            hechos[t.name] = e;
            if (esMayor) { principal = e; principalHecho = true; }
            txt.Add(t.name + " x" + f.ToString("F2"));
        }
        if (hechos.Count == 0) { PrefabUtility.UnloadPrefabContents(raiz); return null; }

        foreach (Transform t in r)
        {
            if (!principalHecho && !t.name.EndsWith("_Col")) continue;
            if (Siguen.Contains(t.name)) Aplicar(t, principal);
            else if (t.name.EndsWith("_Col") && hechos.TryGetValue(t.name.Substring(0, t.name.Length - 4), out var e)) ColliderSigue(t, e, true);
            else if (t.name == "MuroAlto" || t.name == "HitboxSalto") ColliderSigue(t, principal, false);
        }
        var lod = raiz.GetComponent<LODGroup>();
        if (lod != null) lod.RecalculateBounds();
        PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        PrefabUtility.UnloadPrefabContents(raiz);
        return string.Join(", ", txt);
    }

    // Escala uniforme alrededor del pivote (en el espacio de la raiz del prefab).
    static void Aplicar(Transform t, Escala e)
    {
        t.localPosition = e.pivote + (t.localPosition - e.pivote) * e.f;
        t.localScale *= e.f;
    }

    // Collider aparte: se corre y achica su huella con la pieza; si es la forma de la pieza (_Col) tambien el alto.
    static void ColliderSigue(Transform t, Escala e, bool alto)
    {
        var p = t.localPosition;
        var np = e.pivote + (p - e.pivote) * e.f;
        if (!alto) np.y = p.y;
        t.localPosition = np;
        foreach (var bc in t.GetComponents<BoxCollider>())
        {
            var s = bc.size; var c = bc.center;
            bc.size = new Vector3(s.x * e.f, alto ? s.y * e.f : s.y, s.z * e.f);
            bc.center = new Vector3(c.x * e.f, alto ? c.y * e.f : c.y, c.z * e.f);
        }
    }

    static Bounds BoundsLocal(Transform raiz, Transform t)
    {
        var b = new Bounds(); bool primero = true;
        var m = raiz.worldToLocalMatrix;
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds; var lw = m * mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var w = lw.MultiplyPoint3x4(c);
                if (primero) { b = new Bounds(w, Vector3.zero); primero = false; } else b.Encapsulate(w);
            }
        }
        return b;
    }

    // ---------- arreglos puntuales (16/12) ----------

    const string Escombros = "Assets/Prefabs/Obstacles/Variedad/V_Escombros_Centro.prefab";
    const string Gas = "Assets/Prefabs/Obstacles/Variedad/V_Gas_Izq.prefab";

    // Las dos garrafas (ya a tamaño normal) pasan al obstaculo del arco con escombros, adelante a los costados.
    // V_Gas_Izq queda como la misma composicion en el carril izquierdo (la lista de obstaculos de Game lo sigue usando).
    [MenuItem("Tools/Remaster/Obstaculos/Juntar garrafas con el arco")]
    public static void JuntarGarrafas()
    {
        var esc = PrefabUtility.LoadPrefabContents(Escombros);
        if (esc.transform.Find("small_lpg_tank") == null)
        {
            var gas = PrefabUtility.LoadPrefabContents(Gas);
            Copiar(gas.transform.Find("small_lpg_tank"), esc.transform, new Vector3(-0.95f, 0.19f, -0.9f), 70f);
            Copiar(gas.transform.Find("propane_tank"), esc.transform, new Vector3(1.0f, 0.19f, -0.7f), 15f);
            PrefabUtility.UnloadPrefabContents(gas);
            var lod = esc.GetComponent<LODGroup>(); if (lod != null) RehacerLOD(lod);
            PrefabUtility.SaveAsPrefabAsset(esc, Escombros);
        }
        PrefabUtility.UnloadPrefabContents(esc);

        // V_Gas_Izq = copia de V_Escombros_Centro corrida al carril izquierdo
        var nuevo = PrefabUtility.LoadPrefabContents(Gas);
        for (int i = nuevo.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(nuevo.transform.GetChild(i).gameObject);
        var fuente = PrefabUtility.LoadPrefabContents(Escombros);
        foreach (Transform t in fuente.transform)
        {
            var c = Object.Instantiate(t.gameObject, nuevo.transform);
            c.name = t.name;
            c.transform.localPosition = t.localPosition + new Vector3(-Carril, 0f, 0f);
        }
        PrefabUtility.UnloadPrefabContents(fuente);
        var lod2 = nuevo.GetComponent<LODGroup>(); if (lod2 != null) RehacerLOD(lod2);
        PrefabUtility.SaveAsPrefabAsset(nuevo, Gas);
        PrefabUtility.UnloadPrefabContents(nuevo);
        AssetDatabase.SaveAssets();
        Debug.Log("Garrafas juntadas con el arco (V_Escombros_Centro y V_Gas_Izq)");
    }

    static void Copiar(Transform t, Transform padre, Vector3 pos, float giroY)
    {
        if (t == null) return;
        var c = Object.Instantiate(t.gameObject, padre);
        c.name = t.name;
        c.transform.localPosition = pos;
        c.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
    }

    // el LODGroup apuntaba a renderers que se borraron: un solo LOD con todos los renderers nuevos
    static void RehacerLOD(LODGroup lod)
    {
        var viejos = lod.GetLODs();
        float corte = viejos.Length > 0 ? viejos[viejos.Length - 1].screenRelativeTransitionHeight : 0.01f;
        lod.SetLODs(new[] { new LOD(corte, lod.GetComponentsInChildren<Renderer>()) });
        lod.RecalculateBounds();
    }

    // Los montones de escombros tienen el borde levantado: se hunden hasta que el 5% mas bajo de la malla toque el piso.
    [MenuItem("Tools/Remaster/Obstaculos/Apoyar escombros")]
    public static void ApoyarEscombros()
    {
        var log = new System.Text.StringBuilder();
        foreach (var carpeta in new[] { "Assets/Prefabs/Obstacles", "Assets/Prefabs/SideContent/Veredas" })
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { carpeta }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(g);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (asset.transform.Find("brick_rubble_pile") == null) continue;
                var raiz = PrefabUtility.LoadPrefabContents(ruta);
                float piso = carpeta.EndsWith("Obstacles") ? 0.19f : 0f;
                bool cambio = false;
                foreach (Transform t in raiz.transform)
                {
                    if (t.name != "brick_rubble_pile") continue;
                    float p5 = Percentil5(raiz.transform, t);
                    float dy = piso - p5;
                    if (Mathf.Abs(dy) < 0.01f) continue;
                    t.localPosition += new Vector3(0f, dy / raiz.transform.localScale.y, 0f);
                    cambio = true; log.AppendLine(ruta.Replace("Assets/Prefabs/", "") + ": " + dy.ToString("F2") + " m");
                }
                if (cambio) PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
                PrefabUtility.UnloadPrefabContents(raiz);
            }
        AssetDatabase.SaveAssets();
        Debug.Log("Apoyar escombros:\n" + log);
    }

    static float Percentil5(Transform raiz, Transform t)
    {
        var ys = new List<float>();
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) ys.Add(m.MultiplyPoint3x4(v).y);
        }
        if (ys.Count == 0) return 0f;
        ys.Sort();
        return ys[ys.Count / 20];
    }
}
