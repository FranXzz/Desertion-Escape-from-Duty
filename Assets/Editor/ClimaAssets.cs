using System.IO;
using UnityEditor;
using UnityEngine;

// Texturas y materiales de la lluvia 3D (gota estirada y salpicadura) y los asigna al ClimaRun de la escena abierta.
// Texturas chicas generadas aca (pocos KB); shader URP Particles/Unlit transparente.
public static class ClimaAssets
{
    const string Carpeta = "Assets/Prefabs/Clima";

    [MenuItem("Tools/Remaster/Clima/Materiales de lluvia")]
    public static void Crear()
    {
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Prefabs", "Clima");
        // punto suave: el Stretched Billboard lo estira en la direccion de caida, asi no depende de la orientacion
        var gota = Textura("lluvia_gota", 32, 32, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return Mathf.Clamp01(1f - d * d);
        });
        var salpicadura = Textura("lluvia_salpicadura", 64, 64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float aro = Mathf.Exp(-Mathf.Pow((d - 0.72f) / 0.12f, 2f));
            float centro = Mathf.Exp(-Mathf.Pow(d / 0.25f, 2f)) * 0.5f;
            return Mathf.Clamp01(aro + centro) * (d < 1f ? 1f : 0f);
        });
        var mGota = Material("M_Lluvia_Gota", gota);
        var mSalp = Material("M_Lluvia_Salpicadura", salpicadura);
        AssetDatabase.SaveAssets();

        var clima = Object.FindFirstObjectByType<ClimaRun>();
        if (clima != null)
        {
            clima.materialGota = mGota; clima.materialSalpicadura = mSalp;
            EditorUtility.SetDirty(clima);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(clima.gameObject.scene);
        }
        Debug.Log("Materiales de lluvia listos" + (clima != null ? " y asignados a " + clima.name : " (no habia ClimaRun abierto)"));
    }

    static Texture2D Textura(string nombre, int w, int h, System.Func<float, float, float> alfa)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1f, 1f, 1f, alfa((x + 0.5f) / w, (y + 0.5f) / h));
        tex.SetPixels(px); tex.Apply();
        string ruta = Carpeta + "/" + nombre + ".png";
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Material Material(string nombre, Texture2D tex)
    {
        string ruta = Carpeta + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }
}
