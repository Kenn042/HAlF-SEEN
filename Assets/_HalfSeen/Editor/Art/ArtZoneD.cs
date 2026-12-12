using HalfSeen.Art;
using HalfSeen.Core;
using UnityEditor;
using UnityEngine;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// D3, Zone D: the underground security corridor (Vault 01 "Corridor" and "LaserHall").
    /// Concrete shell, low ceiling, cable trays, pipes, fluorescent strips (one flickers),
    /// CCTV, doors, an extinguisher cabinet, red emergency lights and grime decals.
    /// Re-runnable: replaces "ART_ZoneD". Greybox colliders are untouched.
    /// </summary>
    public static class ArtZoneD
    {
        public const string RootName = "ART_ZoneD";

        // Inner faces of the greybox walls (walls are 0.3 m thick on x = ±4 and x = ±1.4).
        private const float HallX = 3.85f;
        private const float HallZ0 = 12f;
        private const float HallZ1 = 36f;
        private const float CorridorX = 1.25f;
        private const float CorridorZ0 = 4f;
        private const float HallCeiling = 3.0f;
        private const float CorridorCeiling = 2.8f;
        private const float DoorHalfWidth = 1.4f;

        private static readonly Color CoolLight = new Color(0.78f, 0.9f, 1f);
        private static readonly Color EmergencyRed = new Color(1f, 0.12f, 0.08f);
        private static readonly Color StencilYellow = new Color(0.92f, 0.72f, 0.18f);
        private static readonly Color StencilWhite = new Color(0.85f, 0.86f, 0.86f);

        [MenuItem("Tools/HALF-SEEN/Art/Build Zone D (Corridor)", priority = 70)]
        public static void BuildMenu()
        {
            BuildInto();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            LaserPathValidator.Run();
        }

        public static void BuildInto()
        {
            Transform root = ArtKit.NewRoot(RootName);
            Shell(root);
            FloorMarkings(root);
            CableTrays(root);
            Pipes(root);
            Fixtures(root);
            Details(root);
            Grime(root);
            Debug.Log("[HALF-SEEN] Art Zone D built.");
        }

        // ---------- Shell ----------

        private static void Shell(Transform root)
        {
            Material wall = ArtKit.Mat("ConcreteWall");
            ArtKit.Reskin(root, wall, "LaserHall_", "Corridor_", "LaserPillar", "Antechamber_S");

            ArtKit.Span(root, "Floor_Hall", new Vector3(-HallX, -0.02f, HallZ0), new Vector3(HallX, 0.005f, HallZ1), "ConcreteFloor", GameLayers.Environment);
            ArtKit.Span(root, "Floor_Corridor", new Vector3(-CorridorX, -0.02f, CorridorZ0 - 0.15f), new Vector3(CorridorX, 0.005f, HallZ0), "ConcreteFloor", GameLayers.Environment);

            ArtKit.Span(root, "Ceiling_Hall", new Vector3(-HallX, HallCeiling, HallZ0 - 0.15f), new Vector3(HallX, HallCeiling + 0.2f, HallZ1 + 0.15f), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Ceiling_Corridor", new Vector3(-CorridorX, CorridorCeiling, CorridorZ0 - 0.15f), new Vector3(CorridorX, CorridorCeiling + 0.2f, HallZ0 + 0.15f), "ConcreteWall", GameLayers.Environment);
            // Lintels over the two door openings close the gap up to the wall tops.
            ArtKit.Span(root, "Lintel_South", new Vector3(-DoorHalfWidth, CorridorCeiling, HallZ0 - 0.15f), new Vector3(DoorHalfWidth, 3.5f, HallZ0 + 0.15f), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Lintel_North", new Vector3(-DoorHalfWidth, 2.6f, HallZ1 - 0.15f), new Vector3(DoorHalfWidth, 3.5f, HallZ1 + 0.15f), "ConcreteWall", GameLayers.Environment);

            // Dark skirting along both long walls.
            foreach (float side in new[] { -1f, 1f })
            {
                float face = side * HallX;
                ArtKit.Span(root, "Skirting", new Vector3(Mathf.Min(face, face - side * 0.02f), 0f, HallZ0 + 0.15f),
                    new Vector3(Mathf.Max(face, face - side * 0.02f), 0.14f, HallZ1 - 0.15f), "SteelPainted");
                // A painted band at waist height, like old government concrete.
                ArtKit.Span(root, "WallBand", new Vector3(Mathf.Min(face, face - side * 0.004f), 2.05f, HallZ0 + 0.15f),
                    new Vector3(Mathf.Max(face, face - side * 0.004f), 2.15f, HallZ1 - 0.15f), "PaintYellow");
            }
        }

        private static void FloorMarkings(Transform root)
        {
            foreach (float x in new[] { -3.3f, 3.3f })
                ArtKit.Span(root, "FloorLine", new Vector3(x - 0.05f, 0.005f, HallZ0 + 0.5f), new Vector3(x + 0.05f, 0.009f, HallZ1 - 0.5f), "PaintYellow");
            ArtKit.Span(root, "Hazard_South", new Vector3(-HallX, 0.005f, HallZ0 + 0.15f), new Vector3(HallX, 0.009f, HallZ0 + 0.55f), "HazardStripes");
            ArtKit.Span(root, "Hazard_North", new Vector3(-HallX, 0.005f, HallZ1 - 0.55f), new Vector3(HallX, 0.009f, HallZ1 - 0.15f), "HazardStripes");
            ArtKit.Text(root, "B2", new Vector3(0f, 0.012f, HallZ0 + 3.2f), Quaternion.Euler(90f, 0f, 0f), 22f,
                new Color(0.85f, 0.85f, 0.82f, 0.28f), 3f);
        }

        // ---------- Ceiling services ----------

        private static void CableTrays(Transform root)
        {
            const float trayY = 2.62f, trayWidth = 0.45f;
            float z0 = HallZ0 + 0.2f, z1 = HallZ1 - 0.2f;
            foreach (float side in new[] { -1f, 1f })
            {
                float inner = side * (HallX - 0.08f - trayWidth), outer = side * (HallX - 0.08f);
                float xMin = Mathf.Min(inner, outer), xMax = Mathf.Max(inner, outer);
                ArtKit.Span(root, "Tray", new Vector3(xMin, trayY, z0), new Vector3(xMax, trayY + 0.02f, z1), "SteelPainted");
                ArtKit.Span(root, "TrayLip", new Vector3(xMin, trayY, z0), new Vector3(xMin + 0.02f, trayY + 0.09f, z1), "SteelPainted");
                ArtKit.Span(root, "TrayLip", new Vector3(xMax - 0.02f, trayY, z0), new Vector3(xMax, trayY + 0.09f, z1), "SteelPainted");
                for (float z = z0 + 1f; z < z1; z += 2f)
                {
                    float armMin = side > 0 ? inner : -HallX, armMax = side > 0 ? HallX : inner;
                    ArtKit.Span(root, "TrayArm", new Vector3(armMin, trayY - 0.04f, z - 0.025f), new Vector3(armMax, trayY, z + 0.025f), "SteelPainted");
                    ArtKit.Span(root, "TrayHanger", new Vector3((inner) - 0.012f, trayY, z - 0.012f), new Vector3(inner + 0.012f, HallCeiling, z + 0.012f), "SteelBrushed");
                }
                float[] offsets = { 0.08f, 0.16f, 0.25f, 0.33f };
                float[] radii = { 0.035f, 0.025f, 0.03f, 0.02f };
                for (int i = 0; i < offsets.Length; i++)
                    ArtKit.RunZ(root, "Cable", xMin + offsets[i] + 0.03f, trayY + 0.02f + radii[i], z0, z1, radii[i], "BlackRubber", 8);
            }
        }

        private static void Pipes(Transform root)
        {
            float z0 = HallZ0 - 0.15f, z1 = HallZ1 + 0.15f;
            (float x, float y, float r, string material)[] runs =
            {
                (-1.7f, 2.8f, 0.09f, "SteelBrushed"),
                (-1.35f, 2.84f, 0.055f, "SteelPainted"),
                (2.1f, 2.78f, 0.1f, "PaintRed"),
            };
            foreach (var run in runs)
            {
                ArtKit.RunZ(root, "Pipe", run.x, run.y, z0, z1, run.r, run.material, 16);
                for (float z = z0 + 1.5f; z < z1; z += 3f)
                {
                    ArtKit.Span(root, "PipeClamp", new Vector3(run.x - run.r - 0.01f, run.y - run.r - 0.015f, z - 0.03f),
                        new Vector3(run.x + run.r + 0.01f, run.y - run.r, z + 0.03f), "SteelPainted");
                    ArtKit.Span(root, "PipeHanger", new Vector3(run.x - 0.008f, run.y, z - 0.008f), new Vector3(run.x + 0.008f, HallCeiling, z + 0.008f), "SteelBrushed");
                }
            }
        }

        private enum Tube { Lit, Off, Flicker }

        private static void Fixtures(Transform root)
        {
            (float z, Tube state, bool shadows)[] hall =
            {
                (14f, Tube.Lit, true), (18f, Tube.Lit, false), (22f, Tube.Off, false),
                (26f, Tube.Flicker, false), (30f, Tube.Lit, true), (34f, Tube.Off, false)
            };
            foreach (var f in hall) Fixture(root, f.z, HallCeiling, f.state, f.shadows);
            Fixture(root, 6f, CorridorCeiling, Tube.Lit, false);
            Fixture(root, 10f, CorridorCeiling, Tube.Lit, false);
        }

        private static void Fixture(Transform root, float z, float ceiling, Tube state, bool shadows)
        {
            var fixture = new GameObject($"Fluorescent_{z:F0}").transform;
            fixture.SetParent(root, false);
            ArtKit.Span(fixture, "Housing", new Vector3(-0.11f, ceiling - 0.07f, z - 0.65f), new Vector3(0.11f, ceiling, z + 0.65f), "SteelPainted");
            GameObject tube = ArtKit.Span(fixture, "Tube", new Vector3(-0.045f, ceiling - 0.095f, z - 0.6f), new Vector3(0.045f, ceiling - 0.07f, z + 0.6f),
                state == Tube.Off ? "PlasticLight" : "EmissiveCold");
            if (state == Tube.Off) return;

            Light light = ArtKit.Point(fixture, "Light", new Vector3(0f, ceiling - 0.3f, z), CoolLight, 7.5f, 1.7f, shadows);
            if (state != Tube.Flicker) return;
            var flicker = fixture.gameObject.AddComponent<LightFlicker>();
            NetworkSceneBuilder.Set(flicker, "tubeLight", light);
            NetworkSceneBuilder.Set(flicker, "tube", tube.GetComponent<Renderer>());
        }

        // ---------- Wall details (kept clear of every laser's z band) ----------

        private static void Details(Transform root)
        {
            ArtKit.Text(root, "B2 - SECURE AREA", new Vector3(HallX - 0.01f, 2.45f, 14.2f), Quaternion.Euler(0f, 90f, 0f), 6f, StencilYellow, 4f);
            ArtKit.Text(root, "NO ENTRY WITHOUT CLEARANCE", new Vector3(-HallX + 0.01f, 2.4f, 33.6f), Quaternion.Euler(0f, -90f, 0f), 2.6f, StencilWhite, 4f);
            ArtKit.Text(root, "VAULT  >", new Vector3(-CorridorX + 0.01f, 2.2f, 8f), Quaternion.Euler(0f, -90f, 0f), 4f, StencilYellow, 3f);

            Cctv(root, new Vector3(HallX - 0.05f, 2.72f, HallZ0 + 0.35f), new Vector3(0f, 1f, 24f));
            Cctv(root, new Vector3(-HallX + 0.05f, 2.72f, HallZ1 - 0.35f), new Vector3(0f, 1f, 24f));
            Cctv(root, new Vector3(CorridorX - 0.05f, 2.5f, CorridorZ0 + 0.3f), new Vector3(0f, 1f, 11f));

            Door(root, new Vector3(HallX, 0f, 18.75f), -1f, "B2-07");
            Door(root, new Vector3(-HallX, 0f, 28f), 1f, "MAINT.");
            ExtinguisherCabinet(root, new Vector3(-HallX, 0f, 33.6f));

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 lamp = new Vector3(side * (HallX - 0.06f), 2.5f, HallZ1 - 1.2f);
                ArtKit.Span(root, "EmergencyLampBase", lamp - new Vector3(0.06f, 0.08f, 0.1f), lamp + new Vector3(0.06f, 0.08f, 0.1f), "SteelPainted");
                ArtKit.Span(root, "EmergencyLamp", lamp - new Vector3(0.07f, 0.05f, 0.07f) + Vector3.down * 0.1f, lamp + new Vector3(0.07f, 0.05f, 0.07f) + Vector3.down * 0.1f, "EmissiveRed");
                ArtKit.Point(root, "EmergencyLight", lamp + new Vector3(-side * 0.4f, -0.3f, 0f), EmergencyRed, 4.5f, 0.9f);
            }
        }

        private static void Cctv(Transform root, Vector3 mount, Vector3 target)
        {
            var cctv = new GameObject("CCTV").transform;
            cctv.SetParent(root, false);
            cctv.position = mount;
            Vector3 flat = target - mount;
            flat.y = 0f;
            cctv.rotation = Quaternion.LookRotation(flat.normalized);
            Transform head = new GameObject("Head").transform;
            head.SetParent(cctv, false);
            head.localPosition = new Vector3(0f, -0.08f, 0.18f);
            head.rotation = Quaternion.LookRotation((target - head.position).normalized);

            Place(cctv, "Arm", ArtMeshBuilder.Box(new Vector3(0.04f, 0.04f, 0.22f), 1f), "SteelPainted", new Vector3(0f, 0f, 0.09f));
            Place(head, "Body", ArtMeshBuilder.Box(new Vector3(0.12f, 0.11f, 0.3f), 1f), "PlasticLight", Vector3.zero);
            Place(head, "Hood", ArtMeshBuilder.Box(new Vector3(0.15f, 0.015f, 0.34f), 1f), "PlasticLight", new Vector3(0f, 0.065f, 0.02f));
            Place(head, "Lens", ArtMeshBuilder.Cylinder(0.035f, 0.04f, 14, 1f), "BlackRubber", new Vector3(0f, 0f, 0.16f), Quaternion.Euler(90f, 0f, 0f));
            Place(head, "Led", ArtMeshBuilder.Box(new Vector3(0.012f, 0.012f, 0.012f), 1f), "EmissiveRed", new Vector3(0.04f, 0.03f, 0.152f));
        }

        private static void Door(Transform root, Vector3 wallPoint, float inward, string label)
        {
            var door = new GameObject("Door_" + label).transform;
            door.SetParent(root, false);
            door.position = wallPoint;
            door.rotation = Quaternion.LookRotation(new Vector3(inward, 0f, 0f));
            // Local +Z points into the hall; the panel sits on the wall face.
            Place(door, "Frame_L", ArtMeshBuilder.Box(new Vector3(0.08f, 2.2f, 0.07f), 1f), "SteelBrushed", new Vector3(-0.56f, 1.1f, 0.035f));
            Place(door, "Frame_R", ArtMeshBuilder.Box(new Vector3(0.08f, 2.2f, 0.07f), 1f), "SteelBrushed", new Vector3(0.56f, 1.1f, 0.035f));
            Place(door, "Frame_T", ArtMeshBuilder.Box(new Vector3(1.2f, 0.08f, 0.07f), 1f), "SteelBrushed", new Vector3(0f, 2.16f, 0.035f));
            Place(door, "Panel", ArtMeshBuilder.Box(new Vector3(1.04f, 2.12f, 0.04f), 1f), "SteelPainted", new Vector3(0f, 1.06f, 0.02f));
            Place(door, "PushBar", ArtMeshBuilder.Box(new Vector3(0.7f, 0.05f, 0.05f), 1f), "SteelBrushed", new Vector3(0.05f, 1.0f, 0.07f));
            Place(door, "Sign", ArtMeshBuilder.Box(new Vector3(0.34f, 0.12f, 0.01f), 1f), "PaintWhite", new Vector3(0f, 1.75f, 0.045f));
            ArtKit.Text(door, label, door.TransformPoint(new Vector3(0f, 1.75f, 0.051f)),
                door.rotation * Quaternion.Euler(0f, 180f, 0f), 1.1f, new Color(0.1f, 0.1f, 0.1f), 0.34f);
        }

        private static void ExtinguisherCabinet(Transform root, Vector3 wallPoint)
        {
            var cabinet = new GameObject("ExtinguisherCabinet").transform;
            cabinet.SetParent(root, false);
            cabinet.position = wallPoint;
            cabinet.rotation = Quaternion.LookRotation(Vector3.right);
            Place(cabinet, "Box", ArtMeshBuilder.Box(new Vector3(0.5f, 0.8f, 0.16f), 1f), "PaintRed", new Vector3(0f, 1.3f, 0.08f));
            Place(cabinet, "Window", ArtMeshBuilder.Box(new Vector3(0.36f, 0.5f, 0.01f), 1f), "Glass", new Vector3(0f, 1.35f, 0.165f));
            Place(cabinet, "Extinguisher", ArtMeshBuilder.Cylinder(0.075f, 0.45f, 14, 1f), "PaintRed", new Vector3(0f, 1.3f, 0.09f));
            // Placed in world space at creation: a TMP RectTransform moved afterwards under a rotated parent
            // came back at the origin after the scene was saved and reopened.
            ArtKit.Text(cabinet, "FIRE", cabinet.TransformPoint(new Vector3(0f, 1.62f, 0.165f)),
                cabinet.rotation * Quaternion.Euler(0f, 180f, 0f), 1.6f, Color.white, 0.5f);
        }

        private static void Grime(Transform root)
        {
            (float x, float z, float w, float l, float yaw)[] floor =
            {
                (-1.2f, 13.6f, 2.4f, 1.8f, 20f), (1.6f, 17.8f, 1.6f, 2.6f, -35f), (-2.4f, 20.5f, 1.4f, 1.4f, 70f),
                (0.4f, 23.5f, 3f, 2f, 10f), (2.5f, 27.6f, 1.8f, 1.5f, 50f), (-0.8f, 31.2f, 2.6f, 2.2f, -15f),
                (1.2f, 34.6f, 2f, 1.2f, 80f), (0f, 7.5f, 1.8f, 3f, 0f)
            };
            foreach (var g in floor)
                ArtKit.Decal(root, "Grime", new Vector3(g.x, 0.3f, g.z), ArtKit.FacingDown * Quaternion.Euler(0f, 0f, g.yaw),
                    new Vector2(g.w, g.l), 0.6f, 0.85f);
            // Damp streaks at the foot of the walls.
            foreach (float z in new[] { 15f, 26.8f, 32f })
            {
                ArtKit.Decal(root, "WallGrime", new Vector3(HallX - 0.2f, 0.6f, z), Quaternion.LookRotation(Vector3.right),
                    new Vector2(1.6f, 1.2f), 0.5f, 0.7f);
                ArtKit.Decal(root, "WallGrime", new Vector3(-HallX + 0.2f, 0.6f, z + 1.1f), Quaternion.LookRotation(Vector3.left),
                    new Vector2(1.4f, 1.1f), 0.5f, 0.7f);
            }
        }

        private static GameObject Place(Transform parent, string name, Mesh mesh, string material, Vector3 localPosition,
            Quaternion? localRotation = null)
        {
            GameObject go = ArtMeshBuilder.Place(parent, name, mesh, ArtKit.Mat(material), Vector3.zero, Quaternion.identity, 0);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            return go;
        }
    }
}
