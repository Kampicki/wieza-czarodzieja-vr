using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using WizardTower;
using Object = UnityEngine.Object;
using Random = System.Random;

/// <summary>
/// Buduje caly projekt: ustawienia URP + OpenXR, materialy, prefaby i scene z modeli z Blendera.
/// Menu: Wieza > Zbuduj wszystko.  Batch: -executeMethod WizardTowerBuilder.BuildAllBatch
/// </summary>
public static class WizardTowerBuilder
{
    const string Models = "Assets/Models";
    const string Mats = "Assets/Materials";
    const string Prefabs = "Assets/Prefabs";
    const string Settings = "Assets/Settings";
    const string ScenePath = "Assets/Scenes/WizardTower.unity";
    const string XriSamples = "Assets/Samples/XR Interaction Toolkit/3.7.0";
    const string StarterAssets = XriSamples + "/Starter Assets";

    static readonly Dictionary<string, Material> Palette = new Dictionary<string, Material>();
    static readonly Dictionary<string, Material> Fx = new Dictionary<string, Material>();

    // nazwa, kolor sRGB, metallic, smoothness, emisja
    static readonly (string name, string hex, float metal, float smooth, float emit)[] PaletteDef =
    {
        ("Stone", "8C909C", 0, 0.12f, 0), ("StoneDark", "5E6273", 0, 0.1f, 0), ("StoneFloor", "75706B", 0, 0.15f, 0),
        ("Roof", "3D3A8C", 0, 0.35f, 0), ("Wood", "8A5A32", 0, 0.2f, 0), ("WoodDark", "4E301C", 0, 0.15f, 0),
        ("Metal", "9C9EAA", 0.9f, 0.6f, 0), ("Gold", "E8B53E", 1f, 0.7f, 0), ("Grass", "5FA03C", 0, 0.05f, 0),
        ("GrassDark", "467F30", 0, 0.05f, 0), ("Dirt", "8E6B44", 0, 0.05f, 0), ("Sand", "D9C48C", 0, 0.1f, 0),
        ("Rock", "7E7B77", 0, 0.12f, 0), ("Snow", "EEF3F8", 0, 0.4f, 0), ("Leaves", "2E6B35", 0, 0.08f, 0),
        ("LeavesLight", "74B040", 0, 0.08f, 0), ("GoblinSkin", "72BF3A", 0, 0.3f, 0), ("GoblinSkinDark", "3F7322", 0, 0.3f, 0),
        ("BruteSkin", "B5603C", 0, 0.3f, 0), ("BruteSkinDark", "6E3020", 0, 0.3f, 0), ("Cloth", "6E4C2E", 0, 0.05f, 0),
        ("ClothRed", "A3262E", 0, 0.1f, 0), ("Leather", "4F3220", 0, 0.25f, 0), ("Mouth", "2A0F0F", 0, 0.1f, 0),
        ("Teeth", "F2EAD0", 0, 0.5f, 0), ("Bone", "E6DCC0", 0, 0.4f, 0), ("Eye", "FFD84A", 0, 0.6f, 4f),
        ("Cork", "B38B5B", 0, 0.1f, 0), ("Glass", "CFEFF5", 0, 0.9f, 0), ("PotionRed", "FF2238", 0, 0.8f, 1.6f),
        ("PotionBlue", "2A8CFF", 0, 0.8f, 1.6f), ("CrystalGlow", "FF7A1A", 0, 0.9f, 4f), ("RuneGlow", "38E0FF", 0, 0.8f, 3f),
        ("WindowGlow", "FFB648", 0, 0.5f, 2.5f), ("Wax", "EFE6CF", 0, 0.4f, 0), ("Tent", "C49A63", 0, 0.05f, 0),
        ("Banner", "8C1F2E", 0, 0.1f, 0), ("Ember", "FF5A14", 0, 0.5f, 3f), ("Bomb", "25222B", 0.55f, 0.55f, 0),
        ("GrassBlade", "8DBF4A", 0, 0.08f, 0), ("FlowerYellow", "F5D33F", 0, 0.2f, 0), ("FlowerWhite", "F2EFE6", 0, 0.2f, 0),
        ("FlowerPink", "E26BA6", 0, 0.2f, 0), ("FlowerPurple", "9B6BE8", 0, 0.2f, 0), ("Berry", "C7243A", 0, 0.6f, 0),
        ("CaveDark", "0C0B10", 0, 0.02f, 0), ("RoofRed", "9A4630", 0, 0.2f, 0), ("Plaster", "E6D9BE", 0, 0.08f, 0),
        ("RunnerSkin", "B8C93A", 0, 0.3f, 0), ("ArcherSkin", "5E9E52", 0, 0.3f, 0), ("ShamanSkin", "4FA88A", 0, 0.3f, 0),
        ("ClothBlue", "2E4E8C", 0, 0.1f, 0), ("ClothPurple", "5B2E8C", 0, 0.1f, 0), ("Magic", "B45CFF", 0, 0.8f, 3f),
        ("TrollSkin", "7F8A8C", 0, 0.12f, 0), ("TrollSkinDark", "4A5254", 0, 0.1f, 0),
    };

    static readonly Vector3 PlayerPos = new Vector3(0f, 9.0f, 1.6f);
    const float CastleX = 14f, CastleFront = -1.2f, CastleBack = -18f;   // mury zamku (wieza gracza w srodku frontu)

    // ------------------------------------------------------------------ entry points
    [MenuItem("Wieża/Zbuduj wszystko")]
    public static void BuildAll()
    {
        SetupProject();
        SetupXR();
        CreateMaterials();
        ConfigureModels();
        CreatePrefabs();
        BuildScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] GOTOWE");
    }

    public static void BuildAllBatch()
    {
        try
        {
            BuildAll();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // ------------------------------------------------------------------ project settings
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void SetupProject()
    {
        foreach (var f in new[] { Mats, Mats + "/Palette", Mats + "/FX", Prefabs, Settings, "Assets/Scenes" }) EnsureFolder(f);

        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.companyName = "GraVR";
        PlayerSettings.productName = "Wieza Czarodzieja";
        PlayerSettings.runInBackground = true;   // gra sama pauzuje przy utracie fokusu (ScreenUI)
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        // pelna, natywna rozdzielczosc monitora (FHD na monitorze 1920x1080) zamiast skalowania
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;

        // --- URP
        var rendererPath = Settings + "/URP_Renderer.asset";
        var assetPath = Settings + "/URP_Asset.asset";
        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if (!rendererData)
        {
            rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, rendererPath);
        }
        rendererData.renderingMode = RenderingMode.ForwardPlus;
        if (rendererData.postProcessData == null)
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        EditorUtility.SetDirty(rendererData);

        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
        if (!urp)
        {
            urp = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(urp, assetPath);
        }
        urp.supportsHDR = true;
        urp.msaaSampleCount = 4;
        urp.shadowDistance = 120f;
        urp.shadowCascadeCount = 4;
        var so = new SerializedObject(urp);
        SetProp(so, "m_SoftShadowsSupported", true);
        SetProp(so, "m_MainLightShadowmapResolution", 4096);
        SetProp(so, "m_AdditionalLightsRenderingMode", 1);
        SetProp(so, "m_AdditionalLightsPerObjectLimit", 8);
        SetProp(so, "m_RequireDepthTexture", false);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp);

        // SSAO - miekkie cienie w zakamarkach, bardzo poprawia lowpoly
        var ssao = rendererData.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
        if (!ssao)
        {
            ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "SSAO";
            AssetDatabase.AddObjectToAsset(ssao, rendererData);
            rendererData.rendererFeatures.Add(ssao);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long lid);
            var rso = new SerializedObject(rendererData);
            var map = rso.FindProperty("m_RendererFeatureMap");
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = lid;
            rso.ApplyModifiedPropertiesWithoutUndo();
        }
        var fso = new SerializedObject(ssao);
        SetProp(fso, "m_Settings.Intensity", 1.5f);
        SetProp(fso, "m_Settings.Radius", 0.5f);
        SetProp(fso, "m_Settings.DirectLightingStrength", 0.3f);
        SetProp(fso, "m_Settings.Downsample", false);
        SetProp(fso, "m_Settings.Falloff", 60f);
        fso.ApplyModifiedPropertiesWithoutUndo();
        ssao.SetActive(true);
        EditorUtility.SetDirty(ssao);
        EditorUtility.SetDirty(rendererData);

        GraphicsSettings.defaultRenderPipeline = urp;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }
        QualitySettings.SetQualityLevel(current, false);
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] URP ustawiony");
    }

    static void SetProp(SerializedObject so, string name, object value)
    {
        var p = so.FindProperty(name);
        if (p == null) { Debug.LogWarning("[Builder] brak pola " + name); return; }
        switch (value)
        {
            case bool b: p.boolValue = b; break;
            case int i:
                if (p.propertyType == SerializedPropertyType.Enum) p.intValue = i;
                else p.intValue = i;
                break;
            case float f: p.floatValue = f; break;
        }
    }

    static void SetupXR()
    {
        var group = BuildTargetGroup.Standalone;
        XRGeneralSettingsPerBuildTarget perTarget;
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget) || perTarget == null)
        {
            EnsureFolder("Assets/XR");
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }
        if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
        if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
        var general = perTarget.SettingsForBuildTarget(group);
        general.InitManagerOnStart = true;
        bool ok = XRPackageMetadataStore.AssignLoader(general.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group);
        EditorUtility.SetDirty(perTarget);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(general.Manager);
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] OpenXR loader przypisany: " + ok + ", loadery: " +
                  string.Join(",", general.Manager.activeLoaders.Select(l => l ? l.name : "null")));

        var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        if (oxr == null)
        {
            Debug.LogWarning("[Builder] Brak OpenXRSettings - uruchom builder jeszcze raz po imporcie.");
            return;
        }
        UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
        oxr.renderMode = OpenXRSettings.RenderMode.MultiPass;
        var wanted = new[]
        {
            typeof(OculusTouchControllerProfile), typeof(MetaQuestTouchPlusControllerProfile),
            typeof(MetaQuestTouchProControllerProfile), typeof(ValveIndexControllerProfile),
            typeof(HTCViveControllerProfile), typeof(KHRSimpleControllerProfile),
        };
        var enabled = new List<string>();
        foreach (var f in oxr.GetFeatures())
        {
            if (wanted.Contains(f.GetType()))
            {
                f.enabled = true;
                enabled.Add(f.GetType().Name);
                EditorUtility.SetDirty(f);
            }
        }
        EditorUtility.SetDirty(oxr);
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] OpenXR profile kontrolerow: " + string.Join(", ", enabled));
    }

    // ------------------------------------------------------------------ materials
    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }

    static Material SaveMat(Material m, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing)
        {
            existing.shader = m.shader;
            existing.CopyPropertiesFromMaterial(m);
            existing.shaderKeywords = m.shaderKeywords;
            existing.renderQueue = m.renderQueue;
            existing.globalIlluminationFlags = m.globalIlluminationFlags;
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material Lit(string name, Color c, float metal, float smooth, float emit, string folder)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", smooth);
        if (emit > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c.linear * emit);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return SaveMat(m, $"{folder}/{name}.mat");
    }

    static Material Unlit(string name, Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        m.SetColor("_BaseColor", c);
        return SaveMat(m, $"{Mats}/FX/{name}.mat");
    }

    static Material ParticleMat(string name, Texture2D tex, bool additive)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        // pozwol URP poprawic keywordy, jesli helper istnieje
        try
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.BaseShaderGUI")).FirstOrDefault(x => x != null);
            var mi = t?.GetMethod("SetupMaterialBlendMode", new[] { typeof(Material) });
            mi?.Invoke(null, new object[] { m });
        }
        catch (Exception e) { Debug.LogWarning("[Builder] SetupMaterialBlendMode: " + e.Message); }
        return SaveMat(m, $"{Mats}/FX/{name}.mat");
    }

    static Texture2D SoftTexture()
    {
        string path = Mats + "/FX/SoftParticle.png";
        if (!File.Exists(path))
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.sRGBTexture = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void CreateMaterials()
    {
        Palette.Clear();
        foreach (var d in PaletteDef)
            Palette[d.name] = Lit(d.name, Hex(d.hex), d.metal, d.smooth, d.emit, Mats + "/Palette");

        var soft = SoftTexture();
        Fx["Add"] = ParticleMat("FxAdditive", soft, true);
        Fx["Smoke"] = ParticleMat("FxSmoke", soft, false);
        Fx["FireCore"] = Unlit("FireCore", new Color(5f, 1.9f, 0.45f));
        Fx["OrbCore"] = Unlit("OrbCore", new Color(0.55f, 0.4f, 2.4f));
        Fx["BarBack"] = Unlit("BarBack", new Color(0.08f, 0.06f, 0.05f));
        Fx["BarFill"] = Unlit("BarFill", Color.white);
        Fx["ManaFill"] = Unlit("ManaFill", new Color(0.35f, 0.65f, 1.8f));
        Fx["Water"] = Lit("Water", new Color(0.1f, 0.33f, 0.45f), 0f, 0.93f, 0f, Mats + "/FX");
        var bubble = ParticleMat("Bubble", null, true);
        bubble.SetColor("_BaseColor", new Color(1f, 0.78f, 0.3f, 0.22f));
        EditorUtility.SetDirty(bubble);
        Fx["Bubble"] = bubble;

        var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "DuskSky" };
        sky.SetFloat("_SunDisk", 2f);
        sky.SetFloat("_SunSize", 0.06f);
        sky.SetFloat("_SunSizeConvergence", 4f);
        sky.SetFloat("_AtmosphereThickness", 1.35f);
        sky.SetColor("_SkyTint", new Color(0.55f, 0.47f, 0.75f));
        sky.SetColor("_GroundColor", new Color(0.28f, 0.24f, 0.3f));
        sky.SetFloat("_Exposure", 1.15f);
        Fx["Sky"] = SaveMat(sky, Mats + "/FX/DuskSky.mat");
        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] Materialy: " + Palette.Count + " paleta + " + Fx.Count + " FX");
    }

    // ------------------------------------------------------------------ models
    static void ConfigureModels()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Models }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!imp) continue;
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = false;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importBlendShapes = false;
            // roslinnosc jest laczona w runtime (Vegetation), mur ma skalowany MeshCollider - potrzebny odczyt siatki
            imp.isReadable = new[] { "GrassTuft", "FlowersA", "FlowersB", "Bush", "CastleWall", "Cave" }.Contains(Path.GetFileNameWithoutExtension(path));
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var kv in Palette)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.SaveAndReimport();
        }
        AssetDatabase.Refresh();

        // kontrola orientacji: nos goblina powinien byc z przodu (+Z)
        var gob = LoadModel("Goblin");
        var head = FindDeep(gob.transform, "Head");
        var mf = head ? head.GetComponent<MeshFilter>() : null;
        if (mf)
        {
            var b = mf.sharedMesh.bounds;
            Debug.Log($"[Builder] Goblin Head bounds min={b.min} max={b.max} localRot={head.localRotation.eulerAngles} localPos={head.localPosition}");
        }
        Debug.Log($"[Builder] Goblin root rot={gob.transform.localRotation.eulerAngles} scale={gob.transform.localScale}");
        var tw = LoadModel("Tower");
        var twb = tw.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        Debug.Log($"[Builder] Tower rot={tw.transform.localRotation.eulerAngles} bounds min={twb.min} max={twb.max}");
        var bowM = LoadModel("Bow");
        foreach (var n in new[] { "NockTop", "NockBottom", "Rest" })
        {
            var e = FindDeep(bowM.transform, n);
            Debug.Log("[Builder] Bow " + n + " = " + (e ? e.position.ToString("F3") : "BRAK"));
        }
    }

    /// <summary>Luk: model + cieciwa (LineRenderer) + komponent Bow. Dziala tak samo w VR i na PC.</summary>
    static Bow MakeBow(Transform parent, Vector3 pos, Quaternion rot, float scale, bool shadows)
    {
        var go = new GameObject("Bow");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = Vector3.one * scale;
        var model = Place("Bow", go.transform, Vector3.zero, Quaternion.identity);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        var bow = go.AddComponent<Bow>();
        bow.nockTop = FindDeep(model.transform, "NockTop");
        bow.nockBottom = FindDeep(model.transform, "NockBottom");
        bow.rest = FindDeep(model.transform, "Rest");
        if (!bow.nockTop || !bow.nockBottom || !bow.rest) Debug.LogError("[Builder] Model luku nie ma punktow NockTop/NockBottom/Rest");
        bow.arrowPrefab = arrowPrefab;
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = Unlit("BowString", new Color(0.92f, 0.88f, 0.78f));
        lr.widthMultiplier = shadows ? 0.0055f : 0.0045f;
        lr.positionCount = 3;
        lr.useWorldSpace = true;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.SetPositions(new[] { bow.nockTop.position, bow.rest.position, bow.nockBottom.position });
        bow.stringLine = lr;
        return bow;
    }

    static GameObject LoadModel(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{name}.fbx");

    static GameObject Place(string model, Transform parent, Vector3 pos, Quaternion rot, Vector3? scale = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(model));
        if (parent) go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, rot);
        if (scale.HasValue) go.transform.localScale = scale.Value;
        return go;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (!root) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    // ------------------------------------------------------------------ particles helpers
    static Gradient Grad(params (float t, Color c)[] keys)
    {
        var g = new Gradient();
        g.SetKeys(keys.Select(k => new GradientColorKey(k.c, k.t)).ToArray(),
            keys.Select(k => new GradientAlphaKey(k.c.a, k.t)).ToArray());
        return g;
    }

    static AnimationCurve Curve(params float[] kv)
    {
        var c = new AnimationCurve();
        for (int i = 0; i < kv.Length; i += 2) c.AddKey(kv[i], kv[i + 1]);
        return c;
    }

    static ParticleSystem PS(Transform parent, string name, Material mat, Action<ParticleSystem> cfg)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        var main = ps.main;
        main.playOnAwake = true;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;
        cfg(ps);
        return ps;
    }

    static void Fire(ParticleSystem ps, float size, float rate, float speed, Color hot, bool world = true)
    {
        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = hot;
        m.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        m.gravityModifier = -0.05f;
        m.maxParticles = 200;
        var e = ps.emission;
        e.rateOverTime = rate;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 10f;
        sh.radius = size * 0.2f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Grad((0f, new Color(1f, 0.95f, 0.6f, 0f)), (0.15f, new Color(1f, 0.75f, 0.3f, 1f)),
            (0.6f, new Color(1f, 0.35f, 0.08f, 0.8f)), (1f, new Color(0.5f, 0.08f, 0.02f, 0f)));
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.6f, 0.3f, 1f, 1f, 0.1f));
    }

    static Light AddLight(Transform parent, string name, Color c, float intensity, float range, Vector3 local)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    static GameObject Sphere(Transform parent, string name, Material mat, float scale)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.name = name;
        s.transform.SetParent(parent, false);
        s.transform.localScale = Vector3.one * scale;
        var r = s.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return s;
    }

    /// <summary>Szescian bez collidera (albo z BoxColliderem), pozycja i skala lokalne.</summary>
    static GameObject Box(Transform parent, string name, Material mat, Vector3 local, Vector3 scale, bool collider)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        if (!collider) Object.DestroyImmediate(b.GetComponent<Collider>());
        b.name = name;
        b.transform.SetParent(parent, false);
        b.transform.localPosition = local;
        b.transform.localScale = scale;
        b.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return b;
    }

    /// <summary>Podmienia materialy palety na modelu (np. skora goblina na skore trolla).</summary>
    static void Recolor(GameObject go, params (string from, string to)[] map)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
                foreach (var (from, to) in map)
                    if (mats[i] == Palette[from]) { mats[i] = Palette[to]; changed = true; break; }
            if (changed) r.sharedMaterials = mats;
        }
    }

    /// <summary>Kostur szamana z magiczna kula w prawej rece.</summary>
    static void Staff(Transform goblin, Material orb, float size)
    {
        var arm = FindDeep(goblin, "ArmR");
        var root = new GameObject("Staff").transform;
        root.SetParent(goblin, false);
        root.localPosition = new Vector3(0.42f, 0f, 0.1f);
        root.localScale = Vector3.one * size;
        Box(root, "Pole", Palette["WoodDark"], new Vector3(0f, 0.72f, 0f), new Vector3(0.05f, 1.44f, 0.05f), false);
        var o = Sphere(root, "Orb", orb, 0.2f);
        o.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        foreach (int s in new[] { -1, 1 })
        {
            var horn = Box(root, "Horn", Palette["Bone"], new Vector3(0.08f * s, 1.52f, 0f), new Vector3(0.03f, 0.18f, 0.03f), false);
            horn.transform.localRotation = Quaternion.Euler(0f, 0f, -25f * s);
        }
        if (arm) root.SetParent(arm, true);
    }

    /// <summary>Wydluzony grot - pocisk lucznika (leci przez ThrownRock, obracany losowo, wiec wystarczy wrzeciono).</summary>
    static Mesh ArrowBoltMesh()
    {
        var path = Mats + "/ArrowBolt.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m) return m;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        var src = tmp.GetComponent<MeshFilter>().sharedMesh;
        var v = src.vertices;
        for (int i = 0; i < v.Length; i++) v[i] = new Vector3(v[i].x * 0.25f, v[i].y * 1.2f, v[i].z * 0.25f);
        m = new Mesh { name = "ArrowBolt", vertices = v, triangles = src.triangles, normals = src.normals, uv = src.uv };
        m.RecalculateBounds();
        Object.DestroyImmediate(tmp);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static T SavePrefab<T>(GameObject go, string name) where T : Component
    {
        var path = $"{Prefabs}/{name}.prefab";
        var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved.GetComponent<T>();
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var path = $"{Prefabs}/{name}.prefab";
        var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved;
    }

    // ------------------------------------------------------------------ prefabs
    static GameObject poofPrefab, sparklePrefab, chargeOrbPrefab, flamePrefab, emberPrefab, towerFirePrefab;
    static Explosion explosionPrefab;
    static Fireball fireballPrefab;
    static Arrow arrowPrefab;
    static Goblin goblinPrefab, brutePrefab, bomberPrefab, bossPrefab;
    static Goblin runnerPrefab, shieldPrefab, shamanPrefab, climberPrefab, archerPrefab, bossShamanPrefab, bossTrollPrefab, bossKingPrefab;
    static GameObject magicFxPrefab, caveDustPrefab;

    static void CreatePrefabs()
    {
        var add = Fx["Add"];
        var smoke = Fx["Smoke"];

        // --- Explosion
        {
            var root = new GameObject("Explosion");
            PS(root.transform, "Fire", add, ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 1f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7.5f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 2f, 0.7f), new Color(3f, 0.9f, 0.25f));
                m.gravityModifier = -0.15f;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
                var sh = ps.shape; sh.radius = 0.35f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 1)), (0.5f, new Color(1f, 0.5f, 0.2f, 0.8f)), (1f, new Color(0.4f, 0.05f, 0.02f, 0f)));
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.5f, 0.3f, 1.1f, 1f, 1.4f));
                var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 1.5f; lv.dampen = 0.25f;
            });
            PS(root.transform, "Smoke", smoke, ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 1f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
                m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                m.startColor = new Color(0.22f, 0.19f, 0.18f, 0.7f);
                m.gravityModifier = -0.12f;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 14) });
                var sh = ps.shape; sh.radius = 0.5f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 0f)), (0.15f, new Color(1, 1, 1, 0.8f)), (1f, new Color(1, 1, 1, 0f)));
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.6f, 1f, 1.7f));
                var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 0.6f; lv.dampen = 0.2f;
            });
            PS(root.transform, "Sparks", add, ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 1f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                m.startColor = new Color(4f, 2.4f, 0.8f);
                m.gravityModifier = 1.2f;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
                var sh = ps.shape; sh.radius = 0.2f;
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 2f;
            });
            var fl = AddLight(root.transform, "Flash", new Color(1f, 0.6f, 0.25f), 9f, 13f, Vector3.zero);
            var ex = root.AddComponent<Explosion>();
            ex.flash = fl;
            explosionPrefab = SavePrefab<Explosion>(root, "Explosion");
        }

        // --- Poof (smierc goblina)
        {
            var root = new GameObject("Poof");
            PS(root.transform, "Smoke", smoke, ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 0.5f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                m.startColor = new Color(0.55f, 0.65f, 0.45f, 0.8f);
                m.gravityModifier = -0.1f;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
                var sh = ps.shape; sh.radius = 0.35f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.5f, 1f, 1.5f));
            });
            poofPrefab = SavePrefab(root, "Poof");
        }

        // --- Sparkle (mikstury)
        {
            var root = new GameObject("Sparkle");
            var ps = PS(root.transform, "Sparkle", add, p =>
            {
                var m = p.main; m.loop = false; m.duration = 0.5f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
                m.startColor = Color.white;
                m.gravityModifier = -0.25f;
                var e = p.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 35) });
                var sh = p.shape; sh.radius = 0.12f;
                var col = p.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(2, 2, 2, 1)), (1f, new Color(1, 1, 1, 0)));
            });
            ps.transform.SetParent(null, false);
            Object.DestroyImmediate(root);
            sparklePrefab = SavePrefab(ps.gameObject, "Sparkle");
        }

        // --- Ember (iskierki na koncu rozdzki / dloni)
        {
            var root = new GameObject("Embers");
            PS(root.transform, "Embers", add, ps =>
            {
                var m = ps.main; m.loop = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.15f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(4f, 1.6f, 0.4f), new Color(3f, 0.8f, 0.2f));
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.gravityModifier = -0.08f;
                var e = ps.emission; e.rateOverTime = 14f;
                var sh = ps.shape; sh.radius = 0.02f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 1)), (1f, new Color(1, 0.3f, 0.1f, 0)));
            });
            emberPrefab = SavePrefab(root, "Embers");
        }

        // --- Magia szamana (leczenie, przywolanie, teleport): fioletowo-zielone iskry w gore
        {
            var root = new GameObject("MagicFx");
            PS(root.transform, "Sparks", add, ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 0.4f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1.6f, 0.6f, 3f), new Color(0.6f, 2.6f, 1.2f));
                m.gravityModifier = -0.35f;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
                var sh = ps.shape; sh.radius = 0.6f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
            });
            PS(root.transform, "Ring", add, ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 0.2f;
                m.startLifetime = 0.6f;
                m.startSpeed = 0f;
                m.startSize = 2.4f;
                m.startColor = new Color(1.2f, 0.5f, 2.2f, 0.6f);
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                var sh = ps.shape; sh.enabled = false;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0.3f, 1f, 1f, 1.6f));
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
            });
            magicFxPrefab = SavePrefab(root, "MagicFx");
        }

        // --- Pyl i odlamki, gdy z ziemi wynurza sie jaskinia
        {
            var root = new GameObject("CaveDust");
            PS(root.transform, "Dust", Fx["Smoke"], ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 4.2f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
                m.startSize = new ParticleSystem.MinMaxCurve(4f, 9f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.52f, 0.42f, 0.9f), new Color(0.48f, 0.4f, 0.32f, 0.8f));
                m.gravityModifier = -0.04f;
                m.maxParticles = 300;
                var e = ps.emission; e.rateOverTime = 70f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 7f;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 0)), (0.15f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.6f, 1f, 1.5f));
            });
            PS(root.transform, "Debris", Palette["Rock"], ps =>
            {
                var m = ps.main; m.loop = false; m.duration = 4f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
                m.gravityModifier = 1.4f;
                var e = ps.emission; e.rateOverTime = 18f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 6f;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = LoadModel("RockB").GetComponentInChildren<MeshFilter>().sharedMesh;
                r.shadowCastingMode = ShadowCastingMode.On;
            });
            caveDustPrefab = SavePrefab(root, "CaveDust");
        }

        // --- Flame (pochodnie, ogniska)
        {
            var root = new GameObject("Flame");
            PS(root.transform, "Fire", add, ps => Fire(ps, 0.42f, 28f, 1.1f, new Color(2.4f, 1.4f, 0.5f)));
            PS(root.transform, "Embers", add, ps =>
            {
                var m = ps.main; m.loop = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
                m.startColor = new Color(4f, 1.6f, 0.4f);
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = ps.emission; e.rateOverTime = 5f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 20f; sh.radius = 0.05f; sh.rotation = new Vector3(-90, 0, 0);
                var no = ps.noise; no.enabled = true; no.strength = 0.6f; no.frequency = 1.2f;
            });
            var l = AddLight(root.transform, "Light", new Color(1f, 0.58f, 0.25f), 2.4f, 8f, new Vector3(0, 0.25f, 0));
            l.gameObject.AddComponent<Flicker>();
            flamePrefab = SavePrefab(root, "Flame");
        }

        // --- TowerFire (plonaca, uszkodzona wieza: duzy plomien + slup dymu)
        {
            var root = new GameObject("TowerFire");
            PS(root.transform, "Fire", add, ps => Fire(ps, 0.95f, 34f, 1.6f, new Color(2.6f, 1.3f, 0.45f)));
            PS(root.transform, "Smoke", Fx["Smoke"], ps =>
            {
                var m = ps.main; m.loop = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 4.2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.14f, 0.12f, 0.11f, 0.7f), new Color(0.32f, 0.29f, 0.27f, 0.55f));
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.gravityModifier = -0.04f;
                m.maxParticles = 60;
                var e = ps.emission; e.rateOverTime = 8f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.2f; sh.rotation = new Vector3(-90, 0, 0);
                sh.position = new Vector3(0f, 0.4f, 0f);
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.4f));
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 0)), (0.12f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
                var no = ps.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 0.4f;
            });
            PS(root.transform, "Embers", add, ps =>
            {
                var m = ps.main; m.loop = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.4f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                m.startColor = new Color(4f, 1.6f, 0.4f);
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = ps.emission; e.rateOverTime = 10f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25f; sh.radius = 0.2f; sh.rotation = new Vector3(-90, 0, 0);
                var no = ps.noise; no.enabled = true; no.strength = 0.8f; no.frequency = 1f;
            });
            var tl = AddLight(root.transform, "Light", new Color(1f, 0.5f, 0.2f), 3f, 9f, new Vector3(0, 0.6f, 0.4f));
            tl.gameObject.AddComponent<Flicker>();
            towerFirePrefab = SavePrefab(root, "TowerFire");
        }

        // --- Charge orb (ladowanie zaklecia)
        {
            var root = new GameObject("ChargeOrb");
            Sphere(root.transform, "Core", Fx["FireCore"], 0.06f);
            PS(root.transform, "Swirl", add, ps =>
            {
                var m = ps.main; m.loop = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(-0.35f, -0.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 1.5f, 0.4f), new Color(3f, 0.7f, 0.2f));
                m.simulationSpace = ParticleSystemSimulationSpace.Local;
                var e = ps.emission; e.rateOverTime = 45f;
                var sh = ps.shape; sh.radius = 0.11f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 0)), (0.3f, new Color(1, 1, 1, 1)), (1f, new Color(1, 0.5f, 0.2f, 0.3f)));
            });
            AddLight(root.transform, "Light", new Color(1f, 0.55f, 0.2f), 1f, 2.5f, Vector3.zero);
            chargeOrbPrefab = SavePrefab(root, "ChargeOrb");
        }

        // --- Fireball
        {
            var root = new GameObject("Fireball");
            var vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            Sphere(vis.transform, "Core", Fx["FireCore"], 0.22f);
            var halo = PS(vis.transform, "Halo", add, ps =>
            {
                var m = ps.main; m.loop = true;
                m.startLifetime = 0.15f;
                m.startSpeed = 0f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.6f);
                m.startColor = new Color(2.5f, 1.1f, 0.35f, 0.9f);
                m.simulationSpace = ParticleSystemSimulationSpace.Local;
                var e = ps.emission; e.rateOverTime = 40f;
                var sh = ps.shape; sh.radius = 0.02f;
            });
            PS(root.transform, "Trail", add, ps =>
            {
                Fire(ps, 0.38f, 0f, 0.3f, new Color(2.6f, 1.3f, 0.4f));
                var m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
                m.gravityModifier = 0f;
                var e = ps.emission; e.rateOverTime = 70f; e.rateOverDistance = 18f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.07f;
            });
            PS(root.transform, "Smoke", smoke, ps =>
            {
                var m = ps.main; m.loop = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
                m.startSpeed = 0.2f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
                m.startColor = new Color(0.2f, 0.18f, 0.18f, 0.45f);
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = ps.emission; e.rateOverTime = 0f; e.rateOverDistance = 6f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Grad((0f, new Color(1, 1, 1, 0)), (0.2f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.6f, 1f, 1.8f));
            });
            var tr = root.AddComponent<TrailRenderer>();
            tr.sharedMaterial = add;
            tr.time = 0.22f;
            tr.widthMultiplier = 0.32f;
            tr.widthCurve = Curve(0f, 1f, 1f, 0f);
            tr.colorGradient = Grad((0f, new Color(1f, 0.7f, 0.3f, 0.9f)), (1f, new Color(1f, 0.2f, 0.05f, 0f)));
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.minVertexDistance = 0.05f;
            AddLight(root.transform, "Light", new Color(1f, 0.55f, 0.2f), 4f, 7f, Vector3.zero);
            var fb = root.AddComponent<Fireball>();
            fb.explosionPrefab = explosionPrefab;
            fb.visualRoot = vis;
            fireballPrefab = SavePrefab<Fireball>(root, "Fireball");
        }

        // --- Strzala (model z Blendera: nasadka w zerze, grot na +Z)
        {
            var root = new GameObject("Arrow");
            var model = Place("Arrow", root.transform, Vector3.zero, Quaternion.identity);
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var tr = root.AddComponent<TrailRenderer>();
            tr.sharedMaterial = add;
            tr.time = 0.28f;
            tr.widthMultiplier = 0.045f;
            tr.widthCurve = Curve(0f, 1f, 1f, 0f);
            tr.colorGradient = Grad((0f, new Color(1f, 0.95f, 0.85f, 0.35f)), (1f, new Color(1f, 0.95f, 0.85f, 0f)));
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.minVertexDistance = 0.08f;
            tr.emitting = false;
            var glow = AddLight(root.transform, "Glow", new Color(1f, 0.5f, 0.2f), 1.6f, 3.5f, new Vector3(0f, 0f, 0.7f));
            glow.enabled = false;
            var ar = root.AddComponent<Arrow>();
            ar.trail = tr;
            ar.glow = glow;
            var head = FindDeep(model.transform, "Head");
            if (head) ar.length = Mathf.Max(0.3f, head.position.z);
            Debug.Log("[Builder] Strzala grot=" + (head ? head.position.ToString("F3") : "BRAK") + " dlugosc=" + ar.length.ToString("F3"));
            arrowPrefab = SavePrefab<Arrow>(root, "Arrow");
        }

        // --- Goblins
        goblinPrefab = MakeGoblin("Goblin", "Goblin", 1.3f, g =>
        {
            g.maxHp = 2f; g.speed = 2.3f; g.damage = 2f; g.attackInterval = 1.3f; g.points = 10;
        });
        brutePrefab = MakeGoblin("GoblinBrute", "GoblinBrute", 1.95f, g =>
        {
            g.maxHp = 7f; g.speed = 1.35f; g.damage = 6f; g.attackInterval = 1.9f; g.points = 50; g.isBrute = true; g.kind = EnemyKind.Brute;
        });
        // bombowiec: szybki goblin z bomba na plecach, wybucha pod murem
        bomberPrefab = MakeGoblin("Goblin", "GoblinBomber", 1.15f, g =>
        {
            g.maxHp = 1f; g.speed = 4.2f; g.damage = 0f; g.attackInterval = 9f; g.points = 15; g.isBomber = true; g.kind = EnemyKind.Bomber;
            g.bombDamage = 12f; g.bombRadius = 3.6f;
            var bomb = Sphere(g.transform, "Bomb", Palette["Bomb"], 0.5f);
            bomb.transform.localPosition = new Vector3(0f, 0.92f, -0.32f);
            bomb.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var band = Sphere(bomb.transform, "Band", Palette["Metal"], 1.04f);
            band.transform.localScale = new Vector3(1.04f, 0.25f, 1.04f);
            var fuse = Sphere(bomb.transform, "Fuse", Palette["WoodDark"], 0.12f);
            fuse.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            fuse.transform.localScale = new Vector3(0.12f, 0.3f, 0.12f);
            var spark = Sphere(bomb.transform, "Spark", Fx["FireCore"], 0.2f);
            spark.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            g.fuseLight = AddLight(bomb.transform, "FuseLight", new Color(1f, 0.6f, 0.2f), 1.2f, 4f, new Vector3(0f, 0.8f, 0f));
        });
        // boss: ogromny ogr, co 5. fala
        bossPrefab = MakeGoblin("GoblinBrute", "GoblinBoss", 3.4f, g =>
        {
            g.maxHp = 40f; g.speed = 1.0f; g.damage = 14f; g.attackInterval = 2.6f; g.points = 300; g.isBrute = true; g.isBoss = true;
            AddLight(g.transform, "Aura", new Color(1f, 0.25f, 0.15f), 2.5f, 6f, new Vector3(0f, 1.1f, 0.5f));
            g.kind = EnemyKind.Boss; g.displayName = "Wódz Ogrów";
        });

        // zwiadowca: maly, zolty, czerwona opaska, biegnie zygzakiem
        runnerPrefab = MakeGoblin("Goblin", "GoblinRunner", 1.1f, g =>
        {
            g.kind = EnemyKind.Runner;
            g.maxHp = 1f; g.speed = 4.6f; g.damage = 1.5f; g.attackInterval = 1.1f; g.points = 12; g.weave = 1.1f;
            Recolor(g.gameObject, ("GoblinSkin", "RunnerSkin"), ("Cloth", "ClothRed"));
        });
        // tarczownik: drewniana tarcza okuta metalem zaslania tulow (glowa wystaje)
        shieldPrefab = MakeGoblin("Goblin", "GoblinShield", 1.35f, g =>
        {
            g.kind = EnemyKind.Shield;
            g.maxHp = 3f; g.speed = 1.9f; g.damage = 2.5f; g.attackInterval = 1.5f; g.points = 25;
            Recolor(g.gameObject, ("Cloth", "ClothBlue"), ("GoblinSkin", "GoblinSkinDark"));
            var sh = Box(g.transform, "Shield", Palette["Wood"], new Vector3(0.02f, 0.5f, 0.36f), new Vector3(0.66f, 0.68f, 0.07f), true);
            sh.AddComponent<ShieldBlock>();
            foreach (float y in new[] { -0.36f, 0.36f })
                Box(sh.transform, "Band", Palette["Metal"], new Vector3(0f, y, 0f), new Vector3(1.04f, 0.12f, 1.3f), false);
            var bossKnob = Sphere(sh.transform, "Boss", Palette["Metal"], 1f);
            bossKnob.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            bossKnob.transform.localScale = new Vector3(0.3f, 0.24f, 2.4f);
        });
        // szaman: fioletowa szata, kostur z magiczna kula; stoi z tylu i leczy
        shamanPrefab = MakeGoblin("Goblin", "GoblinShaman", 1.3f, g =>
        {
            g.kind = EnemyKind.Shaman;
            g.maxHp = 3f; g.speed = 1.7f; g.damage = 2f; g.attackInterval = 2.2f; g.points = 40;
            g.healRadius = 9f; g.healAmount = 0.35f; g.healInterval = 3.5f; g.magicFx = magicFxPrefab;
            g.rockMaterial = Palette["Magic"]; g.rockSize = 0.16f;
            Recolor(g.gameObject, ("Cloth", "ClothPurple"));
            Staff(g.transform, Palette["Magic"], 1f);
            AddLight(g.transform, "StaffGlow", new Color(0.7f, 0.35f, 1f), 1.4f, 4f, new Vector3(0.42f, 1.45f, 0.1f));
        });
        // wspinacz: drabina na plecach, pod murem wchodzi po niej na wieze
        climberPrefab = MakeGoblin("Goblin", "GoblinClimber", 1.25f, g =>
        {
            g.kind = EnemyKind.Climber;
            g.maxHp = 2f; g.speed = 2.5f; g.damage = 9f; g.attackInterval = 9f; g.points = 30;
            g.isClimber = true; g.climbTime = 6.5f;
            Recolor(g.gameObject, ("Cloth", "Leather"));
            var lad = new GameObject("Ladder").transform;
            lad.SetParent(g.transform, false);
            lad.localPosition = new Vector3(0f, 0.2f, -0.3f);
            lad.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            foreach (float x in new[] { -0.22f, 0.22f }) Box(lad, "Rail", Palette["Wood"], new Vector3(x, 0.8f, 0f), new Vector3(0.06f, 1.7f, 0.06f), false);
            for (float y = 0.15f; y < 1.6f; y += 0.3f) Box(lad, "Rung", Palette["Wood"], new Vector3(0f, y, 0f), new Vector3(0.44f, 0.04f, 0.05f), false);
            g.ladder = lad;
        });
        // lucznik: ciemny kaptur, luk; zatrzymuje sie daleko i strzela plonacymi strzalami
        archerPrefab = MakeGoblin("Goblin", "GoblinArcher", 1.25f, g =>
        {
            g.kind = EnemyKind.Archer;
            g.maxHp = 2f; g.speed = 2.1f; g.damage = 2.5f; g.attackInterval = 2.4f; g.points = 30;
            g.rockMesh = ArrowBoltMesh(); g.rockMaterial = Palette["Ember"]; g.rockSize = 0.5f;
            Recolor(g.gameObject, ("Cloth", "GoblinSkinDark"), ("GoblinSkin", "ArcherSkin"));
            var arm = FindDeep(g.transform, "ArmL");
            var bow = Place("Bow", arm ? arm : g.transform, Vector3.zero, Quaternion.identity, Vector3.one * 0.75f);
            bow.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            bow.transform.localPosition = arm ? new Vector3(0f, -0.35f, 0.12f) : new Vector3(-0.35f, 0.6f, 0.2f);
            foreach (var c in bow.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        });

        // Arcyszaman: duzy szaman w purpurze; teleportuje sie do przodu i przywoluje zwiadowcow
        bossShamanPrefab = MakeGoblin("Goblin", "BossShaman", 2.6f, g =>
        {
            g.kind = EnemyKind.BossShaman; g.displayName = "Arcyszaman"; g.isBoss = true;
            g.maxHp = 45f; g.speed = 1.3f; g.damage = 10f; g.attackInterval = 2.2f; g.points = 400;
            g.summonInterval = 9f; g.summonCount = 3; g.summonKind = EnemyKind.Runner; g.teleportInterval = 7f;
            g.healRadius = 12f; g.healAmount = 0.2f; g.healInterval = 6f; g.magicFx = magicFxPrefab;
            g.rockMaterial = Palette["Magic"]; g.rockSize = 0.45f;
            Recolor(g.gameObject, ("Cloth", "ClothPurple"), ("GoblinSkin", "ShamanSkin"));
            Staff(g.transform, Palette["Magic"], 1.15f);
            AddLight(g.transform, "Aura", new Color(0.7f, 0.3f, 1f), 3f, 7f, new Vector3(0f, 1.1f, 0.5f));
        });
        // Kamienny Troll: szary olbrzym, kamienna skora (boli tylko w glowe), w szale rzuca glazami
        bossTrollPrefab = MakeGoblin("GoblinBrute", "BossTroll", 3.9f, g =>
        {
            g.kind = EnemyKind.BossTroll; g.displayName = "Kamienny Troll"; g.isBoss = true; g.isBrute = true;
            g.maxHp = 70f; g.speed = 0.9f; g.damage = 18f; g.attackInterval = 2.8f; g.points = 500;
            g.bodyArmor = 0.4f; g.enrageAt = 0.4f; g.rockSize = 0.85f;
            Recolor(g.gameObject, ("BruteSkin", "TrollSkin"), ("BruteSkinDark", "TrollSkinDark"), ("Cloth", "Leather"));
            AddLight(g.transform, "Aura", new Color(0.5f, 0.75f, 1f), 2f, 6f, new Vector3(0f, 1.1f, 0.5f));
        });
        // Krol Goblinow: zlota korona, czerwona peleryna; przy 2/3 i 1/3 zycia tarcza i posilki
        bossKingPrefab = MakeGoblin("GoblinBrute", "BossKing", 3.1f, g =>
        {
            g.kind = EnemyKind.BossKing; g.displayName = "Król Goblinów"; g.isBoss = true; g.isBrute = true;
            g.maxHp = 110f; g.speed = 1.05f; g.damage = 16f; g.attackInterval = 2.2f; g.points = 1000;
            g.kingPhases = true; g.summonInterval = 14f; g.summonCount = 2; g.summonKind = EnemyKind.Shield;
            Recolor(g.gameObject, ("BruteSkin", "GoblinSkin"), ("BruteSkinDark", "GoblinSkinDark"), ("Cloth", "ClothRed"));
            var head = FindDeep(g.transform, "Head");
            var crownRoot = head ? head : g.transform;
            var crown = new GameObject("Crown").transform;
            crown.SetParent(crownRoot, false);
            crown.position = g.transform.position + Vector3.up * 1.32f * g.transform.lossyScale.y;
            crown.localScale = Vector3.one / Mathf.Max(0.01f, crownRoot.lossyScale.x) * g.transform.lossyScale.x;
            Box(crown, "Band", Palette["Gold"], Vector3.zero, new Vector3(0.36f, 0.08f, 0.36f), false);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                var spike = Box(crown, "Spike", Palette["Gold"], new Vector3(Mathf.Sin(a) * 0.15f, 0.08f, Mathf.Cos(a) * 0.15f), new Vector3(0.05f, 0.12f, 0.05f), false);
                spike.transform.localRotation = Quaternion.Euler(0f, i * 72f, 45f);
                var gem = Sphere(crown, "Gem", Palette[i % 2 == 0 ? "PotionRed" : "PotionBlue"], 0.045f);
                gem.transform.localPosition = new Vector3(Mathf.Sin(a) * 0.185f, 0.01f, Mathf.Cos(a) * 0.185f);
            }
            var cape = Box(g.transform, "Cape", Palette["ClothRed"], new Vector3(0f, 0.62f, -0.3f), new Vector3(0.62f, 0.72f, 0.04f), false);
            cape.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            var bubble = Sphere(g.transform, "Bubble", Fx["Bubble"], 1.9f);
            bubble.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            bubble.SetActive(false);
            g.bubble = bubble;
            AddLight(g.transform, "Aura", new Color(1f, 0.8f, 0.3f), 2.5f, 7f, new Vector3(0f, 1.1f, 0.5f));
        });

        AssetDatabase.SaveAssets();
        Debug.Log("[Builder] Prefaby gotowe");
    }

    static Goblin MakeGoblin(string model, string name, float scale, Action<Goblin> stats)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadModel(model));
        go.name = name;
        go.transform.localScale = Vector3.one * scale;
        var cap = go.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 0.65f, 0f);
        cap.radius = 0.33f;
        cap.height = 1.3f;
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.None;
        var g = go.AddComponent<Goblin>();
        g.poofPrefab = poofPrefab;
        g.rockMesh = LoadModel("RockB").GetComponentInChildren<MeshFilter>().sharedMesh;
        g.rockMaterial = Palette["Rock"];
        stats(g);
        return SavePrefab<Goblin>(go, name);
    }

    // ------------------------------------------------------------------ scene
    static Collider islandCol;

    static float Ground(Vector3 p, out Vector3 normal)
    {
        normal = Vector3.up;
        if (islandCol && islandCol.Raycast(new Ray(new Vector3(p.x, 80f, p.z), Vector3.down), out var hit, 200f))
        {
            normal = hit.normal;
            return hit.point.y;
        }
        return 0f;
    }

    static float Ground(Vector3 p) => Ground(p, out _);

    static Vector3 Dir(float deg) => Quaternion.Euler(0f, deg, 0f) * Vector3.forward;

    static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rnd = new Random(1234);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // --- swiatlo i atmosfera (zmierzch)
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.72f, 0.5f);
        sun.intensity = 1.7f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sunGo.transform.rotation = Quaternion.Euler(17f, -140f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.skybox = Fx["Sky"];
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.6f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.82f, 0.62f, 0.52f);
        RenderSettings.ambientGroundColor = new Color(0.27f, 0.28f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0065f;
        RenderSettings.fogColor = new Color(0.66f, 0.5f, 0.55f);

        var volGo = new GameObject("PostProcessing");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = CreatePostProfile();

        var probeGo = new GameObject("ReflectionProbe");
        probeGo.transform.position = new Vector3(0f, 10f, 0f);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.size = new Vector3(400f, 120f, 400f);
        probe.resolution = 128;

        // --- teren
        var env = new GameObject("Environment").transform;
        // teren generowany w kodzie (IslandTerrain): laka, wzgorza za jaskiniami, klif; krete sciezki z GoblinPaths
        var island = new GameObject("Island", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        island.transform.SetParent(env, false);
        var terrain = island.AddComponent<IslandTerrain>();
        terrain.materials = new[] { Palette["Grass"], Palette["GrassDark"], Palette["Dirt"], Palette["Sand"], Palette["Rock"] };
        terrain.Build();
        islandCol = island.GetComponent<MeshCollider>();
        Physics.SyncTransforms();

        var tower = Place("Tower", env, Vector3.zero, Quaternion.identity);
        var tmc = tower.AddComponent<MeshCollider>();
        tmc.sharedMesh = tower.GetComponentInChildren<MeshFilter>().sharedMesh;
        tower.AddComponent<PassThrough>();

        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Water";
        Object.DestroyImmediate(water.GetComponent<Collider>());
        water.transform.SetParent(env, false);
        water.transform.position = new Vector3(0f, -1.4f, 0f);
        water.transform.localScale = new Vector3(120f, 1f, 120f);
        water.GetComponent<MeshRenderer>().sharedMaterial = Fx["Water"];

        var mountains = new GameObject("Mountains").transform;
        mountains.SetParent(env, false);
        for (int i = 0; i < 18; i++)
        {
            float a = i * 20f + R(-7f, 7f);
            float r = R(150f, 230f);
            float w = R(50f, 95f);
            Place(i % 2 == 0 ? "MountainA" : "MountainB", mountains, Dir(a) * r + Vector3.down * 6f,
                Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(w, R(35f, 80f), w * R(0.8f, 1.2f)));
        }

        // --- zamek: gracz stoi na wiezy bramnej, za nia mury, baszty, donzon i dziedziniec
        var castle = new GameObject("Castle").transform;
        castle.SetParent(env, false);
        BuildCastle(castle, R);

        // --- jaskinie goblinow na koncach sciezek, obozy oblezenia miedzy sciezkami, pochodnie
        var camps = new GameObject("GoblinLairs").transform;
        camps.SetParent(env, false);
        var campCenters = new List<Vector3>();
        var torches = new GameObject("Torches").transform;
        torches.SetParent(env, false);
        // obozy oblezenia miedzy sciezkami - tam, gdzie najdalej od wszystkich sciezek
        foreach (float a in new[] { -23f, 23f, -64f, 80f })
        {
            float bestR = 0f, bestD = 0f;
            for (float r = 36f; r <= 50f; r += 1f)
            {
                var c = Dir(a) * r;
                float d = Mathf.Min(GoblinPaths.Distance(c), GoblinPaths.Distance(c - Dir(a) * 8f));
                if (d > bestD) { bestD = d; bestR = r; }
            }
            if (bestD < 10f) continue;
            SiegeCamp(camps, a, bestR, R);
            campCenters.Add(Dir(a) * bestR);
            campCenters.Add(Dir(a) * (bestR - 7f));
        }

        // jaskinie: zamkniete chowaja sie pod ziemie, po bossie wynurzaja sie (CaveGate); pochodnie wzdluz sciezki
        var cavesGo = new GameObject("Caves");
        cavesGo.transform.SetParent(env, false);
        var caves = cavesGo.AddComponent<Caves>();
        caves.gates = new CaveGate[GoblinPaths.Count];
        for (int i = 0; i < GoblinPaths.Count; i++)
        {
            var gate = new GameObject("Cave_" + i).AddComponent<CaveGate>();
            gate.transform.SetParent(cavesGo.transform, false);
            gate.index = i;
            gate.dustPrefab = caveDustPrefab;
            gate.rock = new GameObject("Rock").transform;
            gate.rock.SetParent(gate.transform, false);
            gate.decor = new GameObject("PathTorches").transform;
            gate.decor.SetParent(gate.transform, false);
            Cave(gate.rock, i);
            campCenters.Add(GoblinPaths.CaveMouth(i) + GoblinPaths.CaveDir(i) * 3f);

            float len = GoblinPaths.Length(i);
            foreach (float fromTower in new[] { 15f, 30f, 45f })
            foreach (var s in new[] { -1f, 1f })
            {
                float along = len - fromTower;
                var dir = GoblinPaths.DirAt(i, along);
                var p = GoblinPaths.PointAt(i, along) + Vector3.Cross(Vector3.up, dir) * s * 2.9f;
                p.y = Ground(p);
                var holder = new GameObject("Torch").transform;
                holder.SetParent(gate.decor, false);
                holder.position = p;
                Torch(holder, p, fromTower < 20f);
            }
            caves.gates[i] = gate;
        }
        // pochodnie przy bramie i na blankach
        foreach (var s in new[] { -1f, 1f })
        {
            Torch(torches, new Vector3(1.75f * s, 0f, 4.75f), true);
            float a = 62f * s * Mathf.Deg2Rad;
            Torch(torches, new Vector3(Mathf.Sin(a) * 3.72f, 9.56f, Mathf.Cos(a) * 3.72f), true);
        }

        // --- las i skaly
        var trees = new GameObject("Trees").transform;
        trees.SetParent(env, false);
        int placed = 0;
        for (int tries = 0; tries < 3000 && placed < 230; tries++)
        {
            float a = R(-180f, 180f);
            float r = R(13f, 74f);
            if (NearPath(a, r, 5f) || InCastle(Dir(a) * r, 4f) || campCenters.Any(cc => (Dir(a) * r - cc).magnitude < 11f)) continue;
            var p = Dir(a) * r;
            p.y = Ground(p, out var n);
            if (p.y < -0.3f || n.y < 0.75f) continue;
            bool pine = r > 36f ? rnd.NextDouble() < 0.75 : rnd.NextDouble() < 0.35;
            float sc = R(0.8f, 1.5f) * (r > 45f ? 1.25f : 1f);
            var t = Place(pine ? "PineTree" : "RoundTree", trees, p + Vector3.down * 0.1f, Quaternion.Euler(0, R(0, 360), 0), Vector3.one * sc);
            GameObjectUtility.SetStaticEditorFlags(t, StaticEditorFlags.BatchingStatic);
            placed++;
        }
        var rocks = new GameObject("Rocks").transform;
        rocks.SetParent(env, false);
        for (int i = 0, tries = 0; i < 50 && tries < 1000; tries++)
        {
            float a = R(-180f, 180f);
            float r = R(9f, 78f);
            if (NearPath(a, r, 3f)) continue;
            var p = Dir(a) * r;
            if (InCastle(p, 3f) || campCenters.Any(cc => (p - cc).magnitude < 9f)) continue;
            p.y = Ground(p);
            if (p.y < -2f) continue;
            float sc = R(0.4f, 1.6f);
            var rk = Place(i % 2 == 0 ? "RockA" : "RockB", rocks, p + Vector3.down * 0.15f,
                Quaternion.Euler(R(-8, 8), R(0, 360), R(-8, 8)), new Vector3(sc, sc * R(0.7f, 1.2f), sc));
            GameObjectUtility.SetStaticEditorFlags(rk, StaticEditorFlags.BatchingStatic);
            i++;
        }

        // trawa, kwiaty, krzaki - polaczone w kilka duzych meshy (szybkie)
        var avoid = new List<Vector3>(campCenters);
        var veg = new GameObject("Vegetation").transform;
        veg.SetParent(env, false);
        var vg = veg.gameObject.AddComponent<Vegetation>();
        vg.enabled = false;
        vg.ground = islandCol;
        vg.avoid = avoid.ToArray();
        Vegetation.Layer L(string m, int n, float r0, float r1, float path, float s0, float s1, bool sh) => new Vegetation.Layer
            { model = LoadModel(m), count = n, rMin = r0, rMax = r1, pathHalfWidth = path, scaleMin = s0, scaleMax = s1, castShadows = sh };
        vg.layers = new[]
        {
            L("GrassTuft", 2600, 5.4f, 32f, 1.8f, 0.9f, 1.7f, false),
            L("GrassTuft", 2200, 32f, 72f, 2.2f, 1.1f, 2.2f, false),
            L("FlowersA", 420, 6f, 60f, 2.2f, 0.9f, 1.5f, false),
            L("FlowersB", 380, 6f, 60f, 2.2f, 0.9f, 1.5f, false),
            L("Bush", 150, 7f, 70f, 3.2f, 0.7f, 1.6f, true),
        };
        vg.enabled = true;

        // swietliki
        var flies = PS(env, "Fireflies", Fx["Add"], ps =>
        {
            var m = ps.main; m.loop = true; m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1.6f, 2.2f, 0.6f), new Color(2.2f, 1.6f, 0.5f));
            m.maxParticles = 400;
            var e = ps.emission; e.rateOverTime = 35f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(110f, 7f, 110f);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad((0f, new Color(1, 1, 1, 0)), (0.2f, new Color(1, 1, 1, 1)), (0.8f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
            var no = ps.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 0.25f;
        });
        flies.transform.position = new Vector3(0f, 3.5f, 0f);

        // --- gracz
        var gameplay = new GameObject("Gameplay").transform;
        var originAsset = AssetDatabase.LoadAssetAtPath<GameObject>(StarterAssets + "/Prefabs/XR Origin (XR Rig).prefab");
        var origin = (GameObject)PrefabUtility.InstantiatePrefab(originAsset);
        PrefabUtility.UnpackPrefabInstance(origin, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        origin.transform.position = PlayerPos;
        origin.transform.rotation = Quaternion.identity;
        ConfigureRig(origin);

        var rightCtl = FindDeep(origin.transform, "Right Controller");
        var leftCtl = FindDeep(origin.transform, "Left Controller");
        var leftVisual = FindDeep(leftCtl, "Left Controller Visual");
        if (leftVisual) leftVisual.gameObject.SetActive(false);     // lewa reka trzyma luk
        foreach (var ctl in new[] { rightCtl, leftCtl })
        {
            var poke = FindDeep(ctl, "Poke Interactor");
            if (poke) poke.gameObject.SetActive(false);              // brak UI do klikania
            var nearFar = FindDeep(ctl, "Near-Far Interactor");
            if (nearFar) nearFar.gameObject.SetActive(false);        // nie ma czego lapac - bez promieni z dloni
        }
        FixStarterMaterials();

        // punkt chwytu prawej reki (ta naciaga cieciwe)
        var drawPoint = new GameObject("DrawPoint").transform;
        drawPoint.SetParent(rightCtl, false);
        drawPoint.localPosition = new Vector3(0f, -0.01f, 0.03f);

        var actions = AssetDatabase.LoadAllAssetsAtPath(StarterAssets + "/XRI Default Input Actions.inputactions")
            .OfType<InputActionReference>().ToList();
        InputActionReference Act(string n)
        {
            var a = actions.FirstOrDefault(x => x.name == n);
            if (!a) Debug.LogError("[Builder] Brak akcji " + n + ". Dostepne: " + string.Join(" | ", actions.Select(x => x.name).Take(40)));
            return a;
        }

        // luk trzymany w lewej rece, strzala leci tam, gdzie wskazuje kontroler
        var vrBow = MakeBow(leftCtl, new Vector3(0f, -0.01f, 0.04f), Quaternion.Euler(0f, 0f, -8f), 1f, true);
        vrBow.drawAction = new InputActionProperty(Act("XRI Right Interaction/Activate Value"));
        vrBow.altDrawAction = new InputActionProperty(Act("XRI Right Interaction/Select Value"));
        vrBow.drawHand = drawPoint;

        var cam = origin.GetComponentInChildren<Camera>(true);
        cam.farClipPlane = 1500f;
        cam.nearClipPlane = 0.03f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.gameObject.tag = "MainCamera";

        // --- kolczan ze strzalami oparty o mur
        var quiver = Place("Quiver", gameplay, new Vector3(-2.35f, 9.0f, -0.55f), Quaternion.Euler(10f, 35f, 8f));
        quiver.AddComponent<PassThrough>();

        // --- tablica HUD
        TextUtil.Body = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Inter-SemiBold.ttf");
        TextUtil.Title = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Cinzel-Bold.ttf");
        var hud = BuildHud(gameplay);
        hud.bodyFont = TextUtil.Body;
        hud.titleFont = TextUtil.Title;

        // --- kula startowa
        var orbGo = new GameObject("StartOrb");
        orbGo.transform.SetParent(gameplay, false);
        orbGo.transform.position = new Vector3(0f, 10.15f, 2.45f);
        var orbCol = orbGo.AddComponent<SphereCollider>();
        orbCol.radius = 0.3f;
        var orbVis = new GameObject("Visual");
        orbVis.transform.SetParent(orbGo.transform, false);
        var bob = new GameObject("Bob");
        bob.transform.SetParent(orbVis.transform, false);
        bob.AddComponent<Bob>();
        Sphere(bob.transform, "Core", Fx["OrbCore"], 0.3f);
        PS(bob.transform, "Swirl", Fx["Add"], ps =>
        {
            var m = ps.main; m.loop = true; m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(2.5f, 1f, 5f), new Color(1f, 2f, 5f));
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = 40f;
            var sh = ps.shape; sh.radius = 0.2f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.orbitalY = 2.5f; vel.space = ParticleSystemSimulationSpace.Local;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad((0f, new Color(1, 1, 1, 0)), (0.3f, new Color(1, 1, 1, 1)), (1f, new Color(1, 1, 1, 0)));
        });
        AddLight(bob.transform, "Light", new Color(0.6f, 0.5f, 1f), 0.7f, 2.5f, Vector3.zero);
        var startOrb = orbGo.AddComponent<StartOrb>();
        startOrb.visual = orbVis;

        // runy - poswiata
        AddLight(gameplay, "RuneLight", new Color(0.3f, 0.85f, 1f), 0.9f, 3.5f, new Vector3(0f, 9.3f, 0f));
        AddLight(gameplay, "PlayerFill", new Color(1f, 0.8f, 0.6f), 0.7f, 6f, PlayerPos + new Vector3(0f, 2.2f, -0.5f));

        // --- logika gry
        var gmGo = new GameObject("GameManager");
        gmGo.transform.SetParent(gameplay, false);
        var spawner = gmGo.AddComponent<WaveSpawner>();
        spawner.goblinPrefab = goblinPrefab;
        spawner.brutePrefab = brutePrefab;
        spawner.bomberPrefab = bomberPrefab;
        spawner.bossPrefab = bossPrefab;
        spawner.runnerPrefab = runnerPrefab;
        spawner.shieldPrefab = shieldPrefab;
        spawner.shamanPrefab = shamanPrefab;
        spawner.climberPrefab = climberPrefab;
        spawner.archerPrefab = archerPrefab;
        spawner.bossShamanPrefab = bossShamanPrefab;
        spawner.bossTrollPrefab = bossTrollPrefab;
        spawner.bossKingPrefab = bossKingPrefab;
        spawner.towerCenter = tower.transform;
        var gm = gmGo.AddComponent<GameManager>();
        gm.spawner = spawner;
        gm.hud = hud;
        gm.startOrb = startOrb;
        gm.ground = islandCol;
        gm.towerCenter = tower.transform;
        gm.hands = new[] { drawPoint, vrBow.rest };
        gm.fireballPrefab = fireballPrefab;
        gm.explosionPrefab = explosionPrefab;
        gm.fxMaterial = Fx["Add"];
        gm.burnFxPrefab = flamePrefab;
        gm.towerFirePrefab = towerFirePrefab;

        // --- tryb PC: luk w kadrze kamery (lewa strona, lekko pochylony), LPM naciaga
        var pcBowRoot = new GameObject("PcBow").transform;
        pcBowRoot.SetParent(cam.transform, false);
        pcBowRoot.localPosition = new Vector3(-0.2f, -0.075f, 0.52f);
        pcBowRoot.localRotation = Quaternion.Euler(0f, 9f, -11f);
        var pcBow = MakeBow(pcBowRoot, Vector3.zero, Quaternion.identity, 0.46f, false);
        pcBow.drawAction = new InputActionProperty(new InputAction("PcDraw", InputActionType.Button, "<Mouse>/leftButton"));
        pcBow.aimCamera = cam;
        pcBowRoot.gameObject.SetActive(false);

        var pcGo = new GameObject("PcPlayer");
        pcGo.transform.SetParent(gameplay, false);
        var pc = pcGo.AddComponent<PcPlayer>();
        pc.cam = cam;
        pc.bowRoot = pcBowRoot;
        pc.bow = pcBow;
        pc.standPos = PlayerPos;
        // x, promien, z: stol z miksturami, tablica, wiezyczka
        pc.obstacles = new[] { new Vector3(-2.35f, 0.35f, -0.55f), new Vector3(1.95f, 0.5f, 2.2f), new Vector3(0f, 1.7f, -3.55f) };
        pcGo.SetActive(false);

        var uiGo = new GameObject("ScreenUI");
        uiGo.transform.SetParent(gameplay, false);
        var ui = uiGo.AddComponent<ScreenUI>();
        ui.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Inter-SemiBold.ttf");
        ui.fontLight = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Inter-Regular.ttf");
        ui.fontDisplay = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Cinzel-Bold.ttf");
        ui.fontTitle = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/CinzelDecorative-Black.ttf");
        ui.player = pc;
        ui.volume = vol;
        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Settings + "/URP_Renderer.asset");
        ui.ssao = rendererData ? rendererData.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault() : null;
        gm.screen = ui;

        var platGo = new GameObject("Platform");
        platGo.transform.SetParent(gameplay, false);
        var plat = platGo.AddComponent<Platform>();
        plat.vrOnly = new[] { leftCtl.gameObject, rightCtl.gameObject, hud.menuInfo, hud.bigText.transform.parent.gameObject, orbGo };
        plat.pcPlayer = pc;
        plat.screenUI = ui;
        platGo.AddComponent<DemoShots>();
        plat.simulatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XriSamples + "/XR Interaction Simulator/XR Interaction Simulator.prefab");
        if (!ui.font) Debug.LogWarning("[Builder] Brak fontu Inter");

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log($"[Builder] Scena zapisana: {ScenePath} (drzewa: {placed})");
    }

    static void FixStarterMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { StarterAssets + "/Materials" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (!m || !m.shader) continue;
            var sn = m.shader.name;
            if (sn == "Standard" || sn.StartsWith("Legacy") || sn.StartsWith("Unlit/") || sn.Contains("InternalErrorShader"))
            {
                Color c = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                m.shader = sn.StartsWith("Unlit/") ? unlit : lit;
                m.SetColor("_BaseColor", c);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.4f);
                EditorUtility.SetDirty(m);
                Debug.Log("[Builder] Material sampla -> URP: " + m.name + " (" + sn + ")");
            }
        }
    }

    static bool InCastle(Vector3 p, float margin) =>
        p.x > -CastleX - margin && p.x < CastleX + margin &&
        p.z > CastleBack - 2.5f - margin && p.z < CastleFront + margin;

    /// <summary>Statyczna bryla: collider z siatki (strzaly sie wbijaja) + batching.</summary>
    static GameObject Solid(GameObject go)
    {
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        foreach (var t in go.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        return go;
    }

    /// <summary>Mur z odcinkow 6 m od a do b; blanki na zewnatrz (od srodka zamku).</summary>
    static void Wall(Transform parent, Vector3 a, Vector3 b, Vector3 center)
    {
        var d = b - a;
        float len = d.magnitude;
        d /= len;
        var n = Vector3.Cross(Vector3.up, d);
        if (Vector3.Dot(n, (a + b) * 0.5f - center) < 0f) n = -n;
        int k = Mathf.Max(1, Mathf.RoundToInt(len / 6f));
        float seg = len / k;
        var rot = Quaternion.LookRotation(n);
        for (int i = 0; i < k; i++)
        {
            var p = a + d * (seg * (i + 0.5f));
            p.y = 0f;
            Solid(Place("CastleWall", parent, p, rot, new Vector3(seg / 6f, 1f, 1f)));
        }
    }

    static void BuildCastle(Transform parent, Func<float, float, float> R)
    {
        float x = CastleX, zf = CastleFront, zb = CastleBack;
        var center = new Vector3(0f, 0f, (zf + zb) * 0.5f);
        Wall(parent, new Vector3(-2.7f, 0f, zf), new Vector3(-x, 0f, zf), center);   // od wiezy gracza w bok
        Wall(parent, new Vector3(2.7f, 0f, zf), new Vector3(x, 0f, zf), center);
        Wall(parent, new Vector3(-x, 0f, zf), new Vector3(-x, 0f, zb), center);       // boki
        Wall(parent, new Vector3(x, 0f, zf), new Vector3(x, 0f, zb), center);
        Wall(parent, new Vector3(-x, 0f, zb), new Vector3(-4f, 0f, zb), center);       // tyl do donzonu
        Wall(parent, new Vector3(x, 0f, zb), new Vector3(4f, 0f, zb), center);
        foreach (var p in new[] { new Vector3(-x, 0f, zf), new Vector3(x, 0f, zf), new Vector3(-x, 0f, zb), new Vector3(x, 0f, zb) })
            Solid(Place("CastleTower", parent, p, Quaternion.Euler(0f, R(0f, 360f), 0f)));
        Solid(Place("Keep", parent, new Vector3(0f, 0f, zb - 1f), Quaternion.identity));
        Solid(Place("House", parent, new Vector3(-x + 3.4f, 0f, -7.5f), Quaternion.LookRotation(Vector3.right)));
        Solid(Place("House", parent, new Vector3(x - 3.4f, 0f, -10.5f), Quaternion.LookRotation(Vector3.left)));
        Solid(Place("House", parent, new Vector3(-8.6f, 0f, zb + 3.2f), Quaternion.identity));
        foreach (var p in new[] { new Vector3(-9.6f, 0f, -4.3f), new Vector3(9.8f, 0f, -14.2f), new Vector3(3.4f, 0f, zb + 3.6f) })
            Place("Crates", parent, p, Quaternion.Euler(0f, R(0f, 360f), 0f));
        foreach (var s in new[] { -1f, 1f })
            Torch(parent, new Vector3(s * 2.1f, 0f, zb + 2.6f), false);   // przy bramie donzonu
    }

    /// <summary>Wejscie do jaskini goblinow na koncu sciezki + pochodnie i sztandary.</summary>
    static void Cave(Transform parent, int path)
    {
        var d = GoblinPaths.CaveDir(path);
        var side = Vector3.Cross(Vector3.up, d);
        var mouth = GoblinPaths.CaveMouth(path);
        mouth.y = Ground(mouth);
        var face = Quaternion.LookRotation(-d);
        Solid(Place("Cave", parent, mouth, face));
        foreach (var s in new[] { -1f, 1f })
        {
            var tp = mouth - d * 3.2f + side * s * 2.9f;
            tp.y = Ground(tp);
            Torch(parent, tp, false);
            var bp = mouth - d * 4.2f + side * s * 5.4f;
            bp.y = Ground(bp);
            Place("WarBanner", parent, bp, face * Quaternion.Euler(0f, -s * 15f, 0f));
        }
    }

    /// <summary>Oboz oblezniczy goblinow: ognisko, namioty, katapulta, palisada, sztandary.</summary>
    static void SiegeCamp(Transform parent, float angle, float r, Func<float, float, float> R)
    {
        var d = Dir(angle);
        var side = Vector3.Cross(Vector3.up, d);
        var c = d * r;
        var face = Quaternion.LookRotation(-d);
        Vector3 G(Vector3 p) { p.y = Ground(p); return p; }

        var cf = G(c);
        Place("Campfire", parent, cf, Quaternion.Euler(0f, R(0f, 360f), 0f));
        var fire = (GameObject)PrefabUtility.InstantiatePrefab(flamePrefab, parent);
        fire.transform.position = cf + Vector3.up * 0.1f;
        fire.transform.localScale = Vector3.one * 2.2f;
        fire.GetComponentInChildren<Light>().range = 14f;

        foreach (var off in new[] { d * 4.6f, side * 4.8f + d * 1.4f, -side * 4.8f + d * 1.4f })
        {
            var tp = G(c + off);
            var toFire = c - tp;
            toFire.y = 0f;
            Place("Tent", parent, tp, Quaternion.LookRotation(toFire) * Quaternion.Euler(0f, R(-12f, 12f), 0f));
        }
        Place("Catapult", parent, G(c - d * 5.2f), face * Quaternion.Euler(0f, R(-8f, 8f), 0f));
        foreach (var s in new[] { -1f, 1f })
        {
            Place("Palisade", parent, G(c - d * 8.2f + side * s * 5.3f) + Vector3.down * 0.15f, face * Quaternion.Euler(0f, -s * 16f, 0f));
            Place("WarBanner", parent, G(c - d * 6.8f + side * s * 9.4f), face * Quaternion.Euler(0f, s * 10f, 0f));
        }
        Place("Crates", parent, G(c + side * 2.6f - d * 2.2f), Quaternion.Euler(0f, R(0f, 360f), 0f));
    }

    // wszystkie sciezki, tez tych jaskin, ktore wynurza sie pozniej
    static bool NearPath(float angle, float r, float halfWidth) =>
        r < GoblinPaths.CaveR + 4f && GoblinPaths.Distance(Dir(angle) * r) < halfWidth + GoblinPaths.HalfWidth * 0.5f;

    static void Torch(Transform parent, Vector3 pos, bool withLight)
    {
        var t = Place("Torch", parent, pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
        var f = (GameObject)PrefabUtility.InstantiatePrefab(flamePrefab, t.transform);
        f.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        if (!withLight)
        {
            var l = f.GetComponentInChildren<Light>();
            if (l) Object.DestroyImmediate(l.gameObject);
        }
    }

    static void ConfigureRig(GameObject origin)
    {
        var loco = FindDeep(origin.transform, "Locomotion");
        foreach (var n in new[] { "Move", "Teleportation", "Climb", "Grab Move", "Jump", "Gravity", "Climb Teleport" })
        {
            var t = FindDeep(loco, n);
            if (t) t.gameObject.SetActive(false);
        }
        int managers = 0;
        foreach (var mb in origin.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (!mb || mb.GetType().Name != "ControllerInputActionManager") continue;
            managers++;
            var so = new SerializedObject(mb);
            var tp = so.FindProperty("m_TeleportInteractor");
            if (tp != null)
            {
                var ti = tp.objectReferenceValue as Component;
                if (ti) ti.gameObject.SetActive(false);
                tp.objectReferenceValue = null;
            }
            var sm = so.FindProperty("m_SmoothMotionEnabled");
            if (sm != null) sm.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Debug.Log("[Builder] Rig: wylaczono chodzenie/teleport, managerow kontrolerow: " + managers);
    }

    static void LogHierarchy(Transform t, int depth)
    {
        if (!t || depth > 3) return;
        var comps = string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
        Debug.Log("[Builder] " + new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + " [" + comps + "]");
        foreach (Transform c in t) LogHierarchy(c, depth + 1);
    }

    static HudBoard BuildHud(Transform parent)
    {
        var eye = PlayerPos + Vector3.up * 1.6f;
        var boardRoot = new GameObject("HudBoard").transform;
        boardRoot.SetParent(parent, false);
        boardRoot.position = new Vector3(1.95f, 9.0f, 2.2f);
        var flat = boardRoot.position - eye; flat.y = 0f;
        boardRoot.rotation = Quaternion.LookRotation(flat.normalized);

        GameObject Box(string n, Transform p, Vector3 lp, Vector3 s, Material m)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = n;
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(p, false);
            b.transform.localPosition = lp;
            b.transform.localScale = s;
            b.GetComponent<MeshRenderer>().sharedMaterial = m;
            return b;
        }

        Box("Post", boardRoot, new Vector3(0f, 0.62f, 0.06f), new Vector3(0.08f, 1.24f, 0.08f), Palette["WoodDark"]);
        Box("Board", boardRoot, new Vector3(0f, 1.46f, 0f), new Vector3(0.9f, 0.48f, 0.05f), Palette["WoodDark"]);
        Box("FrameTop", boardRoot, new Vector3(0f, 1.71f, -0.01f), new Vector3(0.98f, 0.05f, 0.07f), Palette["Wood"]);
        Box("FrameBottom", boardRoot, new Vector3(0f, 1.21f, -0.01f), new Vector3(0.98f, 0.05f, 0.07f), Palette["Wood"]);
        Box("FrameL", boardRoot, new Vector3(-0.465f, 1.46f, -0.01f), new Vector3(0.05f, 0.54f, 0.07f), Palette["Wood"]);
        Box("FrameR", boardRoot, new Vector3(0.465f, 1.46f, -0.01f), new Vector3(0.05f, 0.54f, 0.07f), Palette["Wood"]);
        Box("Divider", boardRoot, new Vector3(0f, 1.39f, -0.03f), new Vector3(0.008f, 0.2f, 0.01f), Palette["Wood"]);

        var parchment = new Color(0.98f, 0.92f, 0.75f);
        var gold = new Color(1f, 0.8f, 0.35f);
        float z = -0.03f;
        TextMesh T(string text, Vector3 lp, float h, Color c, TextAnchor a, bool title = false)
        {
            var tm = TextUtil.Make(boardRoot, text, h, c, a, title);
            tm.transform.localPosition = new Vector3(lp.x, lp.y, z);
            return tm;
        }

        var hud = boardRoot.gameObject.AddComponent<HudBoard>();
        hud.boardRoot = boardRoot.gameObject;
        T("Wieża Łucznika", new Vector3(0f, 1.62f, 0f), 0.058f, gold, TextAnchor.MiddleCenter, true);
        T("FALA", new Vector3(-0.21f, 1.5f, 0f), 0.032f, gold * 0.9f, TextAnchor.MiddleCenter, true);
        T("MONETY", new Vector3(0.21f, 1.5f, 0f), 0.032f, gold * 0.9f, TextAnchor.MiddleCenter, true);
        hud.waveText = T("-", new Vector3(-0.21f, 1.37f, 0f), 0.1f, parchment, TextAnchor.MiddleCenter);
        hud.scoreText = T("0", new Vector3(0.21f, 1.37f, 0f), 0.1f, parchment, TextAnchor.MiddleCenter);

        Transform Bar(string n, float y, Material fill, out Renderer fillR)
        {
            Box(n + "Back", boardRoot, new Vector3(0f, y, z * 0.5f), new Vector3(0.94f, 0.055f, 0.012f), Fx["BarBack"]);
            var pivot = new GameObject(n + "Pivot").transform;
            pivot.SetParent(boardRoot, false);
            pivot.localPosition = new Vector3(-0.45f, y, z * 0.8f);
            var f = Box(n + "Fill", pivot, new Vector3(0.45f, 0f, 0f), new Vector3(0.9f, 0.038f, 0.012f), fill);
            fillR = f.GetComponent<Renderer>();
            return pivot;
        }
        // pasek doswiadczenia na dole tablicy
        hud.xpBar = Bar("Xp", 1.262f, Fx["ManaFill"], out _);
        hud.levelText = T("POZIOM 1", new Vector3(0f, 1.262f, 0f), 0.026f, parchment, TextAnchor.MiddleCenter);
        hud.levelText.transform.localPosition += new Vector3(0f, 0f, -0.012f);


        // duzy napis nad polem bitwy
        var big = new GameObject("BigMessage").transform;
        big.SetParent(parent, false);
        big.position = new Vector3(0f, 13.4f, 11f);
        var bf = big.position - eye; bf.y = 0f;
        big.rotation = Quaternion.LookRotation(bf.normalized);
        hud.bigText = TextUtil.Make(big, "Wieża Łucznika", 0.85f, gold, TextAnchor.MiddleCenter, true);
        hud.subText = TextUtil.Make(big, "", 0.3f, Color.white, TextAnchor.UpperCenter);
        hud.subText.transform.localPosition = new Vector3(0f, -0.6f, 0f);

        // instrukcja nad kula
        var info = new GameObject("MenuInfo").transform;
        info.SetParent(parent, false);
        info.position = new Vector3(0f, 10.62f, 2.6f);
        var inf = info.position - eye; inf.y = 0f;
        info.rotation = Quaternion.LookRotation(inf.normalized);
        var txt = TextUtil.Make(info,
            "Lewa ręka trzyma łuk\n" +
            "Prawą złap cięciwę (spust), naciągnij i puść\n" +
            "MENU - pauza",
            0.032f, parchment, TextAnchor.LowerCenter);
        txt.lineSpacing = 1.1f;
        hud.menuInfo = info.gameObject;
        return hud;
    }

    static VolumeProfile CreatePostProfile()
    {
        var path = Settings + "/PostFX.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 1.0f;
        bloom.intensity.value = 1.4f;
        bloom.scatter.value = 0.72f;
        var tone = profile.Add<Tonemapping>(true);
        tone.mode.value = TonemappingMode.ACES;
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.value = 0.35f;
        ca.contrast.value = 12f;
        ca.saturation.value = 18f;
        var vig = profile.Add<Vignette>(true);
        vig.intensity.value = 0.18f;
        vig.smoothness.value = 0.5f;
        var dof = profile.Add<DepthOfField>(true);
        dof.active = false;
        dof.mode.value = DepthOfFieldMode.Gaussian;
        dof.gaussianStart.value = 0.3f;
        dof.gaussianEnd.value = 4f;
        dof.gaussianMaxRadius.value = 1.5f;
        dof.highQualitySampling.value = true;
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    // ------------------------------------------------------------------ screenshots (podglad / README)
    public static void BuildAndShotsBatch()
    {
        try
        {
            BuildAll();
            CaptureShots();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    public static void CaptureShotsBatch()
    {
        try
        {
            CaptureShots();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    [MenuItem("Wieża/Zrób screenshoty")]
    public static void CaptureShots()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory("Docs");
        bool asyncWas = EditorSettings.asyncShaderCompilation;
        EditorSettings.asyncShaderCompilation = false;
        var temp = new List<GameObject>();
        var bigMsg = GameObject.Find("BigMessage");
        if (bigMsg) bigMsg.SetActive(false);   // napis VR nad polem bitwy - z boku wyglada jak lustrzany

        // kilka goblinow i kula ognia do zdjecia
        var gob = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Goblin.prefab");
        var brute = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/GoblinBrute.prefab");
        var island = GameObject.Find("Island");
        var col = island ? island.GetComponent<Collider>() : null;
        islandCol = col;
        var rnd = new Random(5);
        for (int pi = 0; pi < GoblinPaths.Count; pi++)
        {
            float pa = pi;
            for (int i = 0; i < 4; i++)
            {
                float along = GoblinPaths.Length(pi) - (9f + i * 5.5f + (float)rnd.NextDouble() * 3f);
                var d = -GoblinPaths.DirAt(pi, along);
                var p = GoblinPaths.PointAt(pi, along) + Vector3.Cross(Vector3.up, d) * ((float)rnd.NextDouble() * 2f - 1f);
                p.y = Ground(p);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(i == 2 && pa == 0f ? brute : gob);
                g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-d));
                PoseGoblin(g.transform, i);
                temp.Add(g);
            }
        }
        var fb = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Fireball.prefab"));
        fb.transform.position = new Vector3(0.6f, 10.2f, 6.5f);
        fb.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.3f, 1f));
        temp.Add(fb);
        var ex = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Explosion.prefab"));
        ex.transform.position = Dir(50f) * 15f + Vector3.up * 0.5f;
        temp.Add(ex);

        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
        {
            if (ps.transform.parent && ps.transform.parent.GetComponentInParent<ParticleSystem>()) continue;
            ps.Simulate(ps.GetComponentInParent<Explosion>() ? 0.25f : 1.5f, true, true);
        }

        Shot("Docs/screenshot_gracz.png", new Vector3(0.15f, 10.65f, 1.3f), new Vector3(0f, 6f, 24f), 85f);  // rozgrzewka shaderow
        Shot("Docs/screenshot_gracz.png", new Vector3(0.15f, 10.65f, 1.3f), new Vector3(0f, 6f, 24f), 85f);
        Shot("Docs/screenshot_wieza.png", new Vector3(-16f, 9f, 26f), new Vector3(0f, 6f, 0f), 60f);
        Shot("Docs/screenshot_stol.png", new Vector3(-0.2f, 10.6f, 1.9f), new Vector3(-1.9f, 9.7f, 1.1f), 70f);
        Shot("Docs/screenshot_tablica.png", new Vector3(0.3f, 10.6f, 1.5f), new Vector3(1.95f, 10.3f, 2.2f), 60f);
        foreach (var t in temp) Object.DestroyImmediate(t);
        EditorSettings.asyncShaderCompilation = asyncWas;
        Debug.Log("[Builder] Screenshoty zapisane w Docs/");
    }

    static void PoseGoblin(Transform g, int i)
    {
        float s = Mathf.Sin(i * 1.7f);
        var legL = FindDeep(g, "LegL"); var legR = FindDeep(g, "LegR");
        var armL = FindDeep(g, "ArmL"); var armR = FindDeep(g, "ArmR");
        if (legL) legL.localRotation = Quaternion.Euler(s * 35f, 0, 0);
        if (legR) legR.localRotation = Quaternion.Euler(-s * 35f, 0, 0);
        if (armL) armL.localRotation = Quaternion.Euler(-s * 30f, 0, 0);
        if (armR) armR.localRotation = Quaternion.Euler(i % 2 == 0 ? -140f : -20f, 0, 0);
    }

    static void Shot(string file, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 1500f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = true;
        cam.allowMSAA = true;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        const int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
    }
}
