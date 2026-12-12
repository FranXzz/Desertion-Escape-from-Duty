using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Lote 3: muchos más obstáculos, objetos de vereda y terrenos, combinando todo lo importado
// (Sketchfab, Poly Haven y el pack Military del proyecto).
public static class VarietyBatch
{
    const string ObsDir = "Assets/Prefabs/Obstacles/Variedad/";
    const string DecorDir = "Assets/Prefabs/SideContent/Veredas/";
    const string PlotDir = "Assets/Prefabs/SideContent/Ruinas/";
    const float G = 1.6f;

    // ---------- piezas ----------

    // src: "sk:carpeta" (Sketchfab .glb), "ph:nombre" (Poly Haven), "mil:prefab" (pack Military).
    // size > 0: medida horizontal mayor en metros de juego; size < 0: escala directa.
    // alongZ: gira el objeto para que su lado largo quede a lo largo de la calle.
    static GameObject Piece(string src, Transform parent, float x, float z, float yaw, float size, float y = 0f, bool alongZ = false, float cull = 0.008f)
    {
        var holder = new GameObject(src.Substring(src.IndexOf(':') + 1));
        holder.transform.SetParent(parent, false);
        var inst = Instantiate(src);
        inst.transform.SetParent(holder.transform, false);
        var b = Bounds(inst);
        if (alongZ && b.size.x > b.size.z) { inst.transform.localRotation = Quaternion.Euler(0, 90, 0) * inst.transform.localRotation; b = Bounds(inst); }
        float k = size >= 1000f ? (size - 1000f) / b.size.y : size > 0 ? size / Mathf.Max(b.size.x, b.size.z) : -size;
        inst.transform.localScale *= k;
        b = Bounds(inst);
        var hp = holder.transform.position;
        inst.transform.position -= new Vector3(b.center.x - hp.x, b.min.y - hp.y, b.center.z - hp.z);
        holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        holder.transform.localPosition = new Vector3(x, y, z);
        if (cull > 0)
        {
            var lod = holder.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(cull, holder.GetComponentsInChildren<Renderer>(true)) });
            lod.RecalculateBounds();
        }
        return holder;
    }

    static GameObject Instantiate(string src)
    {
        string kind = src.Substring(0, src.IndexOf(':')), name = src.Substring(src.IndexOf(':') + 1);
        if (kind == "ph")
        {
            // Reusa el armado del lote 1 (material URP y apoyo en el piso) a escala 1.
            var tmp = AssetBatch1.Piece(name, null, Vector3.zero, 0f, 1f);
            var child = tmp.transform.GetChild(0).gameObject;
            child.transform.SetParent(null, true);
            Object.DestroyImmediate(tmp);
            return child;
        }
        GameObject asset = null;
        if (kind == "mil") asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Military/Prefabs/" + name + ".prefab");
        else
            foreach (var g in AssetDatabase.FindAssets("", new[] { "Assets/ThirdParty/Sketchfab/" + name }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith(".glb")) { asset = AssetDatabase.LoadAssetAtPath<GameObject>(p); break; }
            }
        if (asset == null) throw new System.Exception("No encontré " + src);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        if (kind == "sk") LocalizeMaterials(go, name);
        // los prefabs del pack traen colliders propios: se reemplazan por uno ajustado
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        return go;
    }

    // Los materiales de un .glb viven dentro del archivo y no se pueden editar: se copian a .mat
    // (mismo shader de glTFast y mismas texturas) para poder gastarlos y bajarles el brillo.
    public static void LocalizeMaterials(GameObject go, string folder)
    {
        string dir = "Assets/ThirdParty/Sketchfab/" + folder + "/Materiales/";
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || !AssetDatabase.GetAssetPath(m).EndsWith(".glb")) continue;
                string safe = string.Join("_", m.name.Split(Path.GetInvalidFileNameChars())).Replace("#", "");
                string path = dir + safe + ".mat";
                var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (copy == null)
                {
                    Directory.CreateDirectory(dir);
                    copy = new Material(m) { name = safe };
                    AssetDatabase.CreateAsset(copy, path);
                }
                mats[i] = copy;
            }
            r.sharedMaterials = mats;
        }
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static void FitCollider(GameObject holder)
    {
        var b = Bounds(holder);
        var bc = holder.AddComponent<BoxCollider>();
        bc.isTrigger = true; // como los obstáculos originales: el jugador muere al tocarlo, no rebota
        bc.center = holder.transform.InverseTransformPoint(b.center);
        var s = holder.transform.InverseTransformVector(b.size);
        bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
    }

    static void SaveAs(GameObject root, string dir, bool cullRoot)
    {
        Directory.CreateDirectory(dir);
        if (cullRoot && root.GetComponent<LODGroup>() == null)
        {
            // un solo LODGroup para todo el prefab (los de cada pieza se sacan)
            foreach (var l in root.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.012f, root.GetComponentsInChildren<Renderer>(true)) });
            lod.RecalculateBounds();
        }
        PrefabUtility.SaveAsPrefabAsset(root, dir + root.name + ".prefab");
        Object.DestroyImmediate(root);
    }

    // ---------- obstáculos ----------

    const float L = -2.5f, C = 0f, R = 2.5f, Y = 0.19f;
    public static readonly List<string> NewObstacles = new List<string>();

    struct P
    {
        public string s; public float x, z, yaw, size, y; public bool along;
        public P(string s, float x, float z, float yaw, float size, float y = 0f, bool along = false) { this.s = s; this.x = x; this.z = z; this.yaw = yaw; this.size = size; this.y = y; this.along = along; }
    }

    static void Obstacle(string name, float[] lanes, params P[] parts)
    {
        var root = new GameObject(name);
        foreach (var p in parts)
        {
            var h = Piece(p.s, root.transform, p.x, p.z, p.yaw, p.size, Y + p.y, p.along, 0f);
            FitCollider(h);
        }
        foreach (var x in lanes)
        {
            var blk = new GameObject("Bloqueo"); blk.transform.SetParent(root.transform, false);
            blk.transform.localPosition = new Vector3(x, Y + 0.75f, 0f);
            var bb = blk.AddComponent<BoxCollider>(); bb.size = new Vector3(1.7f, 1.5f, 1.2f); bb.isTrigger = true;
        }
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = "Obstacle";
        SaveAs(root, ObsDir, true);
        NewObstacles.Add(name);
    }

    // Fila de bolsas de arena a lo ancho de un carril (rows filas, n bolsas por fila).
    static P[] Bags(float cx, float cz, int n, int rows, float bag = 1.2f)
    {
        var list = new List<P>();
        for (int r = 0; r < rows; r++)
            for (int i = 0; i < n - (r % 2); i++)
                list.Add(new P("sk:sandbag_low_poly", cx + (i - (n - 1) * 0.5f + (r % 2) * 0.5f) * bag * 0.95f, cz + (i % 2) * 0.05f, (i * 37 % 9) - 4, bag, r * 0.36f));
        return list.ToArray();
    }

    static P[] Cat(params object[] items)
    {
        var l = new List<P>();
        foreach (var o in items) { if (o is P) l.Add((P)o); else l.AddRange((P[])o); }
        return l.ToArray();
    }

    const float FreeHalf = 0.85f; // medio ancho que tiene que quedar despejado alrededor del centro de un carril libre

    // Carriles que bloquea un obstáculo según el final del nombre (Izq / Centro / Der y combinaciones).
    public static float[] DeclaredLanes(string name)
    {
        if (!(name.StartsWith("V_") || name.StartsWith("PH_"))) return null;
        string s = name.Substring(name.LastIndexOf('_') + 1);
        var l = new List<float>();
        if (s.Contains("Izq")) l.Add(L);
        if (s.Contains("Centro")) l.Add(C);
        if (s.Contains("Der")) l.Add(R);
        return l.Count > 0 ? l.ToArray() : null;
    }

    // Recorta los colliders que se meten en un carril libre: antes, una barrera del centro un poco
    // girada tenía la caja hasta x=2.17 y mataba al pasar por la derecha.
    [MenuItem("Tools/Remaster/Variedad/5. Recortar colliders a su carril")]
    public static string FitColliders()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var dir in new[] { ObsDir.TrimEnd('/'), "Assets/Prefabs/Obstacles/PolyHaven" })
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var root = PrefabUtility.LoadPrefabContents(path);
                var lanes = DeclaredLanes(root.name);
                if (lanes == null) { PrefabUtility.UnloadPrefabContents(root); continue; }
                var origPos = root.transform.position;
                root.transform.position = new Vector3(0, 0.25f, 0);
                Physics.SyncTransforms();
                int changed = 0;
                foreach (var c in root.GetComponentsInChildren<BoxCollider>())
                {
                    var b = c.bounds; float min = b.min.x, max = b.max.x;
                    foreach (var f in new[] { L, C, R })
                    {
                        if (System.Array.IndexOf(lanes, f) >= 0) continue;
                        if (max > f - FreeHalf && min < f + FreeHalf)
                        {
                            if (b.center.x < f) max = Mathf.Min(max, f - FreeHalf - 0.02f);
                            else min = Mathf.Max(min, f + FreeHalf + 0.02f);
                        }
                    }
                    if (Mathf.Approximately(min, b.min.x) && Mathf.Approximately(max, b.max.x)) continue;
                    var go = c.gameObject; string tag = go.tag;
                    Object.DestroyImmediate(c);
                    changed++;
                    if (max - min < 0.15f) continue;
                    var col = new GameObject(go.name + "_Col"); col.tag = tag == "Untagged" ? "Obstacle" : tag;
                    col.transform.SetParent(root.transform, false);
                    col.transform.position = new Vector3((min + max) * 0.5f, b.center.y, b.center.z);
                    col.transform.rotation = Quaternion.identity;
                    var nb = col.AddComponent<BoxCollider>(); nb.isTrigger = true;
                    var ls = col.transform.lossyScale;
                    nb.size = new Vector3((max - min) / ls.x, b.size.y / ls.y, b.size.z / ls.z);
                }
                root.transform.position = origPos;
                if (changed > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); sb.AppendLine(root.name + ": " + changed + " colliders recortados"); }
                PrefabUtility.UnloadPrefabContents(root);
            }
        AssetDatabase.SaveAssets();
        var r = sb.Length == 0 ? "Ningún collider invadía un carril libre." : sb.ToString();
        Debug.Log("[Variedad] " + r);
        return r;
    }

    [MenuItem("Tools/Remaster/Variedad/1. Obstaculos nuevos")]
    public static void BuildObstacles()
    {
        NewObstacles.Clear();
        Obstacle("V_Checkpoint_IzqCentro", new[] { L, C }, new P("sk:checkpoint_barrier", -1.25f, 0f, 0f, 5f));
        Obstacle("V_Checkpoint_CentroDer", new[] { C, R }, new P("sk:checkpoint_barrier", 1.25f, 0f, 180f, 5f));
        Obstacle("V_AutoDestruido_Centro", new[] { C }, new P("sk:destroyed_car_03", C, 0f, 4f, 5.2f, 0f, true));
        Obstacle("V_AutoDestruido_Izq", new[] { L },
            new P("sk:destroyed_car_03", L - 0.1f, 0f, 176f, 5.2f, 0f, true), new P("sk:brick_rubble_pile", L, -3.6f, 30f, 2.6f));
        Obstacle("V_AutosQuemados_Der", new[] { R }, new P("sk:burned_out_cars", R + 0.2f, 0f, 0f, 4.4f));
        Obstacle("V_Escombros_Centro", new[] { C },
            new P("sk:brick_rubble_pile", C, 0f, 0f, 2.8f), new P("sk:destroyed_wall", C + 0.2f, 1.8f, 90f, 1.8f));
        Obstacle("V_CajasMilitares_Izq", new[] { L },
            new P("mil:box_003", L, 0f, 90f, -1.2f), new P("mil:box_004", L + 0.1f, 0.1f, 80f, -1.2f, 0.94f),
            new P("mil:barrel_001", L - 0.9f, 1.4f, 0f, -1.4f), new P("mil:barrel_002", L + 0.5f, 1.5f, 0f, -1.4f));
        Obstacle("V_Mortero_Der", new[] { R },
            new P("mil:mortar_001", R, 0.6f, 200f, -1.5f), new P("ph:ammo_box", R + 0.6f, -0.6f, 30f, -G), new P("ph:ammo_box", R - 0.5f, -0.9f, 80f, -G));
        Obstacle("V_Contenedor_Izq", new[] { L }, new P("mil:container_001", -2.6f, 0f, 0f, -1f, 0f, true));
        Obstacle("V_Basura_IzqCentro", new[] { L, C },
            new P("ph:trashbag", L - 0.5f, 0f, 0f, -2.2f), new P("ph:trashbag", L + 0.4f, 0.3f, 70f, -2.2f), new P("ph:metal_trash_can", L + 0.1f, -0.9f, 0f, -2f),
            new P("ph:trashbag", C - 0.3f, 0.2f, 140f, -2.2f), new P("ph:trashbag", C + 0.5f, -0.2f, 20f, -2.2f), new P("ph:metal_trash_can", C, 1f, 90f, -2f));
        Obstacle("V_Torreta_Centro", new[] { C }, new P("mil:tank_tower_001", C, 0f, 0f, 3.0f));
        // lote 3: vehículos soviéticos, barreras y carga
        Obstacle("V_UAZ_Centro", new[] { C }, new P("sk:uaz_469", C, 0f, 5f, 5.6f, 0f, true));
        Obstacle("V_Bujanka_Izq", new[] { L }, new P("sk:uaz_452_furgon", -2.7f, 0f, -3f, 6f, 0f, true));
        Obstacle("V_RAF_Der", new[] { R }, new P("sk:raf_furgon_taxi", 2.8f, 0f, -4f, 7.5f, 0f, true));
        Obstacle("V_Jersey_Centro", new[] { C },
            new P("sk:jersey_barrier", C, 0f, 90f, 2.6f), new P("sk:jersey_barrier", C + 0.1f, 1.6f, 86f, 2.6f));
        Obstacle("V_JerseyValla_IzqCentro", new[] { L, C }, new P("sk:jersey_barrier_valla", -1.3f, 0f, 0f, 5.4f));
        Obstacle("V_JerseyValla_CentroDer", new[] { C, R }, new P("sk:jersey_barrier_valla", 1.3f, 0f, 180f, 5.4f));
        Obstacle("V_Volquete_Centro", new[] { C },
            new P("sk:volquete_viejo", C, 0f, 0f, 2.6f), new P("ph:trashbag", C + 1.1f, 1.6f, 40f, -2.2f), new P("ph:trashbag", C - 0.8f, 1.5f, 160f, -2.2f));
        Obstacle("V_Pallets_Izq", new[] { L },
            new P("sk:pila_pallets", L, 0f, 10f, 2.6f), new P("ph:wooden_crate_01", L + 0.4f, 1.9f, 25f, -G));
        Obstacle("V_CajasMadera_Der", new[] { R },
            new P("sk:cajas_madera", R, 0f, 0f, 2.6f), new P("ph:wooden_crate_01", R - 0.6f, 1.4f, 70f, -G), new P("ph:hand_truck", R + 0.9f, 1.3f, 200f, -G));
        Obstacle("V_CalleCerrada_Centro", new[] { C },
            new P("sk:cartel_calle_cerrada", C, 0f, 0f, 1002.6f), new P("sk:jersey_barrier", C, 1.2f, 90f, 2.6f));
        Obstacle("V_Gas_Izq", new[] { L },
            new P("ph:small_lpg_tank", L, 0f, 90f, 1.9f), new P("ph:propane_tank", L + 0.9f, 1.2f, 0f, -2.1f));
        AssetDatabase.SaveAssets();
        Debug.Log("[Variedad] " + NewObstacles.Count + " obstáculos nuevos en " + ObsDir);
    }

    // ---------- vereda ----------

    public static readonly List<string> NewDecor = new List<string>();

    static void Decor(string name, params P[] parts)
    {
        var root = new GameObject(name);
        foreach (var p in parts) Piece(p.s, root.transform, p.x, p.z, p.yaw, p.size, p.y, p.along, 0f);
        SaveAs(root, DecorDir, true);
        NewDecor.Add(name);
    }

    [MenuItem("Tools/Remaster/Variedad/2. Objetos de vereda")]
    public static void BuildDecor()
    {
        NewDecor.Clear();
        Decor("Vereda_ArbolOtono", new P("sk:autumn_tree", 0f, 0f, 0f, 5.5f));
        Decor("Vereda_Pino", new P("sk:spruce_tree", 0f, 0f, 0f, 4.5f));
        Decor("Vereda_Basura", new P("ph:trashbag", 0f, 0f, 0f, -2.2f), new P("ph:trashbag", 0.2f, 0.7f, 90f, -2.2f), new P("ph:metal_trash_can", -0.1f, -0.9f, 0f, -2f));
        Decor("Vereda_Barriles", new P("mil:barrel_001", 0f, 0f, 0f, -1.4f), new P("mil:barrel_003", 0.1f, 0.95f, 0f, -1.4f), new P("mil:barrel_002", -0.2f, 1.9f, 40f, -1.4f));
        Decor("Vereda_Escombros", new P("sk:brick_rubble_pile", 0f, 0f, 0f, 2.2f));
        Decor("Vereda_Municion", new P("ph:ammo_box", 0f, 0f, 90f, -G), new P("ph:metal_jerrycan_green", 0.1f, 0.8f, 10f, -G), new P("ph:metal_jerrycan_green", -0.1f, 1.3f, 80f, -G));
        Decor("Vereda_Guardarrail", new P("sk:guard_rail", 0.4f, 0f, 0f, 6f, 0f, true));
        Decor("Vereda_MuroCaido", new P("sk:destroyed_wall", 0.3f, 0f, 90f, 2.6f));
        Decor("Vereda_Parada1", new P("sk:parada_colectivo_sovietica", 0.2f, 0f, 0f, 6f, 0f, true));
        Decor("Vereda_Parada2", new P("sk:parada_colectivo_urss", 0.2f, 0f, 0f, 6f, 0f, true));
        Decor("Vereda_Senal", new P("sk:senal_transito", -0.2f, 0f, 90f, 1003.6f));
        Decor("Vereda_CartelRuta", new P("sk:cartel_ruta", 0.4f, 0f, 0f, 1008f, 0f, true));
        Decor("Vereda_TachoPallet", new P("sk:tacho_basura_metal", 0f, 0f, 30f, 1.4f), new P("sk:pallet_madera", 0.1f, 1.3f, 10f, 1.4f));
        // bolsas de vereda: una pila a lo largo de la vereda
        AssetDatabase.SaveAssets();
        Debug.Log("[Variedad] " + NewDecor.Count + " objetos de vereda en " + DecorDir);
    }

    // ---------- terrenos ----------

    static GameObject Plot(string name)
    {
        var root = new GameObject(name);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Suelo"; ground.transform.SetParent(root.transform, false);
        ground.transform.localScale = new Vector3(3, 1, 3);
        ground.transform.localPosition = new Vector3(0, 0.01f, 0);
        Object.DestroyImmediate(ground.GetComponent<Collider>());
        ground.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/ambientCG/Materials/M_Ground111.mat");
        return root;
    }

    public static readonly string[] NewPlots = { "Ruina_Campamento", "Ruina_Plaza", "Ruina_Deposito", "Ruina_Parada" };

    [MenuItem("Tools/Remaster/Variedad/3. Terrenos nuevos")]
    public static void BuildPlots()
    {
        var p = Plot("Ruina_Campamento");
        Piece("mil:tent_001", p.transform, 2f, -6f, 90f, -1.5f);
        Piece("mil:radiostation_001", p.transform, -6f, 7f, 0f, -1.3f);
        Piece("mil:table_001", p.transform, 8f, 4f, 15f, -1.4f);
        Piece("mil:box_001", p.transform, 9f, -10f, 10f, -1f);
        Piece("mil:conditioner_001", p.transform, -4f, -12f, 0f, -1.2f);
        Piece("mil:target_001", p.transform, 11.5f, 12f, 80f, -1.3f);
        Piece("mil:tank_001", p.transform, 7f, 10f, 160f, -1.3f);
        Piece("mil:barrel_001", p.transform, 11f, -3f, 0f, -1.4f);
        Piece("mil:barrel_002", p.transform, 11.8f, -2.2f, 0f, -1.4f);
        Piece("sk:jersey_barrier", p.transform, 13f, -6f, 0f, 2.6f);
        Piece("sk:jersey_barrier", p.transform, 13f, -3.6f, 4f, 2.6f);
        SaveAs(p, PlotDir, false);

        p = Plot("Ruina_Plaza");
        Piece("sk:autumn_tree", p.transform, 8f, -9f, 0f, 7f);
        Piece("sk:autumn_tree", p.transform, 2f, 6f, 120f, 8f);
        Piece("sk:autumn_tree", p.transform, -7f, -4f, 240f, 7.5f);
        Piece("sk:spruce_tree", p.transform, 10f, 9f, 0f, 5f);
        Piece("sk:spruce_tree", p.transform, -9f, 10f, 60f, 5.5f);
        Piece("sk:spruce_tree", p.transform, -2f, -12f, 30f, 5f);
        Piece("ph:painted_wooden_bench", p.transform, 11.5f, -2f, 90f, -G);
        Piece("ph:painted_wooden_bench", p.transform, 11.5f, 3f, 90f, -G);
        Piece("sk:destroyed_car_03", p.transform, 3f, -2f, 35f, 5.2f);
        Piece("sk:brick_rubble_pile", p.transform, -3f, 2f, 0f, 4f);
        SaveAs(p, PlotDir, false);

        // Vehículos y contenedores demasiado grandes para ser obstáculos: quedan al costado.
        p = Plot("Ruina_Deposito");
        Piece("sk:contenedor_maritimo", p.transform, -3f, -7f, 0f, 9.5f, 0f, true);
        Piece("sk:contenedor_oxidado", p.transform, -3f, 5f, 4f, 9f, 0f, true);
        Piece("sk:gaz_66_camion", p.transform, 7.5f, -6f, 8f, 9f, 0f, true);
        Piece("sk:bmd_1k", p.transform, 8.5f, 7f, -15f, 8.5f, 0f, true);
        Piece("sk:volquete_viejo", p.transform, 12f, 0.5f, 90f, 3.4f);
        Piece("sk:pila_pallets", p.transform, 1.5f, 13f, 20f, 3f);
        SaveAs(p, PlotDir, false);

        p = Plot("Ruina_Parada");
        Piece("sk:laz_699_colectivo", p.transform, 8.5f, -3f, 4f, 14f, 0f, true);
        Piece("sk:parada_colectivo_sovietica", p.transform, 12.5f, 7f, 0f, 6f, 0f, true);
        Piece("sk:uaz_452_furgon", p.transform, 2f, 9f, 160f, 7f, 0f, true);
        Piece("sk:btr_80", p.transform, -2f, -6f, 15f, 11f, 0f, true);
        Piece("sk:brick_rubble_pile", p.transform, -8f, 8f, 0f, 5f);
        Piece("sk:sand_pile", p.transform, -9f, -12f, 30f, 7f);
        SaveAs(p, PlotDir, false);

        AssetDatabase.SaveAssets();
        Debug.Log("[Variedad] terrenos nuevos en " + PlotDir);
    }

    // ---------- control: cada obstáculo deja al menos un carril libre ----------

    [MenuItem("Tools/Remaster/Variedad/4. Verificar carriles libres")]
    public static string CheckLanes()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Obstacles" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            inst.transform.position = new Vector3(0, 0.25f, 0); inst.transform.rotation = pf.transform.rotation;
            Physics.SyncTransforms();
            int blocked = 0; string lanes = "";
            foreach (var lane in new[] { -2.5f, 0f, 2.5f })
            {
                bool hit = false;
                foreach (var c in inst.GetComponentsInChildren<Collider>())
                {
                    var b = c.bounds;
                    if (b.max.x > lane - 0.56f && b.min.x < lane + 0.56f && b.max.y > 0.5f) { hit = true; break; }
                }
                if (hit) { blocked++; lanes += lane + " "; }
            }
            if (blocked >= 3 || blocked == 0) sb.AppendLine("REVISAR " + pf.name + " carriles bloqueados: " + blocked + " (" + lanes + ")");
            // Los carriles que el nombre declara libres tienen que estarlo con margen (el personaje mide ~0.8 de ancho
            // y además se desplaza al cambiar de carril).
            var declared = DeclaredLanes(pf.name);
            if (declared != null)
                foreach (var lane in new[] { -2.5f, 0f, 2.5f })
                {
                    if (System.Array.IndexOf(declared, lane) >= 0) continue;
                    foreach (var c in inst.GetComponentsInChildren<Collider>())
                    {
                        var b = c.bounds;
                        if (b.max.y > 0.5f && b.max.x > lane - FreeHalf && b.min.x < lane + FreeHalf)
                        { sb.AppendLine("INVADE " + pf.name + " carril libre " + lane + " con " + c.name + " (" + b.min.x.ToString("F2") + ".." + b.max.x.ToString("F2") + ")"); break; }
                    }
                }
            Object.DestroyImmediate(inst);
        }
        var r = sb.Length == 0 ? "Todos los obstáculos dejan al menos un carril libre." : sb.ToString();
        Debug.Log("[Variedad] " + r);
        return r;
    }
}
