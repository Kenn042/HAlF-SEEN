using System.Linq;
using FishNet.Component.Transforming;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Managing.Observing;
using FishNet.Observing;
using FishNet.Managing.Transporting;
using FishNet.Object;
using FishNet.Transporting.Tugboat;
using HalfSeen.Core;
using HalfSeen.Net;
using HalfSeen.Lasers;
using HalfSeen.Loot;
using HalfSeen.Player;
using HalfSeen.Roles;
using HalfSeen.Round;
using HalfSeen.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HalfSeen.Editor
{
    /// <summary>Builds the player prefab and the Title and Game scenes.</summary>
    public static class NetworkSceneBuilder
    {
        private const string Root = "Assets/_HalfSeen/";
        private const string ConfigPath = Root + "Config/BalanceConfig.asset";
        private const string PlayerPath = Root + "Prefabs/Player.prefab";
        private const string TitlePath = Root + "Scenes/Title.unity";
        private const string GamePath = Root + "Scenes/Game.unity";
        private const string SpawnablesPath = "Assets/DefaultPrefabObjects.asset";
        private const string ReleasePath = "Builds/HALF-SEEN/HALF-SEEN.exe";
        private const string DevelopmentPath = "Builds/HALF-SEEN-Dev/HALF-SEEN.exe";

        [MenuItem("Tools/HALF-SEEN/Create Network Scenes", priority = 20)]
        public static void CreateNetworkScenes()
        {
            if (System.IO.File.Exists(GamePath) && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("HALF-SEEN", "This rebuilds the Title and Game scenes and the Player prefab. Hand edits in them are lost.", "Rebuild", "Cancel"))
                return;

            HalfSeenSetupMenu.SetupLayers();
            HalfSeenSetupMenu.CreateBalanceConfig();
            Art.ArtRender.Setup();
            Art.ArtFonts.Build();
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfig>(ConfigPath);

            NetworkObject player = CreatePlayerPrefab(config);
            CreateGameScene(config);
            CreateTitleScene(config, player);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TitlePath, true),
                new EditorBuildSettingsScene(GamePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[HALF-SEEN] Create Network Scenes finished.");
        }

        /// <summary>The build for laptops without Unity.</summary>
        [MenuItem("Tools/HALF-SEEN/Build Windows", priority = 40)]
        public static void BuildRelease() => Build(ReleasePath, BuildOptions.None);

        /// <summary>For the automatic network tests (NetAutoTest needs a development build).</summary>
        [MenuItem("Tools/HALF-SEEN/Build Windows (Development)", priority = 41)]
        public static void BuildDevelopment() => Build(DevelopmentPath, BuildOptions.Development);

        private static void Build(string path, BuildOptions options)
        {
            PlayerSettings.companyName = "HALF-SEEN";
            PlayerSettings.productName = "HALF-SEEN";
            PlayerSettings.runInBackground = true; // a host minimised on a LAN must keep the game running
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; // F11 toggles fullscreen
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = options
            });
            bool ok = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            Debug.Log($"[HALF-SEEN] Build {report.summary.result}: {path} ({report.summary.totalSize / (1024 * 1024)} MB)");
            if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
        }

        private static NetworkObject CreatePlayerPrefab(BalanceConfig config)
        {
            var root = new GameObject("Player");
            var controller = root.AddComponent<CharacterController>();
            controller.height = config.standHeight;
            controller.center = Vector3.up * (config.standHeight * 0.5f);
            controller.radius = 0.35f;

            Transform visuals = Child(root.transform, "Visuals", Vector3.zero);
            Renderer body = Shape(visuals, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.7f, 0f), 0.7f,
                Materials.Get("PlayerBody", new Color(0.3f, 0.33f, 0.4f)));
            Renderer head = Shape(visuals, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.58f, 0f), 0.44f,
                Materials.Get("PlayerHead", Color.white));

            Transform eye = Child(root.transform, "Eye", Vector3.up * (config.standHeight - 0.15f));
            var camera = eye.gameObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 75f;
            camera.enabled = false;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var listener = eye.gameObject.AddComponent<AudioListener>();
            listener.enabled = false;

            root.AddComponent<NetworkObject>();
            var sync = root.AddComponent<NetworkTransform>();
            Set(sync, "_clientAuthoritative", true);
            Set(sync, "_synchronizeScale", false);
            Set(sync, "_interpolation", 3);

            var identity = root.AddComponent<PlayerIdentity>();
            Set(identity, "head", head);
            Set(identity, "body", body);

            var movement = root.AddComponent<FirstPersonController>();
            Set(movement, "config", config);
            Set(movement, "eye", eye);
            Set(movement, "visuals", visuals);

            var look = root.AddComponent<PlayerLook>();
            Set(look, "config", config);
            Set(look, "eye", eye);
            Set(look, "eyeCamera", camera);
            Set(look, "listener", listener);
            root.AddComponent<RoleVision>();
            Set(root.AddComponent<CarryInteractor>(), "config", config);
            Set(root.AddComponent<LaserPing>(), "config", config);

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = GameLayers.Player;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<NetworkObject>();
        }

        private static void CreateGameScene(BalanceConfig config)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCamera(new Vector3(0f, 25f, -12f), Quaternion.Euler(50f, 0f, 0f));
            VaultBuilder.BuildInto();
            Art.ArtVolumes.BuildInto();

            var round = new GameObject("RoundManager");
            round.AddComponent<NetworkObject>();
            round.AddComponent<VoteManager>();
            Set(round.AddComponent<HalfSeen.Replay.ReplayRecorder>(), "config", config);
            round.AddComponent<HalfSeen.Stats.RoundLogger>();
            Set(round.AddComponent<RoundManager>(), "config", config);
            LootBuilder.Build(config);
            LaserBuilder.Build(config);
            CipherBuilder.Build(config);
            Art.ArtZoneD.BuildInto();
            Art.ArtZoneC.BuildInto();
            Art.ArtZoneA.BuildInto();
            Art.ArtLighting.SetupGame();

            var ui = new GameObject("GameUI");
            Set(ui.AddComponent<HudUI>(), "config", config);
            Set(ui.AddComponent<BriefingUI>(), "config", config);
            ui.AddComponent<VoteUI>();
            ui.AddComponent<ResultUI>();
            ui.AddComponent<HalfSeen.Replay.ReplayPlayer>();
            ui.AddComponent<ReplayUI>();
            ui.AddComponent<ScreenFade>();
            Set(ui.AddComponent<DemoDebugUI>(), "config", config);
            EditorSceneManager.SaveScene(scene, GamePath);
            AssignSceneIds(scene);
            EditorSceneManager.SaveScene(scene, GamePath);
            Art.LaserPathValidator.Run();
        }

        private static void CreateTitleScene(BalanceConfig config, NetworkObject player)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera titleCamera = AddCamera(new Vector3(1.8f, 1.8f, -2.0f), Quaternion.identity);
            titleCamera.gameObject.AddComponent<AudioListener>();
            titleCamera.gameObject.AddComponent<HalfSeen.Art.TitleFlythrough>();
            titleCamera.fieldOfView = 62f;
            Art.ArtZoneA.BuildStandalone();
            Art.ArtVolumes.BuildTitle();
            Art.ArtLighting.SetupTitle();
            var title = new GameObject("TitleUI");
            title.AddComponent<TitleUI>();
            title.AddComponent<ScreenFade>();

            var go = new GameObject("NetworkManager");
            var manager = go.AddComponent<NetworkManager>();
            // Without a scene condition, clients get scene objects before they have loaded the scene.
            var observers = go.AddComponent<ObserverManager>();
            var sceneCondition = AssetDatabase.LoadAssetAtPath<ObserverCondition>(
                AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("SceneCondition t:ObserverCondition")[0]));
            var serialized = new SerializedObject(observers);
            SerializedProperty conditions = serialized.FindProperty("_defaultConditions");
            conditions.arraySize = 1;
            conditions.GetArrayElementAtIndex(0).objectReferenceValue = sceneCondition;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[HALF-SEEN] ObserverManager uses " + AssetDatabase.GetAssetPath(sceneCondition));

            var transportManager = go.AddComponent<TransportManager>();
            transportManager.Transport = go.AddComponent<Tugboat>();

            var spawnables = AssetDatabase.LoadAssetAtPath<DefaultPrefabObjects>(SpawnablesPath);
            spawnables.AddObject(player, true);
            EditorUtility.SetDirty(spawnables);
            manager.SpawnablePrefabs = spawnables;

            Set(go.AddComponent<LanLobby>(), "config", config);
            Set(go.AddComponent<NetBootstrap>(), "playerPrefab", player);

            EditorSceneManager.SaveScene(scene, TitlePath);
        }

        /// <summary>
        /// Scene NetworkObjects need a scene id. FishNet sets it in OnValidate, which does not run in
        /// batchmode, so call FishNet's own (internal) generator directly.
        /// </summary>
        internal static void AssignSceneIds(UnityEngine.SceneManagement.Scene scene)
        {
            var method = typeof(NetworkObject).GetMethod("CreateSceneId",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (method == null)
            {
                Debug.LogError("[HALF-SEEN] FishNet CreateSceneId not found; open the Game scene and save it once by hand.");
                return;
            }
            object[] args = { scene, true, 0 };
            method.Invoke(null, args);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[HALF-SEEN] Scene ids set for {args[2]} NetworkObject(s).");
        }

        private static Camera AddCamera(Vector3 position, Quaternion rotation)
        {
            var camera = new GameObject("SceneCamera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiFactory.Background;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera;
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static Renderer Shape(Transform parent, PrimitiveType type, string name, Vector3 position, float scale, Material material)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = Vector3.one * scale;
            var renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        internal static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[HALF-SEEN] {target.GetType().Name} has no field {field}");
                return;
            }
            switch (value)
            {
                case bool b: property.boolValue = b; break;
                case int i: property.intValue = i; break;
                case float f: property.floatValue = f; break;
                case Vector3 v: property.vector3Value = v; break;
                case Object o: property.objectReferenceValue = o; break;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
