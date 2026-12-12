using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Genera los sprites blancos de la UI (se tiñen con Image.color): paneles 9-slice e íconos.
public static class UISpriteGenerator
{
    const string Dir = "Assets/UI/Sprites";

    [MenuItem("Tools/Remaster/4 - Generar sprites de UI")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);

        // Paneles (64px, radio 14) con borde 9-slice de 20px
        Save("panel_fill", 64, (x, y) => Fill(RoundRect(x, y, 64, 64, 14f)), 20);
        Save("panel_border", 64, (x, y) => Stroke(RoundRect(x, y, 64, 64, 14f), 2.5f), 20);
        Save("pill", 64, (x, y) => Fill(RoundRect(x, y, 64, 64, 31.5f)), 31);
        Save("circle", 128, (x, y) => Fill(Circle(x, y, 64, 64, 63f)), 0);
        Save("circle_border", 128, (x, y) => Stroke(Circle(x, y, 64, 64, 61f), 3f), 0);
        Save("gradient_v", 64, (x, y) => y / 63f, 0); // sombreado vertical para fondos

        // Íconos 128px
        Save("icon_pause", 128, (x, y) => Fill(Math.Min(Box(x, y, 46, 64, 11, 34, 4), Box(x, y, 82, 64, 11, 34, 4))), 0);
        Save("icon_play", 128, (x, y) => Fill(Triangle(x, y, new Vector2(44, 30), new Vector2(44, 98), new Vector2(98, 64)) - 4f), 0);
        Save("icon_home", 128, Home, 0);
        Save("icon_retry", 128, Retry, 0);
        Save("icon_trophy", 128, Trophy, 0);
        Save("icon_gear", 128, Gear, 0);
        Save("icon_back", 128, Back, 0);
        Save("icon_quit", 128, Quit, 0);

        AssetDatabase.Refresh();
        foreach (var f in Directory.GetFiles(Dir, "*.png"))
        {
            var path = f.Replace('\\', '/');
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            var name = Path.GetFileNameWithoutExtension(path);
            int b = name == "pill" ? 31 : (name.StartsWith("panel") ? 20 : 0);
            ti.spriteBorder = new Vector4(b, b, b, b);
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }
        Debug.Log("[Remaster] Sprites de UI generados en " + Dir);
    }

    // ---------- helpers de distancia (negativo = adentro) ----------
    static float Fill(float d) => Mathf.Clamp01(0.5f - d);
    static float Stroke(float d, float w) => Mathf.Clamp01(0.5f - (Mathf.Abs(d) - w * 0.5f));

    static float RoundRect(float x, float y, float w, float h, float r)
    {
        float cx = w * 0.5f, cy = h * 0.5f;
        float qx = Mathf.Abs(x + 0.5f - cx) - (cx - r - 0.5f);
        float qy = Mathf.Abs(y + 0.5f - cy) - (cy - r - 0.5f);
        float o = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
        return o + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }
    static float Box(float x, float y, float cx, float cy, float hw, float hh, float r)
    {
        float qx = Mathf.Abs(x + 0.5f - cx) - (hw - r), qy = Mathf.Abs(y + 0.5f - cy) - (hh - r);
        return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }
    static float Circle(float x, float y, float cx, float cy, float r) => new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude - r;
    static float Segment(float x, float y, Vector2 a, Vector2 b, float r)
    {
        var p = new Vector2(x + 0.5f, y + 0.5f); var pa = p - a; var ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - r;
    }
    static float Triangle(float x, float y, Vector2 a, Vector2 b, Vector2 c)
    {
        var p = new Vector2(x + 0.5f, y + 0.5f);
        float d = Mathf.Min(Segment(x, y, a, b, 0), Mathf.Min(Segment(x, y, b, c, 0), Segment(x, y, c, a, 0)));
        float s1 = Cross(b - a, p - a), s2 = Cross(c - b, p - b), s3 = Cross(a - c, p - c);
        bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
        return inside ? -d : d;
    }
    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    static float Arc(float x, float y, float cx, float cy, float r, float w, float fromDeg, float toDeg)
    {
        var v = new Vector2(x + 0.5f - cx, y + 0.5f - cy);
        float ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; if (ang < 0) ang += 360;
        bool inArc = fromDeg <= toDeg ? (ang >= fromDeg && ang <= toDeg) : (ang >= fromDeg || ang <= toDeg);
        if (inArc) return Mathf.Abs(v.magnitude - r) - w;
        Vector2 e1 = new Vector2(cx, cy) + r * new Vector2(Mathf.Cos(fromDeg * Mathf.Deg2Rad), Mathf.Sin(fromDeg * Mathf.Deg2Rad));
        Vector2 e2 = new Vector2(cx, cy) + r * new Vector2(Mathf.Cos(toDeg * Mathf.Deg2Rad), Mathf.Sin(toDeg * Mathf.Deg2Rad));
        var p = new Vector2(x + 0.5f, y + 0.5f);
        return Mathf.Min((p - e1).magnitude, (p - e2).magnitude) - w;
    }

    // ---------- íconos ----------
    static float Home(int x, int y)
    {
        float roof = Triangle(x, y, new Vector2(24, 62), new Vector2(104, 62), new Vector2(64, 102)) - 3f;
        float body = Box(x, y, 64, 44, 28, 22, 4);
        float door = Box(x, y, 64, 34, 9, 13, 2);
        return Fill(Mathf.Max(Mathf.Min(roof, body), -door));
    }
    static float Retry(int x, int y)
    {
        float arc = Arc(x, y, 64, 64, 34, 6f, 60, 360);
        float head = Triangle(x, y, new Vector2(82, 78), new Vector2(106, 70), new Vector2(92, 100)) - 2f;
        return Fill(Mathf.Min(arc, head));
    }
    static float Trophy(int x, int y)
    {
        float cup = Mathf.Max(Circle(x, y, 64, 80, 30), y + 0.5f - 106);
        float handles = Mathf.Min(Mathf.Abs(Circle(x, y, 34, 88, 12)) - 4f, Mathf.Abs(Circle(x, y, 94, 88, 12)) - 4f);
        float stem = Box(x, y, 64, 42, 6, 10, 1);
        float bse = Box(x, y, 64, 27, 22, 6, 3);
        return Fill(Mathf.Min(Mathf.Min(cup, handles), Mathf.Min(stem, bse)));
    }
    static float Gear(int x, int y)
    {
        var v = new Vector2(x + 0.5f - 64, y + 0.5f - 64);
        float ang = Mathf.Atan2(v.y, v.x);
        float teeth = Mathf.Clamp01((Mathf.Cos(ang * 8) - 0.2f) * 3f);
        float outer = v.magnitude - (36 + teeth * 10);
        float hole = 14 - v.magnitude;
        return Fill(Mathf.Max(outer, hole));
    }
    static float Back(int x, int y)
    {
        float a = Segment(x, y, new Vector2(36, 64), new Vector2(94, 64), 6f);
        float b = Segment(x, y, new Vector2(36, 64), new Vector2(62, 90), 6f);
        float c = Segment(x, y, new Vector2(36, 64), new Vector2(62, 38), 6f);
        return Fill(Mathf.Min(a, Mathf.Min(b, c)));
    }
    static float Quit(int x, int y)
    {
        float arc = Arc(x, y, 64, 58, 34, 6f, 120, 60);
        float bar = Segment(x, y, new Vector2(64, 60), new Vector2(64, 102), 6f);
        return Fill(Mathf.Min(arc, bar));
    }

    static void Save(string name, int size, Func<int, int, float> alpha, int border)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255));
        tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
