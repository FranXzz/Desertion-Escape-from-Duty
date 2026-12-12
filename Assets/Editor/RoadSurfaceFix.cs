using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// El asfalto de Road_Streight usa dos recortes del atlas de calles (uno por cada mitad de 15 m del tramo).
// En los bordes de esos recortes el filtrado y los mipmaps mezclan píxeles vecinos del atlas, y cada 15 m
// aparecía una línea sobre la calle y la línea amarilla. Acá se copian los dos recortes a una textura propia
// (uno arriba del otro, 30 m en total) que se repite en vertical, y se arma una malla con el asfalto mapeado a ella.
public static class RoadSurfaceFix
{
    const string AtlasPath = "Assets/Streets/Meshes/Textures/atlas.tga";
    const string OutDir = "Assets/Streets/Asfalto/";
    const string TexPath = OutDir + "asfalto_calle.png";
    const string MatPath = OutDir + "M_Asfalto.mat";
    const string MeshPath = OutDir + "Road_Streight_Asfalto.asset";
    const float HalfW = 5.23f;

    [MenuItem("Tools/Remaster/Calles/Asfalto sin lineas")]
    public static string Apply()
    {
        Directory.CreateDirectory(OutDir);
        var road = GameObject.Find("Road (0)");
        var srcMesh = FindSourceMesh();
        if (srcMesh == null) return "No encontré la malla Road_Streight";

        // ---- textura ----
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
        int aw = atlas.width, ah = atlas.height;
        var px = ReadAll(atlas);
        // recorte B (z 0..15): u 0.0002..0.1247, v 0.3755..0.4985 ; recorte A (z -15..0): u 0.8752..0.9998, v 0.7507..0.8737
        int bx0 = Mathf.RoundToInt(0.0002f * aw), bx1 = Mathf.RoundToInt(0.1247f * aw), by0 = Mathf.RoundToInt(0.3755f * ah), by1 = Mathf.RoundToInt(0.4985f * ah);
        int ax0 = Mathf.RoundToInt(0.8752f * aw), ax1 = Mathf.RoundToInt(0.9998f * aw), ay0 = Mathf.RoundToInt(0.7507f * ah), ay1 = Mathf.RoundToInt(0.8737f * ah);
        int W = 512, H = 1024;
        var o = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W;
                bool top = y >= H / 2;
                float t = ((y % (H / 2)) + 0.5f) / (H / 2); // 0 = inicio del medio tramo (z menor)
                // en el atlas v baja cuando z sube
                float sx = top ? Mathf.Lerp(bx0, bx1, u) : Mathf.Lerp(ax0, ax1, u);
                float sy = top ? Mathf.Lerp(by1, by0, t) : Mathf.Lerp(ay1, ay0, t);
                o[y * W + x] = Sample(px, aw, ah, sx, sy);
            }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels32(o); tex.Apply();
        File.WriteAllBytes(TexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.wrapModeU = TextureWrapMode.Clamp; imp.wrapModeV = TextureWrapMode.Repeat;
        imp.anisoLevel = 8; imp.filterMode = FilterMode.Trilinear; imp.mipmapEnabled = true;
        imp.SaveAndReimport();

        // ---- material ----
        var atlasMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Streets/Meshes/Materials/Atlas.mat");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null) { mat = new Material(atlasMat); AssetDatabase.CreateAsset(mat, MatPath); }
        else mat.CopyPropertiesFromMaterial(atlasMat);
        var at = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        mat.SetTexture("_BaseMap", at); if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", at);
        mat.SetTextureScale("_BaseMap", Vector2.one); mat.SetTextureOffset("_BaseMap", Vector2.zero);
        EditorUtility.SetDirty(mat);

        // ---- malla: asfalto en un submesh aparte con UV propias ----
        var v = srcMesh.vertices; var n = srcMesh.normals; var uv = srcMesh.uv; var tris = srcMesh.triangles;
        var nv = new List<Vector3>(v); var nn = new List<Vector3>(n); var nuv = new List<Vector2>(uv);
        var rest = new List<int>(); var asphalt = new List<int>();
        // la malla está rotada 270 en X: z del mundo = -y local, altura = z local
        for (int i = 0; i < tris.Length; i += 3)
        {
            Vector3 a = v[tris[i]], b = v[tris[i + 1]], c = v[tris[i + 2]];
            var cen = (a + b + c) / 3f;
            bool flat = Mathf.Abs(a.z - b.z) < 1e-3f && Mathf.Abs(a.z - c.z) < 1e-3f;
            bool isAsphalt = flat && Mathf.Abs(cen.x) < HalfW && Mathf.Abs(a.x) <= HalfW + 0.01f && Mathf.Abs(b.x) <= HalfW + 0.01f && Mathf.Abs(c.x) <= HalfW + 0.01f
                             && Mathf.Abs(a.z - 0.44f) < 0.05f;
            if (!isAsphalt) { rest.Add(tris[i]); rest.Add(tris[i + 1]); rest.Add(tris[i + 2]); continue; }
            for (int k = 0; k < 3; k++)
            {
                var p = v[tris[i + k]];
                nv.Add(p); nn.Add(n.Length > 0 ? n[tris[i + k]] : Vector3.up);
                nuv.Add(new Vector2((HalfW - p.x) / (2f * HalfW), (15f - p.y) / 30f));
                asphalt.Add(nv.Count - 1);
            }
        }
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        bool isNew = m == null;
        if (isNew) m = new Mesh();
        m.Clear();
        m.name = "Road_Streight_Asfalto";
        m.SetVertices(nv); m.SetNormals(nn); m.SetUVs(0, nuv);
        m.subMeshCount = 2;
        m.SetTriangles(rest, 0); m.SetTriangles(asphalt, 1);
        m.RecalculateBounds(); m.RecalculateTangents();
        if (isNew) AssetDatabase.CreateAsset(m, MeshPath);
        EditorUtility.SetDirty(m);

        // ---- calles de la escena ----
        int count = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (mf.sharedMesh != srcMesh && mf.sharedMesh != m) continue;
            Undo.RecordObject(mf, "asfalto"); mf.sharedMesh = m;
            var mr = mf.GetComponent<MeshRenderer>(); Undo.RecordObject(mr, "asfalto");
            mr.sharedMaterials = new[] { atlasMat, mat };
            var mc = mf.GetComponent<MeshCollider>(); if (mc != null) { Undo.RecordObject(mc, "asfalto"); mc.sharedMesh = m; }
            count++;
        }
        AssetDatabase.SaveAssets();
        string r = "Asfalto: " + asphalt.Count / 3 + " triángulos, " + count + " calles actualizadas";
        Debug.Log("[Calles] " + r);
        return r;
    }

    static Mesh FindSourceMesh()
    {
        foreach (var g in AssetDatabase.FindAssets("Road_Streight t:Mesh"))
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)))
                if (a is Mesh && a.name == "Road_Streight") return (Mesh)a;
        return null;
    }

    static Color32[] ReadAll(Texture2D t)
    {
        var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(t, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var r = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        r.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); r.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = r.GetPixels32(); Object.DestroyImmediate(r);
        return px;
    }

    static Color32 Sample(Color32[] px, int w, int h, float x, float y)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(x - 0.5f), 0, w - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(y - 0.5f), 0, h - 1);
        int x1 = Mathf.Min(x0 + 1, w - 1), y1 = Mathf.Min(y0 + 1, h - 1);
        float fx = Mathf.Clamp01(x - 0.5f - x0), fy = Mathf.Clamp01(y - 0.5f - y0);
        Color a = Color.Lerp(px[y0 * w + x0], px[y0 * w + x1], fx), b = Color.Lerp(px[y1 * w + x0], px[y1 * w + x1], fx);
        return Color.Lerp(a, b, fy);
    }
}
