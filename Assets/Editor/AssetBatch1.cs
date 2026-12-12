using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Primer lote de assets descargados (Poly Haven / ambientCG, CC0):
// importa, arma materiales URP, crea prefabs de obstáculos y de decoración de vereda.
public static class AssetBatch1
{
    const string PH = "Assets/ThirdParty/PolyHaven/";
    const string ACG = "Assets/ThirdParty/ambientCG/";
    const string ObstacleDir = "Assets/Prefabs/Obstacles/PolyHaven/";
    const string DecorDir = "Assets/Prefabs/SideContent/Veredas/";
    const string MatDir = "Assets/ThirdParty/ambientCG/Materials/";

    public const float GameScale = 1.6f; // mismo factor que los obstáculos Poly Haven anteriores

    static readonly string[] Models =
    {
        "street_lamp_02", "utility_box_01", "utility_box_02", "painted_wooden_bench",
        "rollershutter_door", "rollershutter_window_01", "old_tyre",
        "propane_tank", "Barrel_02", "plastic_crate_02", "cardboard_box_01", "portable_generator", "old_military_crate",
        "wooden_crate_01", "small_lpg_tank", "hand_truck",
    };

    [MenuItem("Tools/Remaster/Assets lote 1/1. Importar y materiales")]
    public static void ImportAndMaterials()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var n in Models)
            {
                var dir = PH + n + "/";
                foreach (var g in AssetDatabase.FindAssets("", new[] { dir }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    if (p.EndsWith(".fbx"))
                    {
                        var mi = (ModelImporter)AssetImporter.GetAtPath(p);
                        if (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation)
                        { mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false; mi.SaveAndReimport(); }
                    }
                    else if (p.EndsWith(".jpg") || p.EndsWith(".png") || p.EndsWith(".exr"))
                    {
                        var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                        bool changed = false;
                        if (p.Contains("_nor_gl") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
                        if (p.Contains("_arm") && (!ti.isReadable || ti.sRGBTexture)) { ti.isReadable = true; ti.sRGBTexture = false; changed = true; }
                        if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; changed = true; }
                        if (ti.anisoLevel < 4) { ti.anisoLevel = 4; changed = true; }
                        if (changed) ti.SaveAndReimport();
                    }
                }
            }
            foreach (var n in new[] { "Road007", "CorrugatedSteel007A", "Fence006", "PaintedPlaster006" })
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { ACG + n }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                    if (p.Contains("NormalGL")) ti.textureType = TextureImporterType.NormalMap;
                    if (p.Contains("Roughness") || p.Contains("Metalness") || p.Contains("Opacity") || p.Contains("AmbientOcclusion")) { ti.sRGBTexture = false; ti.isReadable = true; }
                    if (p.Contains("_Color")) ti.isReadable = true;
                    ti.anisoLevel = 8;
                    ti.SaveAndReimport();
                }
        }
        finally { AssetDatabase.StopAssetEditing(); }

        foreach (var n in Models) PolyHavenMaterial(n);
        Directory.CreateDirectory(MatDir);
        TiledMaterial("Road007", false);
        TiledMaterial("CorrugatedSteel007A", false);
        TiledMaterial("Fence006", true);
        TiledMaterial("PaintedPlaster006", false);
        AssetDatabase.SaveAssets();
        Debug.Log("[Assets lote 1] Importado y materiales listos.");
    }

    static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

    // URP Lit con mapa de metal/suavidad (R metal, G oclusión, A suavidad) armado a partir del ARM de Poly Haven.
    public static Material PolyHavenMaterial(string n)
    {
        string dir = PH + n + "/";
        string matPath = dir + "M_" + n + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(Lit); AssetDatabase.CreateAsset(mat, matPath); }
        else mat.shader = Lit;

        var diff = FindTex(dir, "_diff_");
        var nor = FindTex(dir, "_nor_gl_");
        var arm = FindTex(dir, "_arm_");
        mat.SetTexture("_BaseMap", diff); mat.SetColor("_BaseColor", Color.white);
        if (nor) { mat.SetTexture("_BumpMap", nor); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
        if (arm)
        {
            var ms = PackMetalSmooth(arm, null, null, null, dir + "textures/" + n + "_ms.png");
            mat.SetTexture("_MetallicGlossMap", ms); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetTexture("_OcclusionMap", ms); mat.EnableKeyword("_OCCLUSIONMAP"); mat.SetFloat("_OcclusionStrength", 1f);
            mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_SmoothnessTextureChannel", 0f);
        }
        else { mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", 0.25f); }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void TiledMaterial(string n, bool cutout)
    {
        string dir = ACG + n + "/";
        string matPath = MatDir + "M_" + n + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(Lit); AssetDatabase.CreateAsset(mat, matPath); }
        var color = FindTex(dir, "_Color");
        var nor = FindTex(dir, "_NormalGL");
        var rough = FindTex(dir, "_Roughness");
        var metal = FindTex(dir, "_Metalness");
        var ao = FindTex(dir, "_AmbientOcclusion");
        var opacity = FindTex(dir, "_Opacity");
        if (cutout && opacity != null)
            color = WithAlpha(color, opacity, dir + n + "_ColorAlpha.png");
        mat.SetTexture("_BaseMap", color); mat.SetColor("_BaseColor", Color.white);
        if (nor) { mat.SetTexture("_BumpMap", nor); mat.EnableKeyword("_NORMALMAP"); }
        if (rough)
        {
            var ms = PackMetalSmooth(null, metal, ao, rough, dir + n + "_ms.png");
            mat.SetTexture("_MetallicGlossMap", ms); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (ao) { mat.SetTexture("_OcclusionMap", ms); mat.EnableKeyword("_OCCLUSIONMAP"); }
            mat.SetFloat("_Smoothness", 1f);
        }
        if (cutout)
        {
            mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0f); // doble cara
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        EditorUtility.SetDirty(mat);
    }

    static Texture2D FindTex(string dir, string key)
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileName(p).Contains(key) && !p.EndsWith("_ms.png")) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static Color32[] Read(Texture2D t, int w, int h)
    {
        if (t == null) return null;
        if (t.width == w && t.height == h) return t.GetPixels32();
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(t, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tmp = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0); tmp.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = tmp.GetPixels32(); Object.DestroyImmediate(tmp); return px;
    }

    // Salida: R = metal, G = oclusión, B = 0, A = suavidad (1 - rugosidad).
    static Texture2D PackMetalSmooth(Texture2D arm, Texture2D metal, Texture2D ao, Texture2D rough, string outPath)
    {
        var src = arm != null ? arm : rough;
        int w = src.width, h = src.height;
        var a = Read(arm, w, h); var m = Read(metal, w, h); var o = Read(ao, w, h); var r = Read(rough, w, h);
        var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        var px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            byte met = a != null ? a[i].b : (m != null ? m[i].r : (byte)0);
            byte occ = a != null ? a[i].r : (o != null ? o[i].r : (byte)255);
            byte rgh = a != null ? a[i].g : r[i].r;
            px[i] = new Color32(met, occ, 0, (byte)(255 - rgh));
        }
        outTex.SetPixels32(px); outTex.Apply();
        File.WriteAllBytes(outPath, outTex.EncodeToPNG()); Object.DestroyImmediate(outTex);
        AssetDatabase.ImportAsset(outPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
        ti.sRGBTexture = false; ti.maxTextureSize = 1024; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
    }

    static Texture2D WithAlpha(Texture2D color, Texture2D opacity, string outPath)
    {
        int w = color.width, h = color.height;
        var c = Read(color, w, h); var o = Read(opacity, w, h);
        for (int i = 0; i < c.Length; i++) c[i].a = o[i].r;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.SetPixels32(c); t.Apply();
        File.WriteAllBytes(outPath, t.EncodeToPNG()); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(outPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
        ti.alphaIsTransparency = true; ti.anisoLevel = 8; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
    }

    // ---------- armado de prefabs ----------

    // Instancia el modelo con su material, escalado al tamaño del juego, apoyado en y = 0 y centrado en XZ.
    public static GameObject Piece(string model, Transform parent, Vector3 pos, float yaw, float scale = GameScale)
    {
        string fbx = null;
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { PH + model })) { fbx = AssetDatabase.GUIDToAssetPath(g); break; }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var holder = new GameObject(model);
        holder.transform.SetParent(parent, false);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        inst.transform.SetParent(holder.transform, false);
        inst.transform.localScale = inst.transform.localScale * scale;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(PH + model + "/M_" + model + ".mat");
        foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length]; for (int i = 0; i < mats.Length; i++) mats[i] = mat; r.sharedMaterials = mats;
        }
        var b = WorldBounds(inst);
        inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        holder.transform.localPosition = pos;
        return holder;
    }

    public static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    // Collider de caja ajustado a lo que se ve, en el espacio local del objeto.
    static void FitCollider(GameObject holder)
    {
        var b = WorldBounds(holder);
        var bc = holder.AddComponent<BoxCollider>();
        bc.isTrigger = true; // como los obstáculos originales
        bc.center = holder.transform.InverseTransformPoint(b.center);
        var s = holder.transform.InverseTransformVector(b.size);
        bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
    }

    static void TagAll(GameObject root, string tag)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = tag;
    }

    static void Save(GameObject root, string path)
    {
        // Se deja de dibujar cuando ocupa menos del 1,2 % de la pantalla (ya está tapado por la niebla).
        var lod = root.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(0.012f, root.GetComponentsInChildren<Renderer>(true)) });
        lod.RecalculateBounds();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    // Carriles en x = -2.5, 0, 2.5; el spawner pone la raíz en y = 0.25 y la calle está a 0.44.
    const float L = -2.5f, C = 0f, R = 2.5f, Y = 0.19f;

    struct Item
    {
        public string m; public float x, y, z, yaw, s;
        public Item(string m, float x, float z, float yaw, float s = GameScale, float y = 0f) { this.m = m; this.x = x; this.y = y; this.z = z; this.yaw = yaw; this.s = s; }
    }

    // lanes: carriles bloqueados. Cada uno lleva además un collider que cubre el carril entero,
    // así el jugador no se escurre entre dos objetos chicos.
    static void Obstacle(string name, float[] lanes, params Item[] items)
    {
        var root = new GameObject(name);
        foreach (var it in items)
        {
            var h = Piece(it.m, root.transform, new Vector3(it.x, Y + it.y, it.z), it.yaw, it.s);
            FitCollider(h);
        }
        foreach (var x in lanes)
        {
            var blk = new GameObject("Bloqueo");
            blk.transform.SetParent(root.transform, false);
            blk.transform.localPosition = new Vector3(x, Y + 0.75f, 0f);
            var bc = blk.AddComponent<BoxCollider>(); bc.size = new Vector3(1.7f, 1.5f, 1.2f); bc.isTrigger = true;
        }
        TagAll(root, "Obstacle");
        Save(root, ObstacleDir + name + ".prefab");
    }

    [MenuItem("Tools/Remaster/Assets lote 1/2. Prefabs de obstaculos")]
    public static void BuildObstacles()
    {
        // Siempre queda al menos un carril libre. Los objetos chicos van más grandes y apilados para que se lean de lejos.
        const float big = 2.1f;
        Obstacle("PH_CajonesMilitares_Izq", new[] { L },
            new Item("old_military_crate", L, 0f, 0f),
            new Item("plastic_crate_02", L - 0.5f, -0.1f, 10f, big, 0.47f), new Item("plastic_crate_02", L + 0.6f, 0.1f, -8f, big, 0.47f),
            new Item("plastic_crate_02", L, 0f, 5f, big, 0.99f));
        Obstacle("PH_Garrafas_Centro", new[] { C },
            new Item("propane_tank", C - 0.5f, -0.3f, 0f, big), new Item("propane_tank", C + 0.4f, -0.4f, 40f, big),
            new Item("propane_tank", C - 0.1f, 0.4f, 80f, big), new Item("propane_tank", C + 0.75f, 0.45f, 15f, big),
            new Item("plastic_crate_02", C - 0.95f, 0.55f, 20f, big));
        Obstacle("PH_Tambores_Der", new[] { R },
            new Item("Barrel_02", R - 0.55f, -0.3f, 0f, 1.8f), new Item("Barrel_02", R + 0.45f, -0.35f, 70f, 1.8f),
            new Item("Barrel_02", R - 0.05f, 0.55f, 140f, 1.8f), new Item("Barrel_02", R + 0.85f, 0.6f, 20f, 1.8f));
        Obstacle("PH_Cajas_IzqDer", new[] { L, R },
            new Item("plastic_crate_02", L - 0.5f, 0f, 10f, big), new Item("plastic_crate_02", L + 0.55f, 0.1f, -25f, big),
            new Item("cardboard_box_01", L, 0.05f, 40f, big, 0.52f), new Item("plastic_crate_02", L + 0.2f, -1.0f, 0f, big),
            new Item("Barrel_02", R - 0.45f, 0.2f, 0f, 1.8f), new Item("Barrel_02", R + 0.5f, 0.1f, 60f, 1.8f), new Item("propane_tank", R + 0.1f, -0.8f, 60f, big));
        Obstacle("PH_Generador_Centro", new[] { C },
            new Item("portable_generator", C - 0.15f, 0f, 80f, big), new Item("propane_tank", C + 0.85f, 0.4f, 0f, big),
            new Item("propane_tank", C + 0.8f, -0.4f, 50f, big));
        Obstacle("PH_Carton_Der", new[] { R },
            new Item("cardboard_box_01", R - 0.5f, 0f, 5f, big), new Item("cardboard_box_01", R + 0.45f, 0.15f, -15f, big),
            new Item("plastic_crate_02", R - 0.05f, 0.05f, 30f, big, 0.72f), new Item("plastic_crate_02", R + 0.2f, -0.95f, 30f, big));
        AssetDatabase.SaveAssets();
        Debug.Log("[Assets lote 1] 6 prefabs de obstáculos creados en " + ObstacleDir);
    }

    static Material PoleMat()
    {
        string p = MatDir + "M_PosteMetal.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Lit); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", new Color(0.16f, 0.17f, 0.17f)); m.SetFloat("_Metallic", 0.6f); m.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(m); return m;
    }

    // Farola: el modelo de Poly Haven es el farol con su brazo; se monta arriba de un poste.
    static GameObject Lamp()
    {
        var root = new GameObject("Vereda_Farola");
        const float poleH = 6.2f;
        var head = Piece("street_lamp_02", root.transform, Vector3.zero, 0f);
        // El farol tiene más vértices del lado de la lámpara: ese lado tiene que mirar a la calle (+X).
        var mf = head.GetComponentInChildren<MeshFilter>();
        var b = WorldBounds(head);
        Vector3 mean = Vector3.zero; var v = mf.sharedMesh.vertices;
        foreach (var p in v) mean += mf.transform.TransformPoint(p);
        mean /= v.Length;
        var dir = mean - b.center; dir.y = 0;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; // ángulo actual del lado de la lámpara
        head.transform.localRotation = Quaternion.Euler(0, 90f - yaw, 0);
        b = WorldBounds(head);
        head.transform.localPosition = new Vector3(-b.min.x, poleH - 0.3f, 0f); // la parte de atrás apoyada en el poste

        var mat = PoleMat();
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(pole.GetComponent<Collider>());
        pole.name = "Poste"; pole.transform.SetParent(root.transform, false);
        pole.transform.localScale = new Vector3(0.18f, poleH * 0.5f + 0.6f, 0.18f);
        pole.transform.localPosition = new Vector3(0f, poleH * 0.5f + 0.6f, 0f);
        pole.GetComponent<MeshRenderer>().sharedMaterial = mat;
        var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(basePlate.GetComponent<Collider>());
        basePlate.name = "Base"; basePlate.transform.SetParent(root.transform, false);
        basePlate.transform.localScale = new Vector3(0.34f, 0.35f, 0.34f);
        basePlate.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        basePlate.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Save(root, DecorDir + root.name + ".prefab");
        return AssetDatabase.LoadAssetAtPath<GameObject>(DecorDir + "Vereda_Farola.prefab");
    }
    // Decoración: mira hacia +X (vereda izquierda hacia la calle). Sin collider (no estorba al jugador).
    static GameObject Decor(string name, string model, float yaw, float scale = GameScale)
    {
        var root = new GameObject(name);
        Piece(model, root.transform, Vector3.zero, yaw, scale);
        Save(root, DecorDir + name + ".prefab");
        return AssetDatabase.LoadAssetAtPath<GameObject>(DecorDir + name + ".prefab");
    }

    // Valla de chapa de obra: dos paneles con la textura de chapa oxidada.
    static GameObject ChapaFence()
    {
        var root = new GameObject("Vereda_VallaChapa");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_CorrugatedSteel007A.mat");
        for (int i = 0; i < 2; i++)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.name = "Panel" + i;
            p.transform.SetParent(root.transform, false);
            p.transform.localScale = new Vector3(0.05f, 2.6f, 3.2f);
            p.transform.localPosition = new Vector3(0.35f + i * 0.08f, 1.3f, (i - 0.5f) * 3.1f);
            p.transform.localRotation = Quaternion.Euler(0, i * 4f, 0);
            p.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        Save(root, DecorDir + root.name + ".prefab");
        return AssetDatabase.LoadAssetAtPath<GameObject>(DecorDir + "Vereda_VallaChapa.prefab");
    }

    // Tramo de alambrado con malla (alpha) y dos postes.
    static GameObject WireFence()
    {
        var root = new GameObject("Vereda_Alambrado");
        var mesh = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_Fence006.mat");
        var post = PoleMat();
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = "Malla"; q.transform.SetParent(root.transform, false);
        q.transform.localScale = new Vector3(5f, 2.4f, 1f);
        q.transform.localPosition = new Vector3(0.6f, 1.2f, 0f);
        q.transform.localRotation = Quaternion.Euler(0, 90, 0);
        q.GetComponent<MeshRenderer>().sharedMaterial = mesh;
        for (int i = -1; i <= 1; i += 2)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.name = "Poste"; c.transform.SetParent(root.transform, false);
            c.transform.localScale = new Vector3(0.08f, 1.25f, 0.08f);
            c.transform.localPosition = new Vector3(0.6f, 1.25f, i * 2.5f);
            c.GetComponent<MeshRenderer>().sharedMaterial = post;
        }
        Save(root, DecorDir + root.name + ".prefab");
        return AssetDatabase.LoadAssetAtPath<GameObject>(DecorDir + "Vereda_Alambrado.prefab");
    }

    [MenuItem("Tools/Remaster/Assets lote 1/3. Prefabs de vereda")]
    public static void BuildDecor()
    {
        Lamp();
        Decor("Vereda_CajaElectrica1", "utility_box_01", 90f);
        Decor("Vereda_CajaElectrica2", "utility_box_02", 90f);
        Decor("Vereda_Banco", "painted_wooden_bench", 90f);
        Decor("Vereda_Neumatico", "old_tyre", 0f);
        Decor("Vereda_PersianaPuerta", "rollershutter_door", -90f);
        Decor("Vereda_PersianaVentana", "rollershutter_window_01", -90f);
        ChapaFence();
        WireFence();
        AssetDatabase.SaveAssets();
        Debug.Log("[Assets lote 1] Prefabs de vereda creados en " + DecorDir);
    }

    public static readonly string[] NewObstacles =
        { "PH_CajonesMilitares_Izq", "PH_Garrafas_Centro", "PH_Tambores_Der", "PH_Cajas_IzqDer", "PH_Generador_Centro", "PH_Carton_Der" };
    public static readonly string[] SidewalkProps =
        { "Vereda_CajaElectrica1", "Vereda_CajaElectrica2", "Vereda_Banco", "Vereda_VallaChapa", "Vereda_Alambrado" };
}
