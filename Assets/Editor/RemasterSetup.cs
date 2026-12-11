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

    // Cielo, luz, niebla y post-procesado de la escena abierta (Game).
    [MenuItem("Tools/Remaster/3 - Ambiente visual (escena abierta)")]
    public static void ApplyAtmosphere()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[Remaster] Salí de Play primero."); return; }

        var sky = RenderSettings.skybox;
        if (sky != null && sky.HasProperty("_Exposure")) { sky.SetFloat("_Exposure", 1f); EditorUtility.SetDirty(sky); }

        var sun = RenderSettings.sun;
        if (sun != null)
        {
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(38f, 330f, 0f);
        }

        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.15f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

        // Niebla lineal del color del horizonte: los edificios que se generan a ~420 m ya están cubiertos.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 360f;
        RenderSettings.fogColor = new Color(0.78f, 0.81f, 0.86f);

        var cam = Camera.main;
        if (cam != null)
        {
            var acd = cam.GetComponent<UniversalAdditionalCameraData>();
            if (acd == null) acd = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            acd.renderPostProcessing = true;
            cam.farClipPlane = 600f;
            EditorUtility.SetDirty(cam);
        }

        const string profPath = Folder + "/GameVolumeProfile.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
        if (prof == null)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, profPath);
        }
        Get<Tonemapping>(prof).mode.Override(TonemappingMode.ACES);
        var bloom = Get<Bloom>(prof);
        bloom.threshold.Override(1.1f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.6f);
        var color = Get<ColorAdjustments>(prof);
        color.postExposure.Override(0.35f); color.contrast.Override(12f); color.saturation.Override(-8f);
        var vig = Get<Vignette>(prof);
        vig.intensity.Override(0.22f); vig.smoothness.Override(0.4f);
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();

        var go = GameObject.Find("Global Volume");
        if (go == null) go = new GameObject("Global Volume");
        var vol = go.GetComponent<Volume>();
        if (vol == null) vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = prof;

        DynamicGI.UpdateEnvironment();
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Debug.Log("[Remaster] Ambiente aplicado en " + scene.path);
    }

    static T Get<T>(VolumeProfile prof) where T : VolumeComponent
    {
        if (prof.TryGet(out T comp)) return comp;
        comp = prof.Add<T>(true);
        comp.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(comp, prof);
        return comp;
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
