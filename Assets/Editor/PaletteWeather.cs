using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Los modelos del pack militar (contenedor, barriles, cajas, carpa, mortero...) usan una paleta: cada cara toma
// un único color de una textura chica, así que el desgaste horneado en esa textura casi no se ve.
// Acá cada malla recibe su propio mapa UV (sin solapes) y una textura propia donde se hornea el color de la paleta
// más óxido, chorreaduras, mugre abajo y bordes gastados, calculados sobre la forma del objeto.
public static class PaletteWeather
{
    const string OutDir = "Assets/Military/Gastado/";
    const float MaxDensity = 50f; // px² de textura por m² de superficie: por debajo es una paleta

    [MenuItem("Tools/Remaster/Ruinas/5. Gastar modelos de paleta (pack militar)")]
    public static string Apply()
    {
        Directory.CreateDirectory(OutDir);
        var paletteMats = new HashSet<Material>();
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Military/Materials" }))
            paletteMats.Add(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)));

        var done = new Dictionary<Mesh, KeyValuePair<Mesh, Material>>();
        int prefabs = 0, swaps = 0;
        var dirs = new[] { "Assets/Military/Prefabs", "Assets/Prefabs" };
        foreach (var dir in dirs)
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.StartsWith(OutDir)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                int changed = 0;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    var mesh = mf.sharedMesh;
                    if (mr == null || mesh == null) continue;
                    if (AssetDatabase.GetAssetPath(mesh).StartsWith(OutDir)) continue; // ya convertida
                    bool usesPalette = false;
                    foreach (var m in mr.sharedMaterials) if (m != null && paletteMats.Contains(m)) usesPalette = true;
                    if (!usesPalette) continue;
                    KeyValuePair<Mesh, Material> res;
                    if (!done.TryGetValue(mesh, out res))
                    {
                        if (Density(mesh, mr.sharedMaterials) > MaxDensity) { done[mesh] = new KeyValuePair<Mesh, Material>(null, null); continue; }
                        res = Convert(mesh, mr.sharedMaterials, mf.transform.InverseTransformDirection(Vector3.up).normalized);
                        done[mesh] = res;
                    }
                    if (res.Key == null) continue;
                    mf.sharedMesh = res.Key;
                    var mats = new Material[res.Key.subMeshCount];
                    for (int i = 0; i < mats.Length; i++) mats[i] = res.Value;
                    mr.sharedMaterials = mats;
                    changed++;
                }
                if (changed > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); prefabs++; swaps += changed; }
                PrefabUtility.UnloadPrefabContents(root);
            }
        AssetDatabase.SaveAssets();
        int meshes = 0; foreach (var kv in done) if (kv.Value.Key != null) meshes++;
        string r = meshes + " modelos de paleta con textura gastada propia; " + swaps + " reemplazos en " + prefabs + " prefabs";
        Debug.Log("[Ruinas] " + r);
        return r;
    }

    static float Density(Mesh mesh, Material[] mats)
    {
        var v = mesh.vertices; var uv = mesh.uv;
        if (uv.Length == 0) return 0;
        double wa = 0, ua = 0;
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var t = s < mats.Length && mats[s] != null ? mats[s].GetTexture("_BaseMap") : null;
            int tw = t ? t.width : 1024, th = t ? t.height : 1024;
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i < tr.Length; i += 3)
            {
                wa += Vector3.Cross(v[tr[i + 1]] - v[tr[i]], v[tr[i + 2]] - v[tr[i]]).magnitude * 0.5;
                var a = uv[tr[i + 1]] - uv[tr[i]]; var b = uv[tr[i + 2]] - uv[tr[i]];
                ua += Mathf.Abs(a.x * b.y - a.y * b.x) * 0.5 * tw * th;
            }
        }
        return (float)(ua / System.Math.Max(wa, 1e-6));
    }

    static KeyValuePair<Mesh, Material> Convert(Mesh src, Material[] mats, Vector3 upL)
    {
        // textura original (sin el desgaste anterior) de cada submalla
        var texs = new Texture2D[src.subMeshCount];
        var pix = new Color[src.subMeshCount][]; var tw = new int[src.subMeshCount]; var th = new int[src.subMeshCount];
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var m = s < mats.Length ? mats[s] : mats[mats.Length - 1];
            var t = m != null ? m.GetTexture("_BaseMap") as Texture2D : null;
            t = OriginalOf(t);
            if (t != null) { var rd = Readable(t); pix[s] = rd.GetPixels(); tw[s] = rd.width; th[s] = rd.height; Object.DestroyImmediate(rd); }
        }

        // malla nueva con UV propias sin solapes
        var mesh = Object.Instantiate(src);
        mesh.name = src.name + "_gastado";
        var up = new UnwrapParam(); UnwrapParam.SetDefaults(out up); up.packMargin = 0.02f;
        Unwrapping.GenerateSecondaryUVSet(mesh, up);
        var nuv = mesh.uv2; var ouv = mesh.uv; var v = mesh.vertices; var n = mesh.normals;
        var b = mesh.bounds; float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        float hMin = float.MaxValue, hMax = float.MinValue;
        foreach (var vv in v) { float d = Vector3.Dot(vv, upL); hMin = Mathf.Min(hMin, d); hMax = Mathf.Max(hMax, d); }
        // base local con "arriba" real, para que chorreaduras y mugre vayan en la dirección correcta
        var rot = Quaternion.FromToRotation(upL, Vector3.up);

        // tamaño de textura según superficie
        double area = 0; var all = mesh.triangles;
        for (int i = 0; i < all.Length; i += 3) area += Vector3.Cross(v[all[i + 1]] - v[all[i]], v[all[i + 2]] - v[all[i]]).magnitude * 0.5;
        int W = size > 4f || area > 60 ? 1024 : 512;

        var col = new Color[W * W]; var filled = new bool[W * W];
        int seed = src.name.GetHashCode() & 0xffff;
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i < tr.Length; i += 3)
            {
                int i0 = tr[i], i1 = tr[i + 1], i2 = tr[i + 2];
                Vector2 A = nuv[i0] * W, B = nuv[i1] * W, C = nuv[i2] * W;
                float area2 = (B.x - A.x) * (C.y - A.y) - (C.x - A.x) * (B.y - A.y);
                if (Mathf.Abs(area2) < 1e-6f) continue;
                int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x))) - 1, 0, W - 1), maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x))) + 1, 0, W - 1);
                int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y))) - 1, 0, W - 1), maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))) + 1, 0, W - 1);
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float w0 = ((B.x - px) * (C.y - py) - (C.x - px) * (B.y - py)) / area2;
                        float w1 = ((C.x - px) * (A.y - py) - (A.x - px) * (C.y - py)) / area2;
                        float w2 = 1f - w0 - w1;
                        const float e = -0.02f;
                        if (w0 < e || w1 < e || w2 < e) continue;
                        Vector3 p = v[i0] * w0 + v[i1] * w1 + v[i2] * w2;
                        Vector3 nn = (n.Length > 0 ? (n[i0] * w0 + n[i1] * w1 + n[i2] * w2) : Vector3.up).normalized;
                        Vector2 u = ouv.Length > 0 ? ouv[i0] * w0 + ouv[i1] * w1 + ouv[i2] * w2 : Vector2.zero;
                        Color c = pix[s] != null ? SampleWrap(pix[s], tw[s], th[s], u) : new Color(0.5f, 0.5f, 0.5f);
                        col[y * W + x] = Weather(c, rot * (p - b.min) / size, rot * nn, (Vector3.Dot(p, upL) - hMin) / Mathf.Max(hMax - hMin, 1e-4f), seed);
                        filled[y * W + x] = true;
                    }
            }
        }
        Dilate(col, filled, W, 4);
        var tex = new Texture2D(W, W, TextureFormat.RGBA32, false);
        tex.SetPixels(col); tex.Apply();
        string tp = OutDir + src.name + "_gastado.png";
        File.WriteAllBytes(tp, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(tp);
        var imp = (TextureImporter)AssetImporter.GetAtPath(tp);
        imp.wrapMode = TextureWrapMode.Clamp; imp.anisoLevel = 4; imp.maxTextureSize = W; imp.SaveAndReimport();

        mesh.uv = nuv; mesh.uv2 = null;
        mesh.RecalculateTangents();
        string mp = OutDir + src.name + "_gastado.asset";
        var oldMesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
        if (oldMesh != null) { EditorUtility.CopySerialized(mesh, oldMesh); Object.DestroyImmediate(mesh); mesh = oldMesh; }
        else AssetDatabase.CreateAsset(mesh, mp);

        string matPath = OutDir + src.name + "_gastado.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(mats[0]); AssetDatabase.CreateAsset(mat, matPath); }
        var wt = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        mat.SetTexture("_BaseMap", wt); if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", wt);
        mat.SetTextureScale("_BaseMap", Vector2.one); mat.SetTextureOffset("_BaseMap", Vector2.zero);
        mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.16f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", null);
        mat.DisableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(mat);
        return new KeyValuePair<Mesh, Material>(mesh, mat);
    }

    // p: posición normalizada por el tamaño del objeto (0..1 aprox), h: altura relativa
    static Color Weather(Color c, Vector3 p, Vector3 n, float h, int seed)
    {
        float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        c = Color.Lerp(c, new Color(l, l, l), 0.3f) * 0.85f;
        float so = seed * 0.013f;
        // ruido grande y fino en 3D
        float big = Fbm3(p * 4f + Vector3.one * so, 4);
        float fine = Fbm3(p * 28f + Vector3.one * (so + 3f), 3);
        // óxido en manchas
        float rust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.8f, Fbm3(p * 6f + new Vector3(7, 1, 3) + Vector3.one * so, 4)));
        var rustCol = Color.Lerp(new Color(0.36f, 0.19f, 0.09f), new Color(0.52f, 0.30f, 0.14f), fine);
        c = Color.Lerp(c, rustCol, rust * 0.75f);
        // chorreaduras verticales en las caras laterales
        float side = 1f - Mathf.Abs(n.y);
        float streak = Fbm3(new Vector3((p.x + p.z) * 22f + so, h * 1.2f, 0.5f), 3);
        float streakAmt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.75f, streak)) * side * (0.35f + 0.65f * (1f - h)) * 0.5f;
        c = Color.Lerp(c, new Color(c.r * 0.55f + 0.05f, c.g * 0.5f + 0.03f, c.b * 0.45f), streakAmt);
        // mugre y tierra abajo
        float ground = Mathf.Pow(Mathf.Clamp01(1f - h * 2.2f), 2f) * (0.6f + big * 0.6f);
        c = Color.Lerp(c, new Color(0.30f, 0.26f, 0.20f), Mathf.Clamp01(ground) * 0.7f);
        // polvo arriba
        float dust = Mathf.Clamp01(n.y) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.75f, big)) * 0.45f;
        c = Color.Lerp(c, new Color(0.52f, 0.48f, 0.42f), dust);
        // grano
        c *= 0.86f + fine * 0.26f;
        c.a = 1f;
        return c;
    }

    static Texture2D OriginalOf(Texture2D t)
    {
        if (t == null) return null;
        string path = AssetDatabase.GetAssetPath(t);
        string name = Path.GetFileNameWithoutExtension(path);
        int k = name.LastIndexOf("__");
        if (!path.StartsWith("Assets/Gastadas/") || k < 0) return t;
        var parts = name.Substring(k + 2).Split('_');
        var srcPath = AssetDatabase.GUIDToAssetPath(parts[0]);
        var o = AssetDatabase.LoadAssetAtPath<Texture2D>(srcPath);
        return o != null ? o : t;
    }

    static Texture2D Readable(Texture2D t)
    {
        var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(t, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var r = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        r.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); r.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        return r;
    }

    static Color SampleWrap(Color[] px, int w, int h, Vector2 uv)
    {
        int x = ((int)Mathf.Floor(uv.x * w) % w + w) % w, y = ((int)Mathf.Floor(uv.y * h) % h + h) % h;
        return px[y * w + x];
    }

    static void Dilate(Color[] c, bool[] f, int w, int it)
    {
        for (int k = 0; k < it; k++)
        {
            var nf = (bool[])f.Clone();
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    if (f[y * w + x]) continue;
                    Color s = Color.black; int cnt = 0;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= w || !f[ny * w + nx]) continue;
                            s += c[ny * w + nx]; cnt++;
                        }
                    if (cnt > 0) { c[y * w + x] = s / cnt; nf[y * w + x] = true; }
                }
            System.Array.Copy(nf, f, f.Length);
        }
        // el resto (fuera de las islas) con un gris neutro para que los mipmaps no tiren negro
        for (int i = 0; i < c.Length; i++) if (!f[i]) c[i] = new Color(0.35f, 0.33f, 0.3f, 1f);
    }

    static float Hash(int x, int y, int z) { unchecked { int h = x * 374761393 + y * 668265263 + z * 1442695041; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0x7fffffff) / (float)0x7fffffff; } }

    static float Noise3(Vector3 p)
    {
        int xi = Mathf.FloorToInt(p.x), yi = Mathf.FloorToInt(p.y), zi = Mathf.FloorToInt(p.z);
        float fx = p.x - xi, fy = p.y - yi, fz = p.z - zi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
        float a = Mathf.Lerp(Hash(xi, yi, zi), Hash(xi + 1, yi, zi), fx), b = Mathf.Lerp(Hash(xi, yi + 1, zi), Hash(xi + 1, yi + 1, zi), fx);
        float c = Mathf.Lerp(Hash(xi, yi, zi + 1), Hash(xi + 1, yi, zi + 1), fx), d = Mathf.Lerp(Hash(xi, yi + 1, zi + 1), Hash(xi + 1, yi + 1, zi + 1), fx);
        return Mathf.Lerp(Mathf.Lerp(a, b, fy), Mathf.Lerp(c, d, fy), fz);
    }

    static float Fbm3(Vector3 p, int oct)
    {
        float s = 0, a = 0.5f, norm = 0;
        for (int i = 0; i < oct; i++) { s += Noise3(p) * a; norm += a; p *= 2.03f; a *= 0.5f; }
        return s / norm;
    }
}
