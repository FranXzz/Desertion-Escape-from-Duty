using System.IO;
using UnityEditor;
using UnityEngine;

// El personaje (Mixamo) se veía "de plastilina": colores limpios y saturados y bastante brillo.
// Se copian sus materiales (vienen dentro del FBX) a .mat propios con texturas horneadas:
// menos saturación, más oscuro, mugre y polvo con ruido, y casi sin brillo. Las texturas originales no se tocan.
public static class PlayerLookFix
{
    const string Dir = "Assets/Player/Gastado/";

    [MenuItem("Tools/Remaster/Personaje/Ensuciar personaje")]
    public static string Apply()
    {
        Directory.CreateDirectory(Dir);
        var player = GameObject.FindWithTag("Player");
        if (player == null) return "No hay Player en la escena";
        int n = 0;
        foreach (var r in player.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (src == null) continue;
                string path = Dir + src.name + "_gastado.mat";
                var orig = src;
                if (AssetDatabase.GetAssetPath(src).StartsWith(Dir)) orig = null; // ya convertido: se rehace desde su copia
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
                else if (orig != null) m.CopyPropertiesFromMaterial(orig);

                bool transparent = m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT");
                var baseTex = (orig != null ? orig : m).GetTexture("_BaseMap") as Texture2D;
                string srcTexPath = baseTex != null ? AssetDatabase.GetAssetPath(baseTex) : null;
                if (srcTexPath != null && srcTexPath.StartsWith(Dir)) srcTexPath = OriginalOf(srcTexPath);
                if (srcTexPath != null && !transparent)
                {
                    string outTex = Dir + Path.GetFileNameWithoutExtension(srcTexPath) + "_gastado.png";
                    if (!File.Exists(outTex)) Bake(AssetDatabase.LoadAssetAtPath<Texture2D>(srcTexPath), outTex, srcTexPath.GetHashCode());
                    var worn = AssetDatabase.LoadAssetAtPath<Texture2D>(outTex);
                    m.SetTexture("_BaseMap", worn); if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", worn);
                }
                m.SetColor("_BaseColor", new Color(0.86f, 0.85f, 0.83f, m.GetColor("_BaseColor").a));
                m.SetFloat("_Smoothness", transparent ? 0.1f : 0.14f);
                m.SetFloat("_EnvironmentReflections", 0.5f);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1.35f);
                if (m.HasProperty("_SpecColor")) m.SetColor("_SpecColor", new Color(0.08f, 0.08f, 0.08f, 1f));
                EditorUtility.SetDirty(m);
                mats[i] = m; n++;
            }
            Undo.RecordObject(r, "personaje gastado");
            r.sharedMaterials = mats;
        }
        AssetDatabase.SaveAssets();
        string res = n + " materiales del personaje gastados en " + Dir;
        Debug.Log("[Personaje] " + res);
        return res;
    }

    static string OriginalOf(string wornPath)
    {
        string name = Path.GetFileNameWithoutExtension(wornPath).Replace("_gastado", "");
        foreach (var ext in new[] { ".png", ".jpg", ".tga" })
            if (File.Exists("Assets/Player/" + name + ext)) return "Assets/Player/" + name + ext;
        return null;
    }

    static void Bake(Texture2D src, string outPath, int seed)
    {
        int w = src.width, h = src.height;
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = t.GetPixels32();
        var rnd = new System.Random(seed);
        float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
        var dust = new Color(0.46f, 0.41f, 0.34f); // polvo/tierra
        var grime = new Color(0.20f, 0.18f, 0.15f); // mugre oscura
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Color c = px[i];
                float u = (float)x / w, v = (float)y / h;
                // menos saturación y algo más oscuro
                float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                c = Color.Lerp(c, new Color(l, l, l, c.a), 0.32f) * 0.86f;
                // manchas grandes de mugre y polvo
                float big = Fbm(u * 6f + ox, v * 6f + oy, 4);
                float fine = Fbm(u * 40f + oy, v * 40f + ox, 3);
                float grimeAmt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.78f, big)) * 0.45f;
                float dustAmt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.85f, Fbm(u * 9f + 37f, v * 9f + 11f, 4))) * 0.28f;
                c = Color.Lerp(c, new Color(c.r * grime.r * 3f, c.g * grime.g * 3f, c.b * grime.b * 3f), grimeAmt);
                c = Color.Lerp(c, dust * (0.8f + l * 0.4f), dustAmt);
                // grano fino de tela gastada
                c *= 0.9f + fine * 0.2f;
                c.a = px[i].a / 255f;
                px[i] = c;
            }
        t.SetPixels32(px); t.Apply();
        File.WriteAllBytes(outPath, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(outPath);
        var srcImp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(src)) as TextureImporter;
        var imp = (TextureImporter)AssetImporter.GetAtPath(outPath);
        if (srcImp != null) { imp.maxTextureSize = srcImp.maxTextureSize; imp.alphaIsTransparency = srcImp.alphaIsTransparency; }
        imp.SaveAndReimport();
    }

    static float Hash(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff; } }

    static float Noise(float x, float y)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Fbm(float x, float y, int oct)
    {
        float s = 0, a = 0.5f, norm = 0;
        for (int i = 0; i < oct; i++) { s += Noise(x, y) * a; norm += a; x *= 2.03f; y *= 2.03f; a *= 0.5f; }
        return s / norm;
    }
}
