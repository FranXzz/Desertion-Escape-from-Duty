using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

// Arma el sprite asset de banderas para TextMeshPro (TextMesh Pro/Resources/Sprite Assets/Banderas.asset) con los PNG de
// Assets/UI/Banderas/png (flagcdn.com, 40 px de ancho). En el texto se usan como <sprite="Banderas" name="ar">.
public static class FlagSpritesBuilder
{
    const string Dir = "Assets/UI/Banderas/";

    [MenuItem("Tools/Remaster/UI/Armar banderas del leaderboard")]
    public static string Build()
    {
        var files = Directory.GetFiles(Dir + "png", "*.png");
        var texs = new List<Texture2D>(); var names = new List<string>();
        foreach (var f in files)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(f));
            texs.Add(t); names.Add(Path.GetFileNameWithoutExtension(f).ToLowerInvariant());
        }
        var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var rects = atlas.PackTextures(texs.ToArray(), 2, 2048, false);
        string atlasPath = Dir + "Banderas_atlas.png";
        File.WriteAllBytes(atlasPath, atlas.EncodeToPNG());
        AssetDatabase.ImportAsset(atlasPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
        imp.textureType = TextureImporterType.Default; imp.mipmapEnabled = false; imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Bilinear; imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
        var atlasTex = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
        int W = atlasTex.width, H = atlasTex.height;

        // va en la carpeta Resources de TextMeshPro, asi <sprite="Banderas" name="ar"> la encuentra sin asignarla a mano
        string assetPath = "Assets/TextMesh Pro/Resources/Sprite Assets/Banderas.asset";
        var sa = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(assetPath);
        bool isNew = sa == null;
        if (isNew) sa = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        sa.spriteSheet = atlasTex;
        sa.spriteGlyphTable.Clear(); sa.spriteCharacterTable.Clear();
        for (int i = 0; i < texs.Count; i++)
        {
            var r = rects[i];
            int gx = Mathf.RoundToInt(r.x * W), gy = Mathf.RoundToInt(r.y * H), gw = texs[i].width, gh = texs[i].height;
            // banderas de 40 px de ancho, centradas en la altura de las mayusculas (unos 10 px sobre la linea base),
            // asi las cuadradas o las alargadas quedan todas a la misma altura que el texto
            // las cuadradas o muy altas (Suiza, Nepal) se achican para entrar en una caja de 40x27 y se centran en ella
            float s = Mathf.Min(1f, 27f / gh, 40f / gw);
            var metrics = new GlyphMetrics(gw, gh, (40f - gw * s) * 0.5f / s, gh * 0.5f + 10f / s, 40f / s);
            var glyph = new TMP_SpriteGlyph((uint)i, metrics, new GlyphRect(gx, gy, gw, gh), s, 0);
            sa.spriteGlyphTable.Add(glyph);
            var ch = new TMP_SpriteCharacter(0xFFFE, glyph); ch.name = names[i]; ch.scale = 1f;
            sa.spriteCharacterTable.Add(ch);
        }
        var fi = sa.faceInfo; fi.pointSize = 30; fi.scale = 1; fi.lineHeight = 30; fi.ascentLine = 24; fi.descentLine = -6; fi.baseline = 0;
        typeof(TMP_SpriteAsset).GetProperty("faceInfo").SetValue(sa, fi); // el setter es internal

        if (isNew)
        {
            AssetDatabase.CreateAsset(sa, assetPath);
            var mat = new Material(Shader.Find("TextMeshPro/Sprite")); mat.name = "Banderas Material";
            mat.SetTexture(ShaderUtilities.ID_MainTex, atlasTex);
            AssetDatabase.AddObjectToAsset(mat, sa); sa.material = mat;
        }
        else sa.material.SetTexture(ShaderUtilities.ID_MainTex, atlasTex);
        sa.UpdateLookupTables();
        EditorUtility.SetDirty(sa); AssetDatabase.SaveAssets();
        foreach (var t in texs) Object.DestroyImmediate(t);
        return texs.Count + " banderas en un atlas de " + W + "x" + H;
    }
}
