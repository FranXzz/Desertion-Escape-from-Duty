using System.Reflection;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.Rendering.Universal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Configuración única para migrar el proyecto a URP (remaster). Se puede borrar después.
public static class RemasterSetup
{
    const string Folder = "Assets/Settings/URP";
    const string AssetPath = Folder + "/URP_Remaster.asset";

    [MenuItem("Tools/Remaster/1 - Crear y asignar URP")]
    public static void SetupURP()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Settings", "URP");

        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
        if (asset == null)
        {
            var create = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset",
                BindingFlags.NonPublic | BindingFlags.Static);
            var renderer = (ScriptableRendererData)create.Invoke(null,
                new object[] { AssetPath, RendererType.UniversalRenderer, true, "Renderer" });
            asset = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(asset, AssetPath);
        }

        asset.supportsHDR = true;
        asset.msaaSampleCount = 4;
        asset.shadowDistance = 120f;
        asset.shadowCascadeCount = 4;
        EditorUtility.SetDirty(asset);

        GraphicsSettings.defaultRenderPipeline = asset;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = null; // usan el default
        }

        PlayerSettings.colorSpace = ColorSpace.Linear;
        AssetDatabase.SaveAssets();
        Debug.Log("[Remaster] URP asignado y color space Linear.");
    }

    [MenuItem("Tools/Remaster/2 - Convertir Built-in a URP")]
    public static void ConvertBuiltIn()
    {
        var upgraders = MaterialUpgrader.FetchAllUpgradersForPipeline(typeof(UniversalRenderPipelineAsset));
        int ok = 0, skipped = 0;
        var notConverted = new System.Collections.Generic.HashSet<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".mat")) continue;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.shader == null) continue;
            string shader = mat.shader.name;
            if (shader.StartsWith("Universal Render Pipeline") || shader.StartsWith("TextMeshPro") || shader.StartsWith("UI/"))
            { skipped++; continue; }
            string msg = "";
            if (MaterialUpgrader.Upgrade(mat, upgraders, MaterialUpgrader.UpgradeFlags.None, ref msg)) ok++;
            else notConverted.Add(shader + " (" + path + ")");
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Remaster] Materiales convertidos: {ok}, ya compatibles: {skipped}, sin conversor: {notConverted.Count}");
        foreach (var n in notConverted) Debug.Log("[Remaster] Sin conversor: " + n);
    }
}
