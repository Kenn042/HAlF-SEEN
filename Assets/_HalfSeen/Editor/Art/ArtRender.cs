using System.Linq;
using HalfSeen.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// D1 render foundation: URP "High" and "Laptop" presets, the Decal feature, and the
    /// post-processing profiles. Safe to run again: it updates what it made before.
    /// </summary>
    public static class ArtRender
    {
        public const string ArtFolder = "Assets/_HalfSeen/Art";
        private const string RenderFolder = ArtFolder + "/Render";
        public const string VolumeFolder = ArtFolder + "/Volumes";
        private const string ResourcesFolder = "Assets/_HalfSeen/Resources";

        private const string HighAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string HighRendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string LaptopAssetPath = RenderFolder + "/HS_Laptop_RPAsset.asset";
        private const string LaptopRendererPath = RenderFolder + "/HS_Laptop_Renderer.asset";
        private const string PresetsPath = ResourcesFolder + "/" + RenderPresets.ResourceName + ".asset";

        public const string GlobalProfile = "PP_Global";
        public const string ZoneAProfile = "PP_ZoneA_BankHall";
        public const string ZoneDProfile = "PP_ZoneD_Corridor";
        public const string ZoneCProfile = "PP_ZoneC_Vault";

        // High preset.
        private const int HighMsaa = 2;
        private const float HighShadowDistance = 40f;
        private const int HighCascades = 2;
        // Laptop preset.
        private const int LaptopMsaa = 1;
        private const float LaptopShadowDistance = 20f;
        private const int LaptopCascades = 1;

        [MenuItem("Tools/HALF-SEEN/Art/Setup Render", priority = 60)]
        public static void Setup()
        {
            EnsureFolder(ArtFolder);
            EnsureFolder(RenderFolder);
            EnsureFolder(VolumeFolder);
            EnsureFolder(ResourcesFolder);

            var highAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(HighAssetPath);
            var highRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(HighRendererPath);
            if (highAsset == null || highRenderer == null)
            {
                Debug.LogError("[HALF-SEEN] PC_RPAsset or PC_Renderer is missing; render setup skipped.");
                return;
            }

            EnsureDecal(highRenderer);
            ConfigurePipeline(highAsset, HighMsaa, HighShadowDistance, HighCascades);

            if (AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(LaptopRendererPath) == null)
                AssetDatabase.CopyAsset(HighRendererPath, LaptopRendererPath);
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(LaptopAssetPath) == null)
                AssetDatabase.CopyAsset(HighAssetPath, LaptopAssetPath);
            var laptopRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(LaptopRendererPath);
            var laptopAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(LaptopAssetPath);
            EnsureDecal(laptopRenderer);
            foreach (ScriptableRendererFeature feature in laptopRenderer.rendererFeatures)
                if (feature != null && feature.GetType().Name == "ScreenSpaceAmbientOcclusion") feature.SetActive(false);
            EditorUtility.SetDirty(laptopRenderer);
            ConfigurePipeline(laptopAsset, LaptopMsaa, LaptopShadowDistance, LaptopCascades);
            UseRenderer(laptopAsset, laptopRenderer);

            var presets = AssetDatabase.LoadAssetAtPath<RenderPresets>(PresetsPath);
            if (presets == null)
            {
                presets = ScriptableObject.CreateInstance<RenderPresets>();
                AssetDatabase.CreateAsset(presets, PresetsPath);
            }
            presets.High = highAsset;
            presets.Laptop = laptopAsset;
            EditorUtility.SetDirty(presets);

            BuildProfiles();
            AssetDatabase.SaveAssets();
            Debug.Log("[HALF-SEEN] Art render setup finished.");
        }

        // ---------- Pipeline ----------

        private static void ConfigurePipeline(UniversalRenderPipelineAsset asset, int msaa, float shadowDistance, int cascades)
        {
            var so = new SerializedObject(asset);
            so.FindProperty("m_SupportsHDR").boolValue = true;
            so.FindProperty("m_MSAA").intValue = msaa;
            so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            so.FindProperty("m_ShadowDistance").floatValue = shadowDistance;
            so.FindProperty("m_ShadowCascadeCount").intValue = cascades;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void UseRenderer(UniversalRenderPipelineAsset asset, ScriptableRendererData renderer)
        {
            var so = new SerializedObject(asset);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void EnsureDecal(ScriptableRendererData data)
        {
            if (data.rendererFeatures.Any(f => f is DecalRendererFeature)) return;
            var decal = ScriptableObject.CreateInstance<DecalRendererFeature>();
            decal.name = "Decal";
            AssetDatabase.AddObjectToAsset(decal, data);
            AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(decal, out string _, out long localId);

            var so = new SerializedObject(data);
            SerializedProperty features = so.FindProperty("m_RendererFeatures");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = decal;
            SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        // ---------- Post-processing profiles ----------

        private static void BuildProfiles()
        {
            VolumeProfile global = Profile(GlobalProfile);
            var tonemapping = Add<Tonemapping>(global);
            tonemapping.mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(global);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.8f);
            bloom.scatter.Override(0.65f);
            bloom.downscale.Override(BloomDownscaleMode.Half);
            var colour = Add<ColorAdjustments>(global);
            colour.contrast.Override(8f);
            colour.saturation.Override(4f);
            var vignette = Add<Vignette>(global);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            // Zone A, bank hall: warm and a little punchier.
            VolumeProfile zoneA = Profile(ZoneAProfile);
            Add<WhiteBalance>(zoneA).temperature.Override(18f);
            var aColour = Add<ColorAdjustments>(zoneA);
            aColour.contrast.Override(14f);
            aColour.saturation.Override(6f);

            // Zone D, security corridor: cold, teal and darker, so the lasers own the frame.
            VolumeProfile zoneD = Profile(ZoneDProfile);
            var dBalance = Add<WhiteBalance>(zoneD);
            dBalance.temperature.Override(-22f);
            dBalance.tint.Override(-6f);
            var dColour = Add<ColorAdjustments>(zoneD);
            dColour.postExposure.Override(-0.35f);
            dColour.contrast.Override(16f);
            dColour.colorFilter.Override(new Color(0.86f, 1f, 1f));
            dColour.saturation.Override(-6f);

            // Zone C, vault: neutral cold and crisp.
            VolumeProfile zoneC = Profile(ZoneCProfile);
            Add<WhiteBalance>(zoneC).temperature.Override(-10f);
            var cColour = Add<ColorAdjustments>(zoneC);
            cColour.contrast.Override(18f);
            cColour.saturation.Override(-8f);
        }

        /// <summary>Loads the profile, emptied, or creates it. Keeps the asset's GUID between runs.</summary>
        private static VolumeProfile Profile(string name)
        {
            string path = $"{VolumeFolder}/{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                return profile;
            }
            foreach (VolumeComponent component in profile.components.ToArray())
            {
                profile.Remove(component.GetType());
                Object.DestroyImmediate(component, true);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            return component;
        }

        public static VolumeProfile LoadProfile(string name) =>
            AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{VolumeFolder}/{name}.asset");

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
