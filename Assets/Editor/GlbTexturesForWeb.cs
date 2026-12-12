using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Los modelos .glb (Sketchfab, importados con glTFast) traen sus texturas sin comprimir y el importador no deja
// comprimirlas: eran el 90% del peso del build web (~280 MB). Esta herramienta:
// 1) exporta cada textura de un .glb que se usa a un PNG propio (Assets/ThirdParty/Sketchfab/_Web/<modelo>/),
//    importado comprimido y con mipmaps;
// 2) apunta los materiales .mat del proyecto a esos PNG;
// 3) para los materiales que viven dentro del .glb crea una copia .mat con los PNG y la cambia en prefabs y escenas.
// Se puede volver a correr: reutiliza lo que ya exporto.
public static class GlbTexturesForWeb
{
    const string OutRoot = "Assets/ThirdParty/Sketchfab/_Web/";
    static readonly string[] Scenes = { "Assets/Scenes/Menu.unity", "Assets/Scenes/Game.unity" };

    static Dictionary<Texture, Texture2D> texMap = new Dictionary<Texture, Texture2D>();
    static Dictionary<Material, Material> matMap = new Dictionary<Material, Material>();

    [MenuItem("Tools/Remaster/Web/Comprimir texturas de modelos glb")]
    public static string Run()
    {
        texMap.Clear(); matMap.Clear();
        int fixedMats = 0, newMats = 0;
        // todos los materiales que usa el juego
        var deps = AssetDatabase.GetDependencies(Scenes, true);
        var mats = new HashSet<Material>();
        foreach (var d in deps)
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(d))
                if (o is Material) mats.Add((Material)o);

        foreach (var m in mats)
        {
            if (!UsesGlbTexture(m)) continue;
            string mp = AssetDatabase.GetAssetPath(m);
            if (mp.EndsWith(".mat")) { Repoint(m); EditorUtility.SetDirty(m); fixedMats++; }
            else
            {
                string dir = OutRoot + Path.GetFileNameWithoutExtension(mp) + "/";
                Directory.CreateDirectory(dir);
                string guidS; long lid; AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out guidS, out lid);
                string copyPath = dir + Safe(m.name) + "_" + (lid & 0xFFFFFF).ToString("x") + ".mat"; // el id evita choques de nombres repetidos
                var copy = AssetDatabase.LoadAssetAtPath<Material>(copyPath);
                if (copy == null) { copy = new Material(m); AssetDatabase.CreateAsset(copy, copyPath); newMats++; }
                else copy.CopyPropertiesFromMaterial(m);
                Repoint(copy); EditorUtility.SetDirty(copy);
                matMap[m] = copy;
            }
        }
        AssetDatabase.SaveAssets();

        // cambiar materiales de dentro de los .glb por sus copias, en prefabs y escenas
        int swaps = 0, prefabs = 0;
        if (matMap.Count > 0)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.StartsWith("Packages")) continue;
                var root = PrefabUtility.LoadPrefabContents(p);
                int s = SwapIn(root.GetComponentsInChildren<Renderer>(true));
                if (s > 0) { PrefabUtility.SaveAsPrefabAsset(root, p); swaps += s; prefabs++; }
                PrefabUtility.UnloadPrefabContents(root);
            }
            foreach (var sp in Scenes)
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(sp);
                bool opened = !sc.isLoaded;
                if (opened) sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(sp, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                int s = 0;
                foreach (var go in sc.GetRootGameObjects()) s += SwapIn(go.GetComponentsInChildren<Renderer>(true));
                if (s > 0) { UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); swaps += s; }
                if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc, true);
            }
        }
        string r = texMap.Count + " texturas exportadas, " + fixedMats + " .mat corregidos, " + newMats + " materiales copiados, " + swaps + " cambios en " + prefabs + " prefabs y escenas";
        Debug.Log("[Web] " + r);
        return r;
    }

    static int SwapIn(Renderer[] rs)
    {
        int n = 0;
        foreach (var r in rs)
        {
            var ms = r.sharedMaterials; bool ch = false;
            for (int i = 0; i < ms.Length; i++)
            {
                Material rep;
                if (ms[i] != null && matMap.TryGetValue(ms[i], out rep)) { ms[i] = rep; ch = true; n++; }
            }
            if (ch) r.sharedMaterials = ms;
        }
        return n;
    }

    static bool IsGlbTex(Texture t) { return t != null && AssetDatabase.GetAssetPath(t).EndsWith(".glb"); }

    static bool UsesGlbTexture(Material m)
    {
        foreach (var name in m.GetTexturePropertyNames()) if (IsGlbTex(m.GetTexture(name))) return true;
        return false;
    }

    static void Repoint(Material m)
    {
        foreach (var name in m.GetTexturePropertyNames())
        {
            var t = m.GetTexture(name);
            if (!IsGlbTex(t)) continue;
            m.SetTexture(name, Export((Texture2D)t, name));
        }
    }

    static Texture2D Export(Texture2D t, string prop)
    {
        Texture2D done;
        if (texMap.TryGetValue(t, out done)) return done;
        string glb = AssetDatabase.GetAssetPath(t);
        string dir = OutRoot + Path.GetFileNameWithoutExtension(glb) + "/";
        Directory.CreateDirectory(dir);
        string path = dir + Safe(t.name) + ".png";
        bool normal = prop.Contains("Bump") || prop.ToLower().Contains("normal");
        bool srgb = t.isDataSRGB;
        if (!File.Exists(path))
        {
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            Graphics.Blit(t, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, !srgb);
            c.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); c.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, c.EncodeToPNG()); Object.DestroyImmediate(c);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = srgb && !normal;
            imp.mipmapEnabled = true; imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }
        done = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        texMap[t] = done;
        return done;
    }

    static string Safe(string s)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s;
    }
}
