using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa.EditorTools
{
    /// <summary>Project, phone and quality settings, all in one readable place. Safe to run again.</summary>
    public static class ProjectSetup
    {
        const string Dir = "Assets/_Game/Settings/";

        /// The baked light keeps its full range on the phone, as on the computer. Unity shows this choice only in its window, not to scripts.
        static void FullLight()
        {
            var set = typeof(PlayerSettings).GetMethod("SetLightmapEncodingQualityForPlatform", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (set == null) { Debug.LogError("SETUP set Player > Android > Lightmap Encoding to High Quality by hand"); return; }
            var kind = set.GetParameters()[1].ParameterType;
            object target = set.GetParameters()[0].ParameterType == typeof(BuildTarget) ? BuildTarget.Android : "Android";
            set.Invoke(null, new[] { target, System.Enum.Parse(kind, "High") });
        }

        [MenuItem("Sapuwa/1 Project settings")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            Player();
            LayersAndPhysics();
            Quality();
            AssetDatabase.SaveAssets();
            Debug.Log("SETUP done");
        }

        static void Player()
        {
            PlayerSettings.companyName = "Sapuwa";
            PlayerSettings.productName = "Sapuwa (internal)";      // the public name is still to be chosen
            PlayerSettings.bundleVersion = "0.2.0";
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "com.sapuwa.internaltest");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            FullLight();
            PlayerSettings.gcIncremental = true;
            PlayerSettings.graphicsJobs = true;
            PlayerSettings.accelerometerFrequency = 0;
            PlayerSettings.legacyClampBlendShapeWeights = false;   // Sapuwa's grin goes beyond 100 %
            PlayerSettings.muteOtherAudioSources = false;
            PlayerSettings.enableFrameTimingStats = true;          // the quality governor reads them
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = ps.FindProperty("activeInputHandler");
            if (input != null) input.intValue = 1;                 // the new Input System only
            ps.ApplyModifiedPropertiesWithoutUndo();
        }

        static void LayersAndPhysics()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var l = tags.FindProperty("layers");
            l.GetArrayElementAtIndex(Layers.Solid).stringValue = "Solid";
            l.GetArrayElementAtIndex(Layers.SolidAndCamera).stringValue = "SolidAndCamera";
            l.GetArrayElementAtIndex(Layers.People).stringValue = "People";
            l.GetArrayElementAtIndex(Layers.Vehicle).stringValue = "Vehicle";
            tags.ApplyModifiedPropertiesWithoutUndo();
            // Nothing in the game falls or bounces by itself. Physics only answers questions, so it need not run every step.
            Physics.simulationMode = SimulationMode.Script;
            PlayerSettings.bakeCollisionMeshes = true;               // the shapes are made ready here, not on the phone
            Physics.autoSyncTransforms = false;
            Physics.reuseCollisionCallbacks = true;
        }

        struct Level
        {
            public string Name; public float Scale, ShadowDistance; public int Msaa, ShadowMap, Cascades, Soft, Lut, Lights, MipLimit; public float LodBias, MeshLod;
        }

        static void Quality()
        {
            var levels = new[]
            {
                new Level { Name = "Low", Scale = 0.8f, Msaa = 1, ShadowMap = 1024, ShadowDistance = 18, Cascades = 1, Soft = 0, Lut = 32, Lights = 0, MipLimit = 1, LodBias = 0.7f, MeshLod = 2f },
                new Level { Name = "Medium", Scale = 1f, Msaa = 2, ShadowMap = 2048, ShadowDistance = 34, Cascades = 2, Soft = 1, Lut = 32, Lights = 1, MipLimit = 0, LodBias = 1f, MeshLod = 1.2f },
                new Level { Name = "High", Scale = 1f, Msaa = 4, ShadowMap = 2048, ShadowDistance = 38, Cascades = 2, Soft = 2, Lut = 32, Lights = 1, MipLimit = 0, LodBias = 1.5f, MeshLod = 1f },
            };
            var post = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            string rp = Dir + "Sapuwa_Renderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rp);
            }
            renderer.postProcessData = post;
            renderer.renderingMode = RenderingMode.Forward;        // one sun and one bulb: cheaper than Forward+ on a phone
            renderer.depthPrimingMode = DepthPrimingMode.Disabled; // tile-based phones do this themselves
            EditorUtility.SetDirty(renderer);

            var assets = new UniversalRenderPipelineAsset[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                var q = levels[i];
                string path = Dir + "Sapuwa_URP_" + q.Name + ".asset";
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (!a)
                {
                    a = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(a, path);
                }
                var s = new SerializedObject(a);
                void Set(string n, object v)
                {
                    var p = s.FindProperty(n);
                    if (p == null) { Debug.LogWarning("SETUP no pipeline property " + n); return; }
                    if (v is bool b) p.boolValue = b;
                    else if (v is float f) p.floatValue = f;
                    else p.intValue = System.Convert.ToInt32(v);
                }
                Set("m_RequireDepthTexture", false);
                Set("m_RequireOpaqueTexture", false);
                Set("m_SupportsTerrainHoles", false);
                Set("m_SupportsHDR", true);
                Set("m_HDRColorBufferPrecision", 0);               // 32 bit: no alpha, half the memory traffic
                Set("m_MSAA", q.Msaa);
                Set("m_RenderScale", q.Scale);
                Set("m_UpscalingFilter", 0);
                Set("m_EnableLODCrossFade", false);
                Set("m_LightProbeSystem", 0);
                Set("m_MainLightRenderingMode", 1);
                Set("m_MainLightShadowsSupported", true);
                Set("m_MainLightShadowmapResolution", q.ShadowMap);
                Set("m_AdditionalLightsRenderingMode", q.Lights);  // the bulb in the shop
                Set("m_AdditionalLightsPerObjectLimit", 1);
                Set("m_AdditionalLightShadowsSupported", false);
                Set("m_ReflectionProbeBlending", false);
                Set("m_ReflectionProbeBoxProjection", false);
                Set("m_ShadowDistance", q.ShadowDistance);
                Set("m_ShadowCascadeCount", q.Cascades);
                Set("m_Cascade2Split", 0.24f);
                Set("m_CascadeBorder", 0.15f);
                Set("m_ShadowDepthBias", 1.0f);
                Set("m_ShadowNormalBias", 0.6f);
                Set("m_SoftShadowsSupported", q.Soft > 0);
                Set("m_SoftShadowQuality", Mathf.Max(q.Soft, 1));
                Set("m_UseSRPBatcher", true);
                Set("m_SupportsDynamicBatching", false);
                Set("m_MixedLightingSupported", true);
                Set("m_SupportsLightCookies", false);
                Set("m_SupportsLightLayers", false);
                Set("m_UseAdaptivePerformance", false);
                Set("m_ColorGradingMode", 1);              // the film look goes into the colour table, not into every pixel
                Set("m_ColorGradingLutSize", q.Lut);
                Set("m_UseFastSRGBLinearConversion", q.Name == "Low");
                Set("m_SupportDataDrivenLensFlare", false);
                Set("m_SupportScreenSpaceLensFlare", false);
                s.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
                assets[i] = a;
            }
            GraphicsSettings.defaultRenderPipeline = assets[1];
            GraphicsSettings.lightsUseLinearIntensity = true;
            // Only the picture effects of Evening_Look go into the game. Without this URP packs 2400 shader versions for effects nobody uses.
            GraphicsSettings.GetRenderPipelineSettings<URPShaderStrippingSetting>().stripUnusedPostProcessingVariants = true;
            var shared = GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>();
            if (shared) EditorUtility.SetDirty(shared);
            GraphicsSettings.lightsUseColorTemperature = false;

            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var list = qs.FindProperty("m_QualitySettings");
            list.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++) list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = levels[i].Name;
            var per = qs.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; per != null && i < per.arraySize; i++) per.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1;
            qs.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < levels.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = assets[i];
                QualitySettings.vSyncCount = 0;
                QualitySettings.shadowmaskMode = ShadowmaskMode.DistanceShadowmask;
                QualitySettings.skinWeights = SkinWeights.FourBones;
                QualitySettings.lodBias = levels[i].LodBias;
                QualitySettings.meshLodThreshold = levels[i].MeshLod;
                QualitySettings.globalTextureMipmapLimit = levels[i].MipLimit;
                QualitySettings.anisotropicFiltering = i == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
                QualitySettings.streamingMipmapsActive = true;
                QualitySettings.streamingMipmapsMemoryBudget = i == 0 ? 192 : i == 1 ? 320 : 512;
                QualitySettings.asyncUploadTimeSlice = 2;
                QualitySettings.asyncUploadBufferSize = 16;
                QualitySettings.realtimeReflectionProbes = false;
            }
            QualitySettings.SetQualityLevel(2, false);
        }
    }
}
