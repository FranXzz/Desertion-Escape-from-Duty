using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Rehace las latas de bebida energetica de los power-ups x2 (azul) y x4 (violeta):
// malla de lata por torno (cuello angosto, tapa y fondo de metal) y etiqueta propia horneada
// (degrade, franjas diagonales, rayo, "x2"/"x4" y desgaste con raspones). Diseño original, sin marcas.
// Idempotente: se puede correr de nuevo despues de tocar los parametros.
public static class LataEnergetica
{
    const string Carpeta = "Assets/Prefabs/PowerUps/Lata";
    const float R = 0.21f;          // radio del cuerpo (igual que el cilindro viejo)
    const float YCuerpoAbajo = -0.33f, YCuerpoArriba = 0.29f;

    [MenuItem("Tools/Remaster/Latas energeticas")]
    public static void Rehacer()
    {
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Prefabs/PowerUps", "Lata");
        var malla = GuardarMalla();

        var texAzul = GuardarEtiqueta("LataAzul_Etiqueta", "x2",
            new Color(0.03f, 0.16f, 0.55f), new Color(0.10f, 0.42f, 1f), new Color(0.55f, 0.85f, 1f), 11);
        var texVioleta = GuardarEtiqueta("LataVioleta_Etiqueta", "x4",
            new Color(0.20f, 0.04f, 0.42f), new Color(0.55f, 0.18f, 0.95f), new Color(0.95f, 0.70f, 1f), 23);

        var matAzul = PrepararMaterial("Assets/Prefabs/PowerUps/M_PU_LataAzul.mat", texAzul);
        var matVioleta = PrepararMaterial("Assets/Prefabs/PowerUps/M_PU_LataVioleta.mat", texVioleta);
        var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/PowerUps/M_PU_LataMetal.mat");

        ArmarPrefab("Assets/Prefabs/PowerUps/PU_DobleMetros.prefab", malla, matAzul, metal);
        ArmarPrefab("Assets/Prefabs/PowerUps/PU_CuadrupleMetros.prefab", malla, matVioleta, metal);
        AssetDatabase.SaveAssets();
        Debug.Log("Latas energeticas rehechas");
    }

    // ---------- malla ----------

    struct P { public float r, y; public int sub; public P(float r, float y, int sub) { this.r = r; this.y = y; this.sub = sub; } }

    static Mesh GuardarMalla()
    {
        // perfil de abajo hacia arriba; sub 0 = etiqueta, 1 = metal. Se corta en tramos por submalla.
        var tramos = new List<List<P>>
        {
            new List<P> { new P(0f, -0.365f, 1), new P(0.10f, -0.37f, 1), new P(0.15f, -0.385f, 1), new P(0.175f, -0.39f, 1),
                          new P(0.195f, -0.38f, 1), new P(0.207f, -0.36f, 1), new P(R, YCuerpoAbajo, 1) },
            new List<P> { new P(R, YCuerpoAbajo, 0), new P(R, YCuerpoArriba, 0) },
            new List<P> { new P(R, YCuerpoArriba, 1), new P(0.205f, 0.325f, 1), new P(0.19f, 0.355f, 1), new P(0.176f, 0.375f, 1),
                          new P(0.174f, 0.39f, 1), new P(0.18f, 0.398f, 1), new P(0.174f, 0.406f, 1), new P(0.165f, 0.402f, 1),
                          new P(0.16f, 0.39f, 1), new P(0f, 0.392f, 1) },
        };
        const int N = 64;
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
        var tris = new[] { new List<int>(), new List<int>() };
        foreach (var t in tramos)
        {
            int baseIdx = verts.Count;
            for (int i = 0; i < t.Count; i++)
            {
                // normal del perfil: perpendicular a la tangente promedio (hacia afuera)
                Vector2 a = new Vector2(t[Mathf.Max(i - 1, 0)].r, t[Mathf.Max(i - 1, 0)].y);
                Vector2 b = new Vector2(t[Mathf.Min(i + 1, t.Count - 1)].r, t[Mathf.Min(i + 1, t.Count - 1)].y);
                Vector2 tan = (b - a).normalized;
                Vector2 n2 = new Vector2(tan.y, -tan.x); // gira -90: con el perfil subiendo, apunta hacia +r
                float v = t[i].sub == 0 ? Mathf.InverseLerp(YCuerpoAbajo, YCuerpoArriba, t[i].y) : 0.5f;
                for (int j = 0; j <= N; j++)
                {
                    float u = j / (float)N, th = u * Mathf.PI * 2f;
                    float c = Mathf.Cos(th), s = Mathf.Sin(th);
                    verts.Add(new Vector3(c * t[i].r, t[i].y, s * t[i].r));
                    norms.Add(new Vector3(c * n2.x, n2.y, s * n2.x).normalized);
                    uvs.Add(new Vector2(u, v));
                }
            }
            int sub = t[0].sub;
            for (int i = 0; i < t.Count - 1; i++)
                for (int j = 0; j < N; j++)
                {
                    int a = baseIdx + i * (N + 1) + j, b = a + 1, c = a + N + 1, d = c + 1;
                    Tri(verts, norms, tris[sub], a, b, c);
                    Tri(verts, norms, tris[sub], b, d, c);
                }
        }
        var ruta = Carpeta + "/LataMesh.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        bool nueva = m == null;
        if (nueva) m = new Mesh { name = "LataMesh" };
        m.Clear();
        m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs);
        m.subMeshCount = 2; m.SetTriangles(tris[0], 0); m.SetTriangles(tris[1], 1);
        m.RecalculateBounds(); m.RecalculateTangents();
        if (nueva) AssetDatabase.CreateAsset(m, ruta); else EditorUtility.SetDirty(m);
        return m;
    }

    // Agrega el triangulo con la cara hacia afuera (normal de la cara en el sentido de las normales de vertice).
    static void Tri(List<Vector3> v, List<Vector3> n, List<int> lista, int a, int b, int c)
    {
        Vector3 cara = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        if (cara.sqrMagnitude < 1e-12f) return; // degenerado (centro de la tapa)
        if (Vector3.Dot(cara, n[a] + n[b] + n[c]) < 0f) { lista.Add(a); lista.Add(c); lista.Add(b); }
        else { lista.Add(a); lista.Add(b); lista.Add(c); }
    }

    // ---------- etiqueta ----------

    const int W = 1024, H = 512;

    static Texture2D GuardarEtiqueta(string nombre, string texto, Color oscuro, Color medio, Color claro, int semilla)
    {
        var px = new Color[W * H];
        var rnd = new System.Random(semilla);
        float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
        var metal = new Color(0.72f, 0.74f, 0.77f);

        // raspones verticales/diagonales al azar
        var raspones = new List<Vector4>();
        for (int k = 0; k < 45; k++)
        {
            float x0 = (float)rnd.NextDouble() * W, y0 = (float)rnd.NextDouble() * H;
            float ang = Mathf.Lerp(-0.5f, 0.5f, (float)rnd.NextDouble()) + (rnd.NextDouble() < 0.5 ? 0f : Mathf.PI * 0.5f);
            float largo = Mathf.Lerp(15f, 90f, (float)rnd.NextDouble());
            raspones.Add(new Vector4(x0, y0, x0 + Mathf.Cos(ang) * largo, y0 + Mathf.Sin(ang) * largo));
        }

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                // degrade vertical: oscuro abajo, brillante en el medio-alto
                Color col = Color.Lerp(oscuro, medio, Mathf.SmoothStep(0f, 1f, v * 1.4f));
                col = Color.Lerp(col, oscuro, Mathf.SmoothStep(0.7f, 1f, v) * 0.6f);

                // dos franjas diagonales claras que dan la vuelta a la lata (se repiten 2 veces para quedar a los dos lados)
                float diag = Mathf.Repeat(u * 2f + v * 0.55f, 1f);
                if (diag > 0.08f && diag < 0.16f) col = Color.Lerp(col, claro, 0.85f);
                else if (diag > 0.18f && diag < 0.205f) col = Color.Lerp(col, claro, 0.6f);

                // rayo al costado de cada "x2"
                float uLocal = Mathf.Repeat(u * 2f, 1f); // 0..1 dos veces
                if (DentroRayo(new Vector2((uLocal - 0.03f) / 0.16f, (v - 0.12f) / 0.62f))) col = Color.Lerp(claro, Color.white, 0.5f);

                // filetes plateados arriba y abajo
                if ((v > 0.035f && v < 0.055f) || (v > 0.945f && v < 0.965f)) col = metal;
                if (v < 0.035f || v > 0.965f) col = Color.Lerp(col, Color.black, 0.35f);

                // texto grande centrado en cada mitad (frente y dorso)
                float t = TextoDist(texto, new Vector2((uLocal - 0.5f) * W * 0.5f, (v - 0.47f) * H) / (H * 0.3f));
                const float grosor = 0.085f, borde = 0.045f;
                if (t < grosor + borde) col = Color.Lerp(col, new Color(0.05f, 0.05f, 0.08f), 0.85f);
                if (t < grosor) col = Color.white;

                // desgaste: manchas de pintura saltada (ruido) mas fuertes cerca de los bordes, puntitos y raspones
                float n = Mathf.PerlinNoise(ox + u * 14f, oy + v * 7f) * 0.65f + Mathf.PerlinNoise(ox + u * 45f, oy + v * 22f) * 0.35f;
                float borde01 = Mathf.Max(Mathf.SmoothStep(0.18f, 0f, v), Mathf.SmoothStep(0.82f, 1f, v));
                float umbral = Mathf.Lerp(0.8f, 0.64f, borde01);
                if (n > umbral) col = Color.Lerp(col, metal * Mathf.Lerp(0.8f, 1.05f, n), Mathf.Clamp01((n - umbral) * 12f));
                if (Hash(x, y, semilla) > 0.9965f) col = Color.Lerp(col, metal, 0.8f);
                foreach (var r in raspones)
                {
                    float d = DistSeg(new Vector2(x, y), new Vector2(r.x, r.y), new Vector2(r.z, r.w));
                    if (d < 1.2f) { col = Color.Lerp(col, metal, 0.4f * (1.2f - d)); break; }
                }
                // suciedad leve
                float sucio = Mathf.PerlinNoise(ox * 2f + u * 6f, oy * 2f + v * 3f);
                col = Color.Lerp(col, new Color(0.25f, 0.22f, 0.18f), Mathf.Clamp01(sucio - 0.55f) * 0.5f);
                col.a = 1f;
                px[y * W + x] = col;
            }

        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.SetPixels(px); tex.Apply();
        string ruta = Carpeta + "/" + nombre + ".png";
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.wrapModeU = TextureWrapMode.Repeat; imp.wrapModeV = TextureWrapMode.Clamp;
        imp.maxTextureSize = 1024; imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    static readonly Vector2[] Rayo =
    {
        new Vector2(0.45f, 1f), new Vector2(0.95f, 1f), new Vector2(0.62f, 0.6f), new Vector2(0.92f, 0.6f),
        new Vector2(0.15f, 0f), new Vector2(0.42f, 0.46f), new Vector2(0.1f, 0.46f),
    };

    static bool DentroRayo(Vector2 p)
    {
        if (p.x < 0f || p.x > 1f || p.y < 0f || p.y > 1f) return false;
        bool dentro = false;
        for (int i = 0, j = Rayo.Length - 1; i < Rayo.Length; j = i++)
            if ((Rayo[i].y > p.y) != (Rayo[j].y > p.y) &&
                p.x < (Rayo[j].x - Rayo[i].x) * (p.y - Rayo[i].y) / (Rayo[j].y - Rayo[i].y) + Rayo[i].x) dentro = !dentro;
        return dentro;
    }

    // Glifos de trazo (caja de 0.6 x 1, origen abajo-izquierda); "x" es minuscula.
    static readonly Dictionary<char, Vector2[][]> Glifos = new Dictionary<char, Vector2[][]>
    {
        { 'x', new[] { new[] { new Vector2(0.02f, 0f), new Vector2(0.5f, 0.6f) }, new[] { new Vector2(0.02f, 0.6f), new Vector2(0.5f, 0f) } } },
        { '2', new[] { new[] { new Vector2(0.04f, 0.76f), new Vector2(0.14f, 0.93f), new Vector2(0.32f, 1f), new Vector2(0.5f, 0.93f),
                               new Vector2(0.56f, 0.76f), new Vector2(0.5f, 0.58f), new Vector2(0.04f, 0f), new Vector2(0.6f, 0f) } } },
        { '4', new[] { new[] { new Vector2(0.46f, 0f), new Vector2(0.46f, 1f), new Vector2(0f, 0.3f), new Vector2(0.64f, 0.3f) } } },
    };

    // Distancia (en unidades de glifo) al trazo mas cercano del texto, centrado en el origen.
    static float TextoDist(string s, Vector2 p)
    {
        const float avance = 0.72f;
        float ancho = s.Length * avance - (avance - 0.6f);
        p += new Vector2(ancho * 0.5f, 0.5f);
        float d = float.MaxValue;
        for (int k = 0; k < s.Length; k++)
        {
            if (!Glifos.TryGetValue(s[k], out var trazos)) continue;
            Vector2 q = p - new Vector2(k * avance, 0f);
            if (q.x < -0.3f || q.x > 0.95f) continue;
            foreach (var tr in trazos)
                for (int i = 0; i < tr.Length - 1; i++) d = Mathf.Min(d, DistSeg(q, tr[i], tr[i + 1]));
        }
        return d;
    }

    static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
        return Vector2.Distance(p, a + ab * t);
    }

    // ---------- materiales y prefabs ----------

    static Material PrepararMaterial(string ruta, Texture2D etiqueta)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        m.SetTexture("_BaseMap", etiqueta); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Metallic", 0.45f); m.SetFloat("_Smoothness", 0.62f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static readonly string[] Viejos = { "Cuerpo", "AroArriba", "Tapa", "AroAbajo", "Franja", "Texto", "Marca", "TextoAtras", "MarcaAtras" };

    static void ArmarPrefab(string ruta, Mesh malla, Material etiqueta, Material metal)
    {
        var raiz = PrefabUtility.LoadPrefabContents(ruta);
        var modelo = raiz.transform.Find("Modelo");
        var cuerpoViejo = modelo.Find("Cuerpo");
        bool sombraConocida = cuerpoViejo != null;
        var sombra = cuerpoViejo != null ? cuerpoViejo.GetComponent<MeshRenderer>().shadowCastingMode : UnityEngine.Rendering.ShadowCastingMode.On;
        foreach (var n in Viejos) { var t = modelo.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }
        var lata = modelo.Find("Lata");
        if (lata == null)
        {
            lata = new GameObject("Lata", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            lata.SetParent(modelo, false);
            lata.SetSiblingIndex(0);
        }
        lata.localPosition = Vector3.zero; lata.localRotation = Quaternion.identity; lata.localScale = Vector3.one;
        lata.GetComponent<MeshFilter>().sharedMesh = malla;
        var mr = lata.GetComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { etiqueta, metal };
        if (lata.name == "Lata" && sombraConocida) mr.shadowCastingMode = sombra;
        var anilla = modelo.Find("Anilla");
        if (anilla != null) anilla.localPosition = new Vector3(0f, 0.4f, 0.06f);
        PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        PrefabUtility.UnloadPrefabContents(raiz);
    }
}
