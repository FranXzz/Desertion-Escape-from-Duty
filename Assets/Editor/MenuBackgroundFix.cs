using System.IO;
using UnityEditor;
using UnityEngine;

// Saca el rectangulo borroso que quedo en MenuFondo.png donde se borro el titulo viejo.
// El primer plano de la izquierda (donde estaba el rectangulo y van los botones) se funde en sombra con grano,
// asi no queda ningun borde.
// Trabaja siempre desde MenuFondo_original.png (copia que se guarda la primera vez).
public static class MenuBackgroundFix
{
    const string FondoPath = "Assets/Imgs/MenuFondo.png";
    const string OriginalBackup = "Assets/Imgs/MenuFondo_original.png";

    // rectangulo borroso, en pixeles de MenuFondo (origen arriba a la izquierda)
    public static int BoxX0 = 40, BoxX1 = 768, BoxY0 = 484, BoxY1 = 652;
    public static float FadeTop = 420, FadeFull = 540, FadeRight0 = 735, FadeRight1 = 772;

    [MenuItem("Tools/Remaster/Menu/Fondo sin titulo borrado")]
    public static void Run() { Debug.Log(Fix()); }

    public static string Fix()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string fondoAbs = Path.Combine(root, FondoPath), backupAbs = Path.Combine(root, OriginalBackup);
        if (!File.Exists(backupAbs)) File.Copy(fondoAbs, backupAbs);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false); tex.LoadImage(File.ReadAllBytes(backupAbs));
        int w = tex.width, h = tex.height; var src = tex.GetPixels(); var dst = (Color[])src.Clone();
        System.Func<int, int, Color> P = (x, y) => src[(h - 1 - Mathf.Clamp(y, 0, h - 1)) * w + Mathf.Clamp(x, 0, w - 1)];

        // color de sombra: promedio de la franja de abajo de todo (suelo oscuro)
        Color dark = Color.clear; int dn = 0;
        for (int y = h - 40; y < h - 4; y += 2) for (int x = 60; x < 720; x += 2) { dark += P(x, y); dn++; }
        dark /= dn; dark.a = 1;

        double g = 0; int n = 0;
        for (int y = h - 60; y < h - 10; y += 2) for (int x = 100; x < 700; x += 2) { float d = P(x, y).g - (P(x - 1, y).g + P(x + 1, y).g) * 0.5f; g += d * d; n++; }
        float grain = (float)System.Math.Sqrt(g / n) * 0.8f;
        var rnd = new System.Random(11);

        // el suelo del primer plano se funde en sombra: arriba de la calle queda la imagen, abajo a la izquierda todo oscuro
        for (int y = 380; y < h; y++)
            for (int x = 0; x < 800; x++)
            {
                float wy = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FadeTop, FadeFull, y));
                float wx = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FadeRight0, FadeRight1, x)); // el soldado empieza en x~775
                float wgt = wy * wx;
                if (wgt <= 0) continue;
                float nz = (float)((rnd.NextDouble() - 0.5) * 2.0 * grain);
                var c = new Color(dark.r + nz, dark.g + nz, dark.b + nz, 1);
                int i = (h - 1 - y) * w + x;
                dst[i] = Color.Lerp(src[i], c, wgt);
            }        var outTex = new Texture2D(w, h, TextureFormat.RGB24, false); outTex.SetPixels(dst); outTex.Apply();
        File.WriteAllBytes(fondoAbs, outTex.EncodeToPNG());
        AssetDatabase.ImportAsset(FondoPath);
        return "ok grain=" + grain.ToString("F3");
    }

    static Color[] Smooth(Color[] a, int r)
    {
        var o = new Color[a.Length];
        for (int i = 0; i < a.Length; i++) { Color s = Color.clear; int c = 0; for (int j = i - r; j <= i + r; j++) if (j >= 0 && j < a.Length) { s += a[j]; c++; } o[i] = s / c; }
        return o;
    }
}
