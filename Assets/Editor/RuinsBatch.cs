using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Lote 2: edificios gastados (textura horneada, sin costo en runtime) y terrenos en ruinas
// con vehículos militares para intercalar entre los edificios.
public static class RuinsBatch
{
    const string SK = "Assets/ThirdParty/Sketchfab/";
    const string ACG = "Assets/ThirdParty/ambientCG/";
    const string RuinDir = "Assets/Prefabs/SideContent/Ruinas/";
    const string WornDir = "Assets/Buildings/textures/Gastadas/";
    const float G = 1.6f; // escala del juego respecto del tamaño real

    // ================= Edificios gastados =================

    [MenuItem("Tools/Remaster/Ruinas/1. Gastar edificios")]
    public static void WeatherBuildings()
    {
        Directory.CreateDirectory(WornDir);
        var leaks = new List<Color32[]>(); var leakSizes = new List<int>();
        foreach (var n in new[] { "Leaking004", "Leaking006", "Leaking008", "Leaking010A", "Leaking011A" })
        {
            var col = Find(ACG + n, "_Color"); var op = Find(ACG + n, "_Opacity");
            if (col == null || op == null) continue;
            const int s = 256;
            var c = Read(col, s, s); var o = Read(op, s, s);
            for (int i = 0; i < c.Length; i++) c[i].a = o[i].r;
            leaks.Add(c); leakSizes.Add(s);
        }

        int done = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Buildings/materials" }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if (!mat.name.StartsWith("rus_build")) continue;
            var src = OriginalTexture(mat);
            if (src == null) continue;
            var outPath = WornDir + src.name + "_gastada.png";
            Bake(src, outPath, leaks, mat.name.GetHashCode());
            var worn = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
            mat.SetTexture("_BaseMap", worn);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", worn);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Min(mat.GetFloat("_Smoothness"), 0.12f));
            EditorUtility.SetDirty(mat);
            done++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Ruinas] Texturas gastadas: " + done);
    }

    // ---- Vereda: solo la zona del atlas de calles que usan la vereda y el cordón (no el asfalto) ----
    [MenuItem("Tools/Remaster/Ruinas/4. Gastar vereda")]
    public static void WeatherSidewalk()
    {
        const string matPath = "Assets/Streets/Meshes/Materials/Atlas.mat";
        const string srcPath = "Assets/Streets/Meshes/Textures/atlas.tga";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        var src = AssetDatabase.LoadAssetAtPath<Texture2D>(srcPath);
        int w = src.width, h = src.height;
        var px = Read(src, w, h);
        // UV medidos en la malla Road_Streight: vereda x 0.13-0.19, cordón x 0.126-0.13, ambos en y 0.376-0.5.
        var mask = new bool[w * h];
        for (int y = (int)(0.374f * h); y < (int)(0.5f * h); y++) for (int x = (int)(0.124f * w); x < (int)(0.19f * w); x++) mask[y * w + x] = true;
        // Además, las partes del atlas que usan los bancos de madera, los roadblocks y los carteles de autopista.
        foreach (var dir in new[] { "Assets/Streets/Prefabs/StreetProps/Bench", "Assets/Streets/Prefabs/StreetProps/RoadBlocks", "Assets/Streets/Prefabs/StreetProps/Signs/HighwaySigns" })
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { dir }))
                foreach (var mf in AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>(); var mesh = mf.sharedMesh;
                    if (mr == null || mesh == null) continue;
                    var uv = mesh.uv;
                    for (int s = 0; s < mesh.subMeshCount && s < mr.sharedMaterials.Length; s++)
                        if (mr.sharedMaterials[s] == mat) RasterUV(mask, w, h, uv, mesh.GetTriangles(s));
                }
        mask = Dilate(mask, w, h, 3);
        int x0 = w, x1 = 0, y0 = h, y1 = 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (mask[y * w + x]) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x + 1); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y + 1); }
        int sw = x1 - x0, sh = y1 - y0;
        var sub = new Color32[sw * sh];
        for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++) sub[y * sw + x] = px[(y0 + y) * w + x0 + x];
        Process(sub, sw, sh, LoadLeaks(), 4242);
        for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++) if (mask[(y0 + y) * w + x0 + x]) px[(y0 + y) * w + x0 + x] = sub[y * sw + x];

        // Las caras de los carteles usan otra textura: se gasta entera.
        var signs = AssetDatabase.LoadAssetAtPath<Material>("Assets/Streets/Meshes/Materials/Signs.mat");
        if (signs != null)
        {
            var cur = signs.GetTexture("_BaseMap") as Texture2D;
            var orig = cur != null && AssetDatabase.GetAssetPath(cur).StartsWith(PropWornDir) ? AssetDatabase.LoadAssetAtPath<Texture2D>(SignsSrc) : cur;
            if (orig != null)
            {
                SignsSrc = AssetDatabase.GetAssetPath(orig);
                string sp = PropWornDir + "carteles_gastados.png";
                Bake(orig, sp, LoadLeaks(), 777);
                var ws = AssetDatabase.LoadAssetAtPath<Texture2D>(sp);
                signs.SetTexture("_BaseMap", ws); if (signs.HasProperty("_MainTex")) signs.SetTexture("_MainTex", ws);
                if (signs.HasProperty("_Smoothness")) signs.SetFloat("_Smoothness", Mathf.Min(signs.GetFloat("_Smoothness"), 0.15f));
                EditorUtility.SetDirty(signs);
            }
        }
        Directory.CreateDirectory(PropWornDir);
        const string outPath = PropWornDir + "atlas_calles_vereda_gastada.png";
        Write(src, px, w, h, outPath);
        var worn = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(outPath);
        imp.maxTextureSize = 4096; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        mat.SetTexture("_BaseMap", worn);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", worn);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        Debug.Log("[Ruinas] Vereda gastada (" + sw + "x" + sh + " px del atlas)");
    }

    static string SignsSrc = "Assets/Streets/Meshes/Textures/atlas01.png";

    static void RasterUV(bool[] mask, int w, int h, Vector2[] uv, int[] tri)
    {
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector2 a = Vector2.Scale(uv[tri[i]], new Vector2(w, h)), b = Vector2.Scale(uv[tri[i + 1]], new Vector2(w, h)), c = Vector2.Scale(uv[tri[i + 2]], new Vector2(w, h));
            int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), 0, w - 1), maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), 0, w - 1);
            int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), 0, h - 1), maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))), 0, h - 1);
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    if (Mathf.Abs(area) < 1e-4f) { mask[y * w + x] = true; continue; } // triángulo degenerado: su caja
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((b.x - px) * (c.y - py) - (c.x - px) * (b.y - py)) / area;
                    float w1 = ((c.x - px) * (a.y - py) - (a.x - px) * (c.y - py)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 >= -0.01f && w1 >= -0.01f && w2 >= -0.01f) mask[y * w + x] = true;
                }
        }
    }

    static bool[] Dilate(bool[] m, int w, int h, int r)
    {
        var o = new bool[m.Length];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (!m[y * w + x]) continue;
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < w && ny < h) o[ny * w + nx] = true;
                    }
            }
        return o;
    }

    // ---- Mismo desgaste para autos, obstáculos y objetos (los que brillaban demasiado) ----
    const string PropWornDir = "Assets/Gastadas/";
    static readonly string[] PropRoots = { "Assets/Prefabs/Obstacles", "Assets/Prefabs/SideContent/Veredas", "Assets/Prefabs/SideContent/Ruinas", "Assets/Military/Prefabs" };

    [MenuItem("Tools/Remaster/Ruinas/3. Gastar autos, obstaculos y objetos")]
    public static void WeatherProps()
    {
        Directory.CreateDirectory(PropWornDir);
        var leaks = LoadLeaks();
        var mats = new HashSet<Material>();
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", PropRoots))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    var mp = AssetDatabase.GetAssetPath(m);
                    if (!mp.EndsWith(".mat") || mp.StartsWith("Assets/Buildings") || mp.Contains("/Streets/") || mp.EndsWith("pavement_01.mat")) continue;
                    bool gltf = m.shader.name.Contains("glTF");
                    if (!m.shader.name.StartsWith("Universal Render Pipeline") && !gltf) continue;
                    if (m.name.StartsWith("M_Ground") || m.name == "GroundBackdrop") continue;
                    mats.Add(m);
                }
        }
        var baked = new Dictionary<Texture2D, Texture2D>();
        int n = 0;
        foreach (var m in mats)
        {
            bool isGltf = m.shader.name.Contains("glTF");
            string texProp = isGltf ? "baseColorTexture" : "_BaseMap", colProp = isGltf ? "baseColorFactor" : "_BaseColor";
            var cur = m.GetTexture(texProp) as Texture2D;
            var src = cur != null ? PropOriginal(cur) : null;
            if (src != null)
            {
                Texture2D worn;
                if (!baked.TryGetValue(src, out worn))
                {
                    string guid; long lid;
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src, out guid, out lid);
                    string safe = string.Join("_", src.name.Split(Path.GetInvalidFileNameChars())).Replace("#", "").Replace(" ", "_");
                    string outPath = PropWornDir + safe + "__" + guid + "_" + lid + ".png";
                    Bake(src, outPath, leaks, src.name.GetHashCode());
                    worn = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
                    baked[src] = worn;
                }
                m.SetTexture(texProp, worn);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", worn);
            }
            else
            {
                // Sin textura: solo color, más apagado.
                var c = m.GetColor(colProp); float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                var d = Color.Lerp(c, new Color(l, l, l, c.a), 0.3f) * 0.85f; d.a = c.a;
                m.SetColor(colProp, d);
            }
            // Menos brillo: los que tienen mapa de suavidad la escalan; el resto queda mate.
            if (m.HasProperty("_Smoothness"))
                m.SetFloat("_Smoothness", m.GetTexture("_MetallicGlossMap") != null ? Mathf.Min(m.GetFloat("_Smoothness"), 0.55f) : Mathf.Min(m.GetFloat("_Smoothness"), 0.18f));
            if (isGltf && m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", 1f);
            if (m.HasProperty("_GlossMapScale")) m.SetFloat("_GlossMapScale", Mathf.Min(m.GetFloat("_GlossMapScale"), 0.5f));
            if (m.shader.name.Contains("Simple Lit") && m.HasProperty("_SpecColor"))
            {
                var s = m.GetColor("_SpecColor"); m.SetColor("_SpecColor", new Color(Mathf.Min(s.r, 0.12f), Mathf.Min(s.g, 0.12f), Mathf.Min(s.b, 0.12f), s.a));
            }
            EditorUtility.SetDirty(m);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Ruinas] Materiales gastados: " + n + ", texturas horneadas: " + baked.Count);
    }

    static Texture2D PropOriginal(Texture2D cur)
    {
        var p = AssetDatabase.GetAssetPath(cur);
        if (!p.StartsWith(PropWornDir)) return cur;
        var name = Path.GetFileNameWithoutExtension(p);
        int k = name.LastIndexOf("__");
        if (k < 0) return null;
        var parts = name.Substring(k + 2).Split('_');
        var srcPath = AssetDatabase.GUIDToAssetPath(parts[0]);
        if (parts.Length < 2) return AssetDatabase.LoadAssetAtPath<Texture2D>(srcPath);
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(srcPath))
        {
            string g; long l;
            if (a is Texture2D && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out g, out l) && l.ToString() == parts[1]) return (Texture2D)a;
        }
        return null;
    }

    static List<Color32[]> LoadLeaks()
    {
        var leaks = new List<Color32[]>();
        foreach (var n in new[] { "Leaking004", "Leaking006", "Leaking008", "Leaking010A", "Leaking011A" })
        {
            var col = Find(ACG + n, "_Color"); var op = Find(ACG + n, "_Opacity");
            if (col == null || op == null) continue;
            var c = Read(col, 256, 256); var o = Read(op, 256, 256);
            for (int i = 0; i < c.Length; i++) c[i].a = o[i].r;
            leaks.Add(c);
        }
        return leaks;
    }

    // Si el material ya apunta a la versión gastada, vuelve a partir de la original.
    static Texture2D OriginalTexture(Material mat)
    {
        var t = mat.GetTexture("_BaseMap") as Texture2D;
        if (t == null) return null;
        var p = AssetDatabase.GetAssetPath(t);
        if (!p.StartsWith(WornDir)) return t;
        var origName = Path.GetFileNameWithoutExtension(p).Replace("_gastada", "");
        foreach (var g in AssetDatabase.FindAssets(origName + " t:Texture2D", new[] { "Assets/Buildings/textures" }))
        {
            var q = AssetDatabase.GUIDToAssetPath(g);
            if (!q.StartsWith(WornDir) && Path.GetFileNameWithoutExtension(q) == origName) return AssetDatabase.LoadAssetAtPath<Texture2D>(q);
        }
        return null;
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 144665;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    static float ValueNoise(float x, float y, int seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Fbm(float x, float y, int seed)
    {
        float v = 0, amp = 0.5f;
        for (int o = 0; o < 4; o++) { v += ValueNoise(x, y, seed + o * 31) * amp; x *= 2.03f; y *= 2.03f; amp *= 0.5f; }
        return v / 0.9375f;
    }

    static void Bake(Texture2D src, string outPath, List<Color32[]> leaks, int seed)
    {
        int w = src.width, h = src.height;
        var px = Read(src, w, h);
        Process(px, w, h, leaks, seed);
        Write(src, px, w, h, outPath);
    }

    static void Process(Color32[] px, int w, int h, List<Color32[]> leaks, int seed)
    {
        var rnd = new System.Random(seed);
        var grime = new Color(0.36f, 0.32f, 0.27f);
        var rust = new Color(0.45f, 0.26f, 0.14f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                int i = y * w + x;
                Color c = px[i];
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                // menos saturado y un poco más oscuro
                c = Color.Lerp(c, new Color(lum, lum, lum, c.a), 0.3f);
                c *= 0.86f;
                // manchas de suciedad grandes
                float n = Fbm(u * 6f, v * 6f, seed);
                float dirt = Mathf.SmoothStep(0.42f, 0.78f, n);
                c = Color.Lerp(c, new Color(grime.r * (lum + 0.35f), grime.g * (lum + 0.35f), grime.b * (lum + 0.35f)), dirt * 0.55f);
                // chorreados verticales finos
                float streak = Fbm(u * 70f, v * 2.5f, seed + 7);
                c *= 1f - Mathf.SmoothStep(0.55f, 0.85f, streak) * 0.22f;
                // puntos de óxido
                float r = Fbm(u * 22f, v * 22f, seed + 13);
                c = Color.Lerp(c, rust * (lum + 0.4f), Mathf.SmoothStep(0.7f, 0.85f, r) * 0.45f);
                c.a = px[i].a / 255f;
                px[i] = c;
            }
        }

        // Manchas de humedad (decals de ambientCG) estampadas en multiplicación.
        if (leaks.Count > 0)
        {
            int stamps = Mathf.Max(4, (w * h) / (256 * 256) * 2);
            for (int s = 0; s < stamps; s++)
            {
                var leak = leaks[rnd.Next(leaks.Count)];
                int ls = (int)Mathf.Sqrt(leak.Length);
                int size = (int)(w * (0.12f + (float)rnd.NextDouble() * 0.28f));
                int ox = rnd.Next(w), oy = rnd.Next(h);
                float strength = 0.45f + (float)rnd.NextDouble() * 0.35f;
                for (int yy = 0; yy < size; yy++)
                {
                    int ty = oy + yy; if (ty >= h) break;
                    int sy = yy * ls / size;
                    for (int xx = 0; xx < size; xx++)
                    {
                        int tx = (ox + xx) % w;
                        var l = leak[sy * ls + xx * ls / size];
                        float a = l.a / 255f * strength;
                        if (a <= 0.01f) continue;
                        int i = ty * w + tx;
                        var c = (Color)px[i];
                        var lc = (Color)l;
                        var m = new Color(c.r * lc.r * 1.1f, c.g * lc.g * 1.05f, c.b * lc.b, c.a);
                        px[i] = Color.Lerp(c, m, a);
                    }
                }
            }
        }

    }

    static void Write(Texture2D src, Color32[] px, int w, int h, string outPath)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(outPath);
        var srcImp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(src)) as TextureImporter;
        var imp = (TextureImporter)AssetImporter.GetAtPath(outPath);
        imp.maxTextureSize = srcImp != null ? srcImp.maxTextureSize : 2048; imp.mipmapEnabled = true;
        imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 8;
        if (srcImp != null) { imp.alphaIsTransparency = srcImp.alphaIsTransparency; imp.alphaSource = srcImp.alphaSource; }
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.SaveAndReimport();
    }

    static Texture2D Find(string dir, string key)
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileName(p).Contains(key)) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static Color32[] Read(Texture2D t, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(t, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tmp = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0); tmp.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = tmp.GetPixels32(); Object.DestroyImmediate(tmp); return px;
    }

    // ================= Terrenos en ruinas =================

    static readonly Dictionary<string, string> Glb = new Dictionary<string, string>();

    static GameObject Model(string folder)
    {
        foreach (var g in AssetDatabase.FindAssets("", new[] { SK + folder }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (p.EndsWith(".glb")) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
        }
        throw new System.Exception("No encontré el modelo " + folder);
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    // size > 0: largo horizontal mayor en metros de juego. size < 0: escala directa (-size).
    static GameObject Piece(string folder, Transform parent, float x, float z, float yaw, float size, float y = 0f, float cull = 0.008f)
    {
        var holder = new GameObject(folder);
        holder.transform.SetParent(parent, false);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(Model(folder));
        VarietyBatch.LocalizeMaterials(inst, folder);
        inst.transform.SetParent(holder.transform, false);
        var b = Bounds(inst);
        float k = size > 0 ? size / Mathf.Max(b.size.x, b.size.z) : -size;
        inst.transform.localScale *= k;
        b = Bounds(inst);
        var hp = holder.transform.position;
        inst.transform.position -= new Vector3(b.center.x - hp.x, b.min.y - hp.y, b.center.z - hp.z);
        holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        holder.transform.localPosition = new Vector3(x, y, z);
        var lod = holder.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(cull, holder.GetComponentsInChildren<Renderer>(true)) });
        lod.RecalculateBounds();
        return holder;
    }

    static Material GroundMat()
    {
        const string p = "Assets/ThirdParty/ambientCG/Materials/M_Ground111.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetTexture("_BaseMap", Find(ACG + "Ground111", "_Color"));
        m.SetTextureScale("_BaseMap", new Vector2(6, 6));
        var n = Find(ACG + "Ground111", "_NormalGL");
        if (n != null)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(n));
            if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP");
        }
        m.SetColor("_BaseColor", new Color(0.8f, 0.78f, 0.74f));
        m.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Plot(string name)
    {
        var root = new GameObject(name);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Suelo"; ground.transform.SetParent(root.transform, false);
        ground.transform.localScale = new Vector3(3, 1, 3);
        ground.transform.localPosition = new Vector3(0, 0.01f, 0);
        Object.DestroyImmediate(ground.GetComponent<Collider>());
        ground.GetComponent<MeshRenderer>().sharedMaterial = GroundMat();
        return root;
    }

    static void SandbagWall(Transform parent, float x, float z, float yaw, int len, int rows)
    {
        var wall = new GameObject("MuroBolsas"); wall.transform.SetParent(parent, false);
        wall.transform.localPosition = new Vector3(x, 0, z); wall.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        const float bag = 1.3f; // largo de una bolsa en metros de juego
        for (int r = 0; r < rows; r++)
            for (int i = 0; i < len - (r % 2); i++)
                Piece("sandbag_low_poly", wall.transform, 0f, (i - (len - 1) * 0.5f + (r % 2) * 0.5f) * bag * 0.95f, 90f + (i * 37 % 9 - 4), bag, r * 0.38f, 0.02f);
    }

    static string Save(GameObject root)
    {
        Directory.CreateDirectory(RuinDir);
        var path = RuinDir + root.name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return path;
    }

    // Los terrenos miden 30 x 30; el lado de la calle es +X (x = 15). Los edificios ocupan x 4..13.
    [MenuItem("Tools/Remaster/Ruinas/2. Terrenos en ruinas")]
    public static void BuildRuinPlots()
    {
        GameObject p;

        p = Plot("Ruina_Casa");
        Piece("ruined_house", p.transform, 7f, -2f, 90f, 16f);
        Piece("brick_rubble_pile", p.transform, 10.5f, 6f, 20f, 5f);
        Piece("brick_rubble_pile", p.transform, 2f, -11f, 140f, 6f);
        Piece("destroyed_car_03", p.transform, 11f, -10f, 15f, 5.2f);
        Save(p);

        p = Plot("Ruina_Garajes");
        Piece("garage_block_ruined", p.transform, 2f, 0f, 0f, 26f);
        Piece("t72_low_poly", p.transform, 8.8f, -6f, 165f, 12.5f);
        Piece("sand_pile", p.transform, 9f, 9f, 40f, 9f);
        Save(p);

        p = Plot("Ruina_Checkpoint");
        Piece("checkpoint_barrier", p.transform, 13f, 0f, 90f, 9f);
        Piece("jersey_barrier", p.transform, 12f, -8f, 0f, 2.6f);
        Piece("jersey_barrier", p.transform, 12f, -5.6f, 3f, 2.6f);
        Piece("jersey_barrier", p.transform, 12f, 8.5f, -2f, 2.6f);
        Piece("btr_80", p.transform, 5f, -6f, 25f, 12f);
        Piece("ural_4320", p.transform, 3f, 8f, -10f, 12f);
        Save(p);

        p = Plot("Ruina_Escombros");
        Piece("buildings_destructed", p.transform, -2f, 0f, 0f, 27f);
        Piece("burned_out_cars", p.transform, 11.5f, 7f, 80f, 7f);
        Piece("brick_rubble_pile", p.transform, 12f, -6f, 60f, 5f);
        Save(p);

        p = Plot("Ruina_Convoy");
        Piece("ural_4320", p.transform, 6f, -8f, 5f, 12f);
        Piece("bmd_1k", p.transform, 8f, 6f, -20f, 8.5f);
        Piece("burned_out_cars", p.transform, 10.5f, -0.5f, 0f, 7f);
        for (int i = 0; i < 3; i++) Piece("destroyed_wall", p.transform, -2f, -9f + i * 7f, 90f + i * 20f, 4.5f);
        Piece("brick_rubble_pile", p.transform, 0f, 11f, 10f, 6f);
        Piece("sand_pile", p.transform, -6f, -2f, 0f, 9f);
        Piece("jersey_barrier", p.transform, 12.5f, 10f, 0f, 2.6f);
        Save(p);

        AssetDatabase.SaveAssets();
        Debug.Log("[Ruinas] 5 terrenos en ruinas creados en " + RuinDir);
    }

    public static readonly string[] RuinPlots = { "Ruina_Casa", "Ruina_Garajes", "Ruina_Checkpoint", "Ruina_Escombros", "Ruina_Convoy" };
}
