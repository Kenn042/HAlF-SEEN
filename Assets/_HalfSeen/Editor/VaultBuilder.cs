using System.Collections.Generic;
using HalfSeen.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HalfSeen.Editor
{
    /// <summary>
    /// Builds the greybox "Vault 01" into the Game scene from primitives.
    /// Route: spawn room > corridor > laser hall > antechamber (code panel, side room with the
    /// Cipher wall) > vault door > vault > return corridor > extraction lift.
    /// Units are metres; +Z points from the spawn towards the vault.
    /// </summary>
    public static class VaultBuilder
    {
        public const string RootName = "Vault01";
        private const string GamePath = "Assets/_HalfSeen/Scenes/Game.unity";
        private const float WallHeight = 3.5f;
        private const float WallThickness = 0.3f;
        private const float Corridor = 2.8f;

        private static Transform root;
        private static Material wallMaterial;

        /// <summary>A gap in one wall: centre along that wall and its width.</summary>
        private struct Gap
        {
            public float Center, Width;
            public Gap(float center, float width) { Center = center; Width = width; }
        }

        [MenuItem("Tools/HALF-SEEN/Build Vault 01", priority = 21)]
        public static void BuildVault()
        {
            if (!System.IO.File.Exists(GamePath))
            {
                NetworkSceneBuilder.CreateNetworkScenes();
                return; // CreateNetworkScenes builds the vault too.
            }
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("HALF-SEEN",
                    "This rebuilds Vault01 in the Game scene. Hand edits inside Vault01 are lost.", "Rebuild", "Cancel"))
                return;

            var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            BuildInto();
            EditorSceneManager.SaveScene(scene);
            VaultPathCheck.Run();
        }

        /// <summary>Replaces the vault in the currently open scene.</summary>
        public static void BuildInto()
        {
            foreach (string old in new[] { RootName, "Floor", "SpawnPoint_1", "SpawnPoint_2", "SpawnPoint_3" })
            {
                GameObject found = GameObject.Find(old);
                if (found != null) Object.DestroyImmediate(found);
            }

            root = new GameObject(RootName).transform;
            wallMaterial = Materials.Get("Wall", new Color(0.55f, 0.56f, 0.58f));
            Material floor = Materials.Get("VaultFloor", new Color(0.78f, 0.78f, 0.76f));

            Box("Floor", new Vector3(0f, -0.25f, 23f), new Vector3(34f, 0.5f, 64f), floor);
            BuildRooms();
            BuildProps();
            BuildMarkers();
            BuildLights();
            BuildLayerTestObjects();
        }

        private static void BuildRooms()
        {
            var none = new Gap[0];
            Gap[] corridorDoor = { new Gap(0f, Corridor) };

            // name, x0, x1, z0, z1, gaps for north, south, east, west (null = no wall on that side).
            Room("SpawnRoom", -4f, 4f, -4f, 4f, corridorDoor, none, none, none);
            Room("Corridor", -1.4f, 1.4f, 4f, 12f, null, null, none, none);
            Room("LaserHall", -4f, 4f, 12f, 36f, null, corridorDoor, none, none);
            Room("Antechamber", -6f, 6f, 36f, 44f, new[] { new Gap(0f, 2.4f) }, corridorDoor,
                new[] { new Gap(39f, 2f) }, none);
            Room("CipherCorridor", 6f, 10f, 38f, 40f, none, none, null, null);
            Room("CipherRoom", 10f, 16f, 34f, 44f, none, none, none, new[] { new Gap(39f, 2f) });
            Room("Vault", -6f, 6f, 44f, 54f, none, null, none, new[] { new Gap(51f, Corridor) });
            Room("ReturnCorridorA", -11.2f, -6f, 49.6f, 52.4f, none, none, null, null);
            Room("ReturnCorridorB", -14f, -11.2f, -2f, 52.4f, none, null, new[] { new Gap(51f, Corridor) }, none);
            Room("LiftRoom", -16f, -9f, -8f, -2f, new[] { new Gap(-12.6f, Corridor) }, none, none, none);
        }

        private static void BuildProps()
        {
            // Blocks the third laser, leaving a gap on the east side of the laser hall.
            Box("LaserPillar", new Vector3(-0.5f, WallHeight * 0.5f, 25.5f), new Vector3(1.2f, WallHeight, 1f), wallMaterial);

            Box("LootPedestalBase", new Vector3(0f, 0.5f, 50f), new Vector3(1.2f, 1f, 1.2f),
                Materials.Get("Pedestal", new Color(0.9f, 0.9f, 0.92f)));

            // The vault door stays hidden until Phase 7 makes it open and close.
            GameObject door = Box("VaultDoor", new Vector3(0f, 1.5f, 44f), new Vector3(2.4f, 3f, 0.2f),
                Materials.Get("VaultDoor", new Color(0.12f, 0.2f, 0.42f)));
            door.SetActive(false);

            GameObject pad = Box("LiftPad", new Vector3(-12.5f, 0.03f, -5f), new Vector3(4f, 0.06f, 4f),
                Materials.Get("LiftPad", new Color(1f, 0.8f, 0.2f), emission: new Color(1f, 0.7f, 0.1f)));
            Object.DestroyImmediate(pad.GetComponent<Collider>());

            GameObject zone = Box("LiftZone", new Vector3(-12.5f, 1.5f, -5f), new Vector3(4f, 3f, 4f), null);
            zone.GetComponent<Collider>().isTrigger = true;
            Object.DestroyImmediate(zone.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(zone.GetComponent<MeshFilter>());
        }

        private static void BuildMarkers()
        {
            for (int i = 1; i <= 3; i++)
                Marker("SpawnPoint_" + i, new Vector3((i - 2) * 2f, 0.05f, -1.5f), 0f);

            // Lasers shoot from the west wall of the laser hall towards +X, at different heights.
            float[] laserZ = { 16.5f, 21f, 25.5f, 30.5f };
            float[] laserY = { 0.4f, 1.3f, 0.9f, 1.7f };
            for (int i = 0; i < laserZ.Length; i++)
                Marker($"LaserSlot_{i + 1:00}", new Vector3(-3.8f, laserY[i], laserZ[i]), 90f);

            Marker("CipherWallSlot", new Vector3(13f, 1.7f, 43.8f), 180f);
            Marker("CodePanelSlot", new Vector3(2.2f, 1.3f, 43.8f), 180f);
            Marker("LootPedestal", new Vector3(0f, 1.05f, 50f), 0f);
        }

        private static void BuildLights()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.9f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            PointLight("VaultLight", new Vector3(0f, 3.2f, 49f), new Color(0.75f, 0.85f, 1f), 14f);
            PointLight("CipherRoomLight", new Vector3(13f, 3.2f, 39f), new Color(0.6f, 0.5f, 1f), 9f);
            PointLight("LiftLight", new Vector3(-12.5f, 3f, -5f), new Color(1f, 0.8f, 0.4f), 8f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.43f, 0.47f);
        }

        /// <summary>
        /// Two cubes on the north wall of the spawn room: red on LaserVisuals (only PRISM sees it),
        /// blue on CipherUV (only CIPHER sees it). Removed once real lasers and codes exist.
        /// </summary>
        private static void BuildLayerTestObjects()
        {
            LayerTestCube("LayerTest_LaserVisuals", -2f, GameLayers.LaserVisuals, new Color(1f, 0.15f, 0.15f));
            LayerTestCube("LayerTest_CipherUV", 2f, GameLayers.CipherUV, new Color(0.2f, 0.45f, 1f));
        }

        private static void LayerTestCube(string name, float x, int layer, Color color)
        {
            GameObject cube = Box(name, new Vector3(x, 1.7f, 3.4f), new Vector3(0.8f, 0.8f, 0.3f),
                Materials.Get(name, color, emission: color));
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(cube, 0);
            cube.layer = layer;
            // A shadow would show the hidden object to every role.
            cube.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Four walls around a rectangle, leaving the given gaps.</summary>
        private static void Room(string name, float x0, float x1, float z0, float z1,
            Gap[] north, Gap[] south, Gap[] east, Gap[] west)
        {
            if (north != null) Wall(name + "_N", x0, x1, z1, true, north);
            if (south != null) Wall(name + "_S", x0, x1, z0, true, south);
            if (east != null) Wall(name + "_E", z0, z1, x1, false, east);
            if (west != null) Wall(name + "_W", z0, z1, x0, false, west);
        }

        /// <summary>A wall from a to b along X (alongX) or Z, standing on the line "at", split around gaps.</summary>
        private static void Wall(string name, float a, float b, float at, bool alongX, Gap[] gaps)
        {
            var cuts = new List<float> { a };
            foreach (Gap gap in gaps)
            {
                cuts.Add(gap.Center - gap.Width * 0.5f);
                cuts.Add(gap.Center + gap.Width * 0.5f);
            }
            cuts.Add(b);

            for (int i = 0; i + 1 < cuts.Count; i += 2)
            {
                if (cuts[i + 1] - cuts[i] <= 0.01f) continue;
                // Outer ends grow by half the thickness so corners close; gap edges stay exact.
                float start = cuts[i] - (i == 0 ? WallThickness * 0.5f : 0f);
                float end = cuts[i + 1] + (i + 2 == cuts.Count ? WallThickness * 0.5f : 0f);
                float length = end - start;
                float mid = (start + end) * 0.5f;
                Vector3 size = alongX
                    ? new Vector3(length, WallHeight, WallThickness)
                    : new Vector3(WallThickness, WallHeight, length);
                Vector3 center = alongX
                    ? new Vector3(mid, WallHeight * 0.5f, at)
                    : new Vector3(at, WallHeight * 0.5f, mid);
                Box($"{name}_{i / 2}", center, size, wallMaterial);
            }
        }

        private static GameObject Box(string name, Vector3 center, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = GameLayers.Environment;
            box.transform.SetParent(root, false);
            box.transform.localPosition = center;
            box.transform.localScale = size;
            if (material != null) box.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.BatchingStatic);
            return box;
        }

        private static void Marker(string name, Vector3 position, float yaw)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(root, false);
            marker.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        private static void PointLight(string name, Vector3 position, Color color, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = 2f;
        }
    }
}
