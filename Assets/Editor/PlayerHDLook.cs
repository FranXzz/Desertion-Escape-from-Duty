using System.IO;
using UnityEditor;
using UnityEngine;

// Segunda pasada sobre el personaje (Mixamo Ch49), para que se parezca al soldado del menu:
// - Albedo 2K desde los originales 4K: tonos tierra/caqui, contraste local, pliegues oscuros y bordes gastados
//   (sacados de la curvatura del mapa de normales), mugre suave. La piel se calienta y se le saca lo rosado.
// - Mapa de oclusion y de brillo propios (tela mate, piel y correas con algo de brillo).
// - Detalle de trama de tela en mosaico (normal + albedo de detalle de URP), solo en la ropa: nitidez de cerca
//   sin texturas gigantes. Todo queda en Assets/Player/Gastado; los originales no se tocan.
public static class PlayerHDLook
{
    const string Dir = "Assets/Player/Gastado/";
    const int Size = 2048;
    public static bool Rebake;

    [MenuItem("Tools/Remaster/Personaje/Personaje HD (segunda pasada)")]
    public static string Apply()
    {
        var player = GameObject.FindWithTag("Player");
        if (player == null) return "No hay Player en la escena";
        Directory.CreateDirectory(Dir);
        MakeWeave();
        var detN = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "trama_tela_normal.png");
        var detA = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "trama_tela_albedo.png");
        string log = "";
        foreach (var r in player.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.name.Contains("eyelashes")) continue;
                string id = m.name.Contains("body2") ? "Ch49_1001" : "Ch49_1002"; // body2 usa la hoja 1001 (cara, manos, equipo)
                Bake(id);
                var alb = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + id + "_hd_albedo.png");
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + id + "_hd_normal.png");
                var occ = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + id + "_hd_occlusion.png");
                var gls = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + id + "_hd_gloss.png");
                m.SetTexture("_BaseMap", alb); m.SetTexture("_MainTex", alb);
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1.0f); m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_OcclusionMap", occ); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
                m.SetTexture("_MetallicGlossMap", gls); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 0f);
                m.SetFloat("_SmoothnessTextureChannel", 0); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetTexture("_DetailMask", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + id + "_hd_detailmask.png")); // URP lee el alfa: 1 = ropa
                m.SetTexture("_DetailAlbedoMap", detA); m.SetTextureScale("_DetailAlbedoMap", new Vector2(36, 36));
                m.SetTexture("_DetailNormalMap", detN); m.SetFloat("_DetailNormalMapScale", 0.7f); m.SetFloat("_DetailAlbedoMapScale", 1f);
                m.EnableKeyword("_DETAIL_MULX2");
                m.SetColor("_SpecColor", new Color(0.12f, 0.12f, 0.12f, 1));
                EditorUtility.SetDirty(m);
                log += m.name + " ";
            }
        }
        AssetDatabase.SaveAssets();
        return "HD aplicado a " + log;
    }

    // ---------- horneado ----------
    static void Bake(string id)
    {
        if (File.Exists(Dir + id + "_hd_albedo.png") && !Rebake) return;
        int s = Size;
        var A = Down(LoadRaw("Assets/Player/" + id + "_Diffuse.png"), s);
        var N = Down(LoadRaw("Assets/Player/" + id + "_Normal.png"), s);
        int n = s * s;
        var nx = new float[n]; var ny = new float[n]; var lum = new float[n];
        for (int i = 0; i < n; i++) { nx[i] = N[i].r * 2 - 1; ny[i] = N[i].g * 2 - 1; lum[i] = A[i].r * 0.3f + A[i].g * 0.59f + A[i].b * 0.11f; }
        // curvatura: divergencia de la normal (positivo = borde convexo, negativo = pliegue)
        var curv = new float[n];
        for (int y = 2; y < s - 2; y++) for (int x = 2; x < s - 2; x++) { int i = y * s + x; curv[i] = (nx[i + 2] - nx[i - 2]) + (ny[i + 2 * s] - ny[i - 2 * s]); }
        var curvS = Blur(curv, s, 2);
        var cavBig = Blur(curv, s, 12);
        var lumBlur = Blur(lum, s, 10);

        var outA = new Color[n]; var outO = new Color[n]; var outG = new Color[n]; var outD = new Color[n];
        var khaki = new Color(0.66f, 0.57f, 0.40f); var olive = new Color(0.56f, 0.51f, 0.36f);
        var skinTone = new Color(0.78f, 0.60f, 0.48f);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                int i = y * s + x; Color c = A[i]; float l = lum[i];
                float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                float sat = mx > 0.001f ? (mx - mn) / mx : 0;
                bool skin = c.r > c.g * 1.08f && c.r > c.b * 1.12f && l > 0.38f && sat > 0.12f;
                bool black = l < 0.05f;
                // hoja 1001: arriba a la izquierda estan cara, orejas, boca, ojos y manos; ahi no se aplica el tratamiento de ropa
                float yi = 1f - (float)y / s, xi = (float)x / s;
                bool faceSheet = id == "Ch49_1001" && ((xi < 0.42f && yi < 0.49f) || (xi < 0.52f && yi < 0.2f));
                float u = (float)x / s, v = (float)y / s;
                float edge = Mathf.Clamp01(curvS[i] * 2.2f), cav = Mathf.Clamp01(-curvS[i] * 2.2f), cavB = Mathf.Clamp01(-cavBig[i] * 6f);
                Color o;
                if (skin)
                {
                    // piel: menos rosada, mas tostada y algo sucia
                    o = Color.Lerp(c, skinTone * (l * 1.25f), 0.45f) * 0.92f;
                    o = Color.Lerp(o, o * 0.75f, Fbm(u * 30, v * 30, 3) * 0.35f);
                }
                else if (black || faceSheet) o = c;
                else
                {
                    // ropa y equipo: hacia caqui/oliva segun su brillo, con contraste local
                    Color tint = Color.Lerp(olive, khaki, Mathf.InverseLerp(0.15f, 0.45f, l));
                    o = Color.Lerp(c, tint * (l * 1.55f + 0.04f), 0.62f);
                    float local = (l - lumBlur[i]) * 0.9f; o += new Color(local, local, local);
                    o *= 1f - cav * 0.45f - cavB * 0.25f;                              // pliegues y costuras
                    o = Color.Lerp(o, new Color(0.70f, 0.64f, 0.52f) * (0.6f + l), edge * 0.32f); // bordes gastados
                    float dirt = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 0.85f, Fbm(u * 7 + 13, v * 7 + 5, 4)));
                    o = Color.Lerp(o, o * new Color(0.62f, 0.56f, 0.48f), dirt * 0.5f);
                    float dust = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 0.9f, Fbm(u * 11 + 51, v * 11 + 3, 4)));
                    o = Color.Lerp(o, new Color(0.58f, 0.52f, 0.43f), dust * 0.22f);
                }
                o.a = 1; outA[i] = o;
                float ao = 1f - Mathf.Clamp01(cav * 0.6f + cavB * 0.5f);
                outO[i] = new Color(ao, ao, ao, 1);
                float gloss = (skin || faceSheet) ? 0.38f : black ? 0.3f : 0.1f + edge * 0.12f - cav * 0.05f;
                float clothMask = (skin || black || faceSheet) ? 0f : 1f;
                outG[i] = new Color(0, 0, 0, Mathf.Clamp01(gloss)); // R metal, A brillo
                outD[i] = new Color(1, 1, 1, clothMask);
            }
        // normal: la original con mas relieve
        var outN = new Color[n];
        for (int i = 0; i < n; i++)
        {
            Vector3 v = new Vector3(nx[i] * 1.6f, ny[i] * 1.6f, 0); float z2 = 1 - v.x * v.x - v.y * v.y;
            v.z = z2 > 0 ? Mathf.Sqrt(z2) : 0.05f; v.Normalize();
            outN[i] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1);
        }
        Save(outA, s, Dir + id + "_hd_albedo.png", true, false);
        Save(outN, s, Dir + id + "_hd_normal.png", false, true);
        Save(outO, s, Dir + id + "_hd_occlusion.png", false, false);
        Save(outG, s, Dir + id + "_hd_gloss.png", false, false);
        Save(outD, s / 4, Dir + id + "_hd_detailmask.png", false, false, false, outD);
    }

    // trama de tela (sarga) en mosaico de 256: alto -> normal, y una variacion de albedo neutra (0.5 = sin cambio)
    static void MakeWeave()
    {
        if (File.Exists(Dir + "trama_tela_normal.png")) return;
        int s = 256; var h = new float[s * s];
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float a = (x + y) * Mathf.PI * 2 / 8f, b = (x - y) * Mathf.PI * 2 / 32f;
                float hilo = Mathf.Abs(Mathf.Sin(a)) * 0.7f + Mathf.Abs(Mathf.Sin(b)) * 0.3f;
                h[y * s + x] = hilo + (Noise(x * 0.25f, y * 0.25f) - 0.5f) * 0.25f;
            }
        var nm = new Color[s * s]; var al = new Color[s * s];
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float dx = h[y * s + (x + 1) % s] - h[y * s + (x + s - 1) % s];
                float dy = h[((y + 1) % s) * s + x] - h[((y + s - 1) % s) * s + x];
                var v = new Vector3(-dx * 1.2f, -dy * 1.2f, 1).normalized;
                nm[y * s + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1);
                float g = 0.5f + (h[y * s + x] - 0.5f) * 0.12f; al[y * s + x] = new Color(g, g, g, 1);
            }
        Save(nm, s, Dir + "trama_tela_normal.png", false, true, true);
        Save(al, s, Dir + "trama_tela_albedo.png", false, false, true);
    }

    // ---------- utilidades ----------
    static Color[] LoadRaw(string path)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(File.ReadAllBytes(path));
        var p = t.GetPixels(); int w = t.width; Object.DestroyImmediate(t);
        if (w != 4096 && w != 2048) throw new System.Exception(path + " tamaño " + w);
        return p;
    }

    static Color[] Down(Color[] src, int s)
    {
        int w = (int)Mathf.Sqrt(src.Length); if (w == s) return src; int f = w / s; var o = new Color[s * s]; float k = 1f / (f * f);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            { Color c = Color.clear; for (int j = 0; j < f; j++) for (int i = 0; i < f; i++) c += src[(y * f + j) * w + x * f + i]; o[y * s + x] = c * k; }
        return o;
    }

    static float[] Blur(float[] a, int s, int r)
    {
        var t = new float[a.Length]; var o = new float[a.Length]; float k = 1f / (2 * r + 1);
        for (int y = 0; y < s; y++) { float acc = 0; for (int x = -r; x <= r; x++) acc += a[y * s + Mathf.Clamp(x, 0, s - 1)]; for (int x = 0; x < s; x++) { t[y * s + x] = acc * k; acc += a[y * s + Mathf.Min(x + r + 1, s - 1)] - a[y * s + Mathf.Max(x - r, 0)]; } }
        for (int x = 0; x < s; x++) { float acc = 0; for (int y = -r; y <= r; y++) acc += t[Mathf.Clamp(y, 0, s - 1) * s + x]; for (int y = 0; y < s; y++) { o[y * s + x] = acc * k; acc += t[Mathf.Min(y + r + 1, s - 1) * s + x] - t[Mathf.Max(y - r, 0) * s + x]; } }
        return o;
    }

    static void Save(Color[] px, int s, string path, bool srgb, bool normal, bool repeat = false, Color[] full = null)
    {
        if (full != null) px = Down(full, s);
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false, true); t.SetPixels(px); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = srgb; imp.maxTextureSize = Mathf.Max(256, s); imp.mipmapEnabled = true;
        imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.SaveAndReimport();
    }

    static float Hash(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff; } }
    static float Noise(float x, float y)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi), Hash(xi + 1, yi), fx), Mathf.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx), fy);
    }
    static float Fbm(float x, float y, int oct)
    {
        float s = 0, a = 0.5f, norm = 0;
        for (int i = 0; i < oct; i++) { s += Noise(x, y) * a; norm += a; x *= 2.03f; y *= 2.03f; a *= 0.5f; }
        return s / norm;
    }
}
