using System.Collections.Generic;
using System.Diagnostics;
using HalfSeen.Art;
using HalfSeen.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// D7, light and atmosphere. Scene build: darker trilight ambient instead of the flat grey, subtle fog,
    /// weak sky reflections, one box-projected reflection probe per zone (baked to textures right away, so a
    /// scene rebuild keeps them) and rotating alarm beacons. "Bake Lighting" adds baked indirect light and
    /// light probes to the Game scene; it is optional and must be re-run after Create Network Scenes.
    /// </summary>
    public static class ArtLighting
    {
        public const string RootName = "ART_Lighting";
        private const string ProbeFolder = "Assets/_HalfSeen/Art/Probes";
        private const int ProbeResolution = 128;

        // Layers a probe must not capture: role-only sensor visuals and players.
        private const int ProbeMask = ~((1 << GameLayers.LaserVisuals) | (1 << GameLayers.CipherUV) |
                                        (1 << GameLayers.AcousticWaves) | (1 << GameLayers.PowerCables) |
                                        (1 << GameLayers.Player));

        private static readonly (string name, Vector3 centre, Vector3 size)[] GameProbes =
        {
            ("ZoneA_BankHall", new Vector3(0f, 3f, 0f), new Vector3(8f, 6f, 8f)),
            ("ZoneD_Corridor", new Vector3(0f, 1.4f, 8f), new Vector3(2.8f, 2.8f, 8f)),
            ("ZoneD_LaserHall", new Vector3(0f, 1.5f, 24f), new Vector3(8f, 3f, 24f)),
            ("ZoneC_Antechamber", new Vector3(0f, 1.7f, 40f), new Vector3(12f, 3.4f, 8f)),
            ("ZoneC_Vault", new Vector3(0f, 1.7f, 49f), new Vector3(12f, 3.4f, 10f)),
            ("ZoneC_CipherRoom", new Vector3(13f, 1.5f, 39f), new Vector3(6f, 3f, 10f)),
        };

        /// <summary>Game scene: atmosphere, probes and beacons. Called by Create Network Scenes after the zones.</summary>
        public static void SetupGame()
        {
            Transform root = ArtKit.NewRoot(RootName);
            Atmosphere(0.016f);
            Beacons(root);
            Probes(root, "Game", GameProbes);
            Debug.Log("[HALF-SEEN] Art lighting set up (Game).");
        }

        /// <summary>Title scene: the bank hall only.</summary>
        public static void SetupTitle()
        {
            Transform root = ArtKit.NewRoot(RootName);
            Atmosphere(0.012f);
            Probes(root, "Title", new[] { GameProbes[0] });
        }

        private static void Atmosphere(float fogDensity)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.3f, 0.29f, 0.28f);
            RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.21f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.09f, 0.09f);
            // The sky reflection made dark marble and brass look blue; the zone probes take over inside.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f);
        }

        // ---------- Reflection probes ----------

        private static void Probes(Transform root, string scene, (string name, Vector3 centre, Vector3 size)[] zones)
        {
            ArtRender.EnsureFolder(ProbeFolder);
            GameObject lasers = GameObject.Find("Lasers");
            bool lasersOn = lasers != null && lasers.activeSelf;
            if (lasers != null) lasers.SetActive(false); // their lines sit at the origin in the editor

            bool async = EditorSettings.asyncShaderCompilation;
            EditorSettings.asyncShaderCompilation = false;
            foreach (var zone in zones)
            {
                var go = new GameObject("Probe_" + zone.name);
                go.transform.SetParent(root, false);
                go.transform.position = zone.centre;
                var probe = go.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Custom;
                probe.size = zone.size + Vector3.one * 0.4f;
                probe.boxProjection = true;
                probe.resolution = ProbeResolution;
                probe.hdr = true;
                probe.cullingMask = ProbeMask;
                probe.blendDistance = 1f;
                probe.importance = 1;
                string path = $"{ProbeFolder}/{scene}_{zone.name}.exr";
                if (Lightmapping.BakeReflectionProbe(probe, path))
                {
                    AssetDatabase.ImportAsset(path);
                    probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                }
                else Debug.LogWarning("[HALF-SEEN] Reflection probe bake failed: " + zone.name);
            }
            EditorSettings.asyncShaderCompilation = async;
            if (lasers != null) lasers.SetActive(lasersOn);
        }

        // ---------- Alarm beacons ----------

        private static void Beacons(Transform root)
        {
            var parent = new GameObject("AlarmBeacons").transform;
            parent.SetParent(root, false);
            // (wall point, direction into the room): corridor end, antechamber, vault.
            (Vector3 at, Vector3 inward)[] spots =
            {
                (new Vector3(-3.85f, 2.6f, 34.2f), Vector3.right), (new Vector3(3.85f, 2.6f, 34.2f), Vector3.left),
                (new Vector3(-5.85f, 3.0f, 38.2f), Vector3.right), (new Vector3(5.85f, 3.0f, 46.2f), Vector3.left),
            };
            var pivots = new List<Transform>();
            var lights = new List<Light>();
            var domes = new List<Renderer>();
            Material red = ArtKit.Mat("EmissiveRed");
            foreach (var (at, inward) in spots)
            {
                Vector3 centre = at + inward * 0.16f;
                ArtKit.Box(parent, "BeaconBracket", at + inward * 0.06f, new Vector3(0.12f + Mathf.Abs(inward.x) * 0.0f, 0.06f, 0.12f), "SteelPainted");
                GameObject dome = ArtMeshBuilder.Place(parent, "BeaconDome", ArtMeshBuilder.Cylinder(0.08f, 0.16f, 16, 1f), red,
                    centre + Vector3.up * 0.11f, Quaternion.identity, 0);
                GameObjectUtility.SetStaticEditorFlags(dome, 0);
                domes.Add(dome.GetComponent<Renderer>());
                ArtMeshBuilder.Place(parent, "BeaconBase", ArtMeshBuilder.Cylinder(0.1f, 0.05f, 16, 1f), ArtKit.Mat("BlackRubber"),
                    centre + Vector3.up * 0.03f, Quaternion.identity, 0);

                var pivot = new GameObject("BeaconPivot").transform;
                pivot.SetParent(parent, false);
                pivot.position = centre + Vector3.up * 0.11f;
                pivots.Add(pivot);
                var light = new GameObject("BeaconLight").AddComponent<Light>();
                light.transform.SetParent(pivot, false);
                light.transform.localRotation = Quaternion.Euler(12f, 0f, 0f); // sweeps slightly downwards
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.08f, 0.04f);
                light.range = 11f;
                light.spotAngle = 50f;
                light.innerSpotAngle = 20f;
                light.shadows = LightShadows.None;
                light.lightmapBakeType = LightmapBakeType.Realtime;
                lights.Add(light);
            }
            var beacons = parent.gameObject.AddComponent<AlarmBeacons>();
            var serialized = new SerializedObject(beacons);
            Fill(serialized.FindProperty("pivots"), pivots);
            Fill(serialized.FindProperty("lights"), lights);
            Fill(serialized.FindProperty("domes"), domes);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Fill<T>(SerializedProperty list, List<T> items) where T : Object
        {
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        // ---------- Baked indirect light ----------

        private const string GamePath = "Assets/_HalfSeen/Scenes/Game.unity";
        private const float SmallObject = 0.6f; // metres; smaller meshes take light from probes, not lightmaps

        [MenuItem("Tools/HALF-SEEN/Art/Bake Lighting", priority = 80)]
        public static void BakeLighting()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("HALF-SEEN",
                    "Bakes indirect light and light probes into the Game scene. It can take 10-30 minutes; keep the Editor open.", "Bake", "Cancel"))
                return;
            var scene = EditorSceneManager.OpenScene(GamePath);
            PrepareForBake();
            Lightmapping.lightingSettings = BakeSettings();
            var clock = Stopwatch.StartNew();
            bool ok = Lightmapping.Bake();
            Debug.Log($"[HALF-SEEN] Bake Lighting {(ok ? "finished" : "FAILED")} in {clock.Elapsed.TotalMinutes:F1} min");
            EditorSceneManager.SaveScene(scene);
        }

        private static LightingSettings BakeSettings()
        {
            const string path = "Assets/_HalfSeen/Art/Render/HS_Lighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = new LightingSettings { name = "HS_Lighting" };
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapResolution = 6f;
            settings.lightmapPadding = 2;
            settings.lightmapMaxSize = 1024;
            settings.directSampleCount = 16;
            settings.indirectSampleCount = 96;
            settings.environmentSampleCount = 32;
            settings.maxBounces = 2;
            settings.ao = true;
            settings.aoMaxDistance = 0.6f;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// <summary>
        /// Art lights become Mixed (indirect baked, direct and shadows stay realtime). Flickering, alarm and
        /// beacon lights stay realtime. Small props use probes. A probe grid covers the walkable rooms.
        /// </summary>
        private static void PrepareForBake()
        {
            var flickering = new HashSet<Light>();
            foreach (LightFlicker flicker in Object.FindObjectsByType<LightFlicker>(FindObjectsSortMode.None))
                if (new SerializedObject(flicker).FindProperty("tubeLight").objectReferenceValue is Light tube) flickering.Add(tube);
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                bool dynamic = flickering.Contains(light) || light.GetComponentInParent<AlarmBeacons>() != null ||
                               light.GetComponentInParent<HalfSeen.Cipher.AlarmFx>() != null;
                light.lightmapBakeType = dynamic ? LightmapBakeType.Realtime : LightmapBakeType.Mixed;
            }
            foreach (MeshRenderer renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!GameObjectUtility.GetStaticEditorFlags(renderer.gameObject).HasFlag(StaticEditorFlags.ContributeGI)) continue;
                Vector3 size = renderer.bounds.size;
                if (Mathf.Max(size.x, size.y, size.z) < SmallObject) renderer.receiveGI = ReceiveGI.LightProbes;
            }

            GameObject old = GameObject.Find("ART_LightProbes");
            if (old != null) Object.DestroyImmediate(old);
            var group = new GameObject("ART_LightProbes").AddComponent<LightProbeGroup>();
            var points = new List<Vector3>();
            (float x0, float x1, float z0, float z1)[] rooms =
            {
                (-3.5f, 3.5f, -3.5f, 3.5f), (-1f, 1f, 4.5f, 11.5f), (-3.5f, 3.5f, 12.5f, 35.5f),
                (-5.5f, 5.5f, 36.5f, 43.5f), (-5.5f, 5.5f, 44.5f, 53.5f), (6.5f, 15.5f, 38.5f, 39.5f), (10.5f, 15.5f, 34.5f, 43.5f),
                (-13.5f, -11.7f, -1.5f, 51.9f), (-10.7f, -6.5f, 50f, 52f), (-15.5f, -9.5f, -7.5f, -2.5f),
            };
            const float step = 2f;
            foreach (var r in rooms)
                for (float x = r.x0; x <= r.x1 + 0.01f; x += Mathf.Max(step, (r.x1 - r.x0) / Mathf.Max(1, Mathf.Round((r.x1 - r.x0) / step))))
                    for (float z = r.z0; z <= r.z1 + 0.01f; z += step)
                        foreach (float y in new[] { 0.4f, 1.7f })
                            points.Add(new Vector3(x, y, z));
            group.probePositions = points.ToArray();
            Debug.Log($"[HALF-SEEN] Light probes: {points.Count}");
        }
    }
}
