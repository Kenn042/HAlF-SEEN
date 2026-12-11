using System.Linq;
using System.Text;
using HalfSeen.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HalfSeen.Editor
{
    /// <summary>One-click project setup under Tools > HALF-SEEN.</summary>
    public static class HalfSeenSetupMenu
    {
        private const string Menu = "Tools/HALF-SEEN/";
        private const string ConfigPath = "Assets/_HalfSeen/Config/BalanceConfig.asset";
        private static readonly string[] RequiredScenes = { "Title", "Game" };

        [MenuItem(Menu + "Setup Layers", priority = 1)]
        public static void SetupLayers()
        {
            Object asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").First();
            var tagManager = new SerializedObject(asset);
            SerializedProperty layers = tagManager.FindProperty("layers");

            for (int i = 0; i < GameLayers.Names.Length; i++)
            {
                int index = GameLayers.FirstIndex + i;
                string wanted = GameLayers.Names[i];
                SerializedProperty slot = layers.GetArrayElementAtIndex(index);

                if (slot.stringValue == wanted) continue;
                if (!string.IsNullOrEmpty(slot.stringValue))
                {
                    Debug.LogError($"[HALF-SEEN] Layer {index} is already '{slot.stringValue}', expected '{wanted}'. Not changed.");
                    continue;
                }
                slot.stringValue = wanted;
            }

            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("[HALF-SEEN] Setup Layers finished.");
        }

        [MenuItem(Menu + "Create BalanceConfig", priority = 2)]
        public static void CreateBalanceConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<BalanceConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[HALF-SEEN] Created " + ConfigPath);
            }
            else
            {
                Debug.Log("[HALF-SEEN] BalanceConfig already exists.");
            }
            Selection.activeObject = config;
        }

        [MenuItem(Menu + "Validate Project", priority = 3)]
        public static void ValidateProject()
        {
            var report = new StringBuilder("[HALF-SEEN] Validate Project\n");
            bool ok = true;

            ok &= Check(report, "URP is the active render pipeline",
                GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset);

            for (int i = 0; i < GameLayers.Names.Length; i++)
            {
                int index = GameLayers.FirstIndex + i;
                ok &= Check(report, $"Layer {index} = {GameLayers.Names[i]}",
                    LayerMask.LayerToName(index) == GameLayers.Names[i]);
            }

            var fishNet = UnityEditor.PackageManager.PackageInfo.FindForAssembly(
                typeof(FishNet.Managing.NetworkManager).Assembly);
            ok &= Check(report, "FishNet " + (fishNet != null ? fishNet.version : "(in Assets)"), true);

            ok &= Check(report, "BalanceConfig asset",
                AssetDatabase.LoadAssetAtPath<BalanceConfig>(ConfigPath) != null);

            foreach (string scene in RequiredScenes)
            {
                bool inBuild = EditorBuildSettings.scenes.Any(s =>
                    s.enabled && System.IO.Path.GetFileNameWithoutExtension(s.path) == scene);
                ok &= Check(report, $"Scene '{scene}' in Build Settings (created in Phase 2)", inBuild);
            }

            if (ok) Debug.Log(report.ToString());
            else Debug.LogWarning(report.ToString());
        }

        /// <summary>Batchmode entry point: runs every Phase 1 step in order.</summary>
        public static void RunAll()
        {
            SetupLayers();
            CreateBalanceConfig();
            ValidateProject();
        }

        private static bool Check(StringBuilder report, string label, bool passed)
        {
            report.AppendLine(passed
                ? $"<color=green>[OK]</color> {label}"
                : $"<color=red>[MISSING]</color> {label}");
            return passed;
        }
    }
}
