using System.Collections.Generic;
using HalfSeen.Core;
using UnityEditor;
using UnityEngine;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// D5, Zone A: the bank hall where everyone spawns. Marble floor with a dark border and medallion,
    /// plaster walls raised to 6 m with a dark wood wainscot, four fluted corner columns, a coffered
    /// ceiling, a teller counter with glass partitions, queue stanchions, a bench, a wall clock, the
    /// "VALEMONT RESERVE BANK" sign with a V monogram and an arched way to the vault corridor.
    /// Spawn points (x -2..2, z -1.5) and the corridor opening (x +-1.4) stay clear.
    /// Re-runnable: replaces "ART_ZoneA".
    /// </summary>
    public static class ArtZoneA
    {
        public const string RootName = "ART_ZoneA";

        private const float Half = 4f;          // room is -4..4 on X and Z (wall centre lines)
        private const float Inner = 3.85f;      // inner wall faces
        private const float Outer = 4.15f;
        private const float GreyTop = 3.5f;     // greybox wall height
        private const float Ceiling = 6f;
        private const float DoorHalf = 1.4f;
        private const float DoorTop = 2.8f;     // corridor ceiling
        private const float WainscotTop = 1.1f;

        private static readonly Color Warm = new Color(1f, 0.8f, 0.58f);
        private static readonly Color BrassText = new Color(0.86f, 0.7f, 0.4f);

        [MenuItem("Tools/HALF-SEEN/Art/Build Zone A (Bank Hall)", priority = 72)]
        public static void BuildMenu()
        {
            BuildInto();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            LaserPathValidator.Run();
        }

        public static void BuildInto() => Build(false);

        /// <summary>
        /// The same hall for the Title scene, which has no greybox: it builds its own lower walls and a
        /// short corridor stub behind the arch.
        /// </summary>
        public static void BuildStandalone() => Build(true);

        private static void Build(bool standalone)
        {
            Transform root = ArtKit.NewRoot(RootName);
            if (standalone) StandaloneShell(root);
            Shell(root, standalone);
            Floor(root);
            Columns(root);
            Ceilings(root);
            Doorway(root);
            Counter(root);
            Furniture(root);
            Sign(root);
            Lights(root);
            Debug.Log("[HALF-SEEN] Art Zone A built.");
        }

        // ---------- Walls ----------

        private static void StandaloneShell(Transform root)
        {
            int env = GameLayers.Environment;
            ArtKit.Span(root, "LowerWall_N0", new Vector3(-Outer, 0f, Inner), new Vector3(-DoorHalf, GreyTop, Outer), "Plaster", env);
            ArtKit.Span(root, "LowerWall_N1", new Vector3(DoorHalf, 0f, Inner), new Vector3(Outer, GreyTop, Outer), "Plaster", env);
            ArtKit.Span(root, "LowerWall_S", new Vector3(-Outer, 0f, -Outer), new Vector3(Outer, GreyTop, -Inner), "Plaster", env);
            ArtKit.Span(root, "LowerWall_E", new Vector3(Inner, 0f, -Outer), new Vector3(Outer, GreyTop, Outer), "Plaster", env);
            ArtKit.Span(root, "LowerWall_W", new Vector3(-Outer, 0f, -Outer), new Vector3(-Inner, GreyTop, Outer), "Plaster", env);
            // Corridor stub seen through the arch: concrete, a lit strip and a dark end wall.
            const float stubEnd = 9f, corridorCeiling = DoorTop;
            ArtKit.Span(root, "Stub_Floor", new Vector3(-DoorHalf, -0.02f, Inner), new Vector3(DoorHalf, 0.005f, stubEnd), "ConcreteFloor", env);
            ArtKit.Span(root, "Stub_Ceiling", new Vector3(-DoorHalf - 0.15f, corridorCeiling, Inner), new Vector3(DoorHalf + 0.15f, corridorCeiling + 0.2f, stubEnd), "ConcreteWall", env);
            ArtKit.Span(root, "Stub_WallE", new Vector3(DoorHalf, 0f, Inner), new Vector3(DoorHalf + 0.15f, corridorCeiling, stubEnd), "ConcreteWall", env);
            ArtKit.Span(root, "Stub_WallW", new Vector3(-DoorHalf - 0.15f, 0f, Inner), new Vector3(-DoorHalf, corridorCeiling, stubEnd), "ConcreteWall", env);
            ArtKit.Span(root, "Stub_End", new Vector3(-DoorHalf, 0f, stubEnd), new Vector3(DoorHalf, corridorCeiling, stubEnd + 0.15f), "SteelPainted", env);
            ArtKit.Span(root, "Stub_Light", new Vector3(-0.08f, corridorCeiling - 0.03f, 5f), new Vector3(0.08f, corridorCeiling, 7.5f), "EmissiveCold");
            ArtKit.Point(root, "Stub_LightSource", new Vector3(0f, corridorCeiling - 0.4f, 6.2f), new Color(0.78f, 0.9f, 1f), 5f, 1.2f);
        }

        private static void Shell(Transform root, bool standalone)
        {
            if (!standalone) ArtKit.Reskin(root, ArtKit.Mat("Plaster"), "SpawnRoom_");
            int env = GameLayers.Environment;
            // Upper walls from the greybox top to the high ceiling.
            ArtKit.Span(root, "UpperWall_N", new Vector3(-Outer, GreyTop, Inner), new Vector3(Outer, Ceiling, Outer), "Plaster", env);
            ArtKit.Span(root, "UpperWall_S", new Vector3(-Outer, GreyTop, -Outer), new Vector3(Outer, Ceiling, -Inner), "Plaster", env);
            ArtKit.Span(root, "UpperWall_E", new Vector3(Inner, GreyTop, -Outer), new Vector3(Outer, Ceiling, Outer), "Plaster", env);
            ArtKit.Span(root, "UpperWall_W", new Vector3(-Outer, GreyTop, -Outer), new Vector3(-Inner, Ceiling, Outer), "Plaster", env);
            // Closes the slot between the corridor ceiling slab (2.8-3.0) and the greybox top.
            ArtKit.Span(root, "DoorLintel", new Vector3(-DoorHalf, 3f, Inner), new Vector3(DoorHalf, GreyTop, Outer), "Plaster", env);

            // Wainscot: dark wood panels with a cap rail and a marble skirting, on every wall except the doorway.
            foreach (var (from, to, wall) in WallRuns())
            {
                WallStrip(root, "Wainscot", from, to, wall, 0f, WainscotTop, 0.03f, "WoodDark");
                WallStrip(root, "WainscotRail", from, to, wall, WainscotTop, WainscotTop + 0.06f, 0.055f, "WoodDark");
                WallStrip(root, "Skirting", from, to, wall, 0f, 0.14f, 0.045f, "MarbleDark");
                WallStrip(root, "PictureRail", from, to, wall, 3.2f, 3.26f, 0.03f, "Brass");
                WallStrip(root, "Cornice", from, to, wall, Ceiling - 0.3f, Ceiling, 0.12f, "Plaster");
                WallStrip(root, "CorniceLip", from, to, wall, Ceiling - 0.36f, Ceiling - 0.3f, 0.16f, "WoodDark");
            }
            // Panel mouldings on the wainscot.
            foreach (var (from, to, wall) in WallRuns())
            {
                float length = to - from;
                int panels = Mathf.Max(1, Mathf.RoundToInt(length / 0.9f));
                float step = length / panels;
                for (int i = 0; i < panels; i++)
                {
                    float a = from + i * step + 0.1f, b = from + (i + 1) * step - 0.1f;
                    WallStrip(root, "WainscotPanel", a, b, wall, 0.25f, 0.95f, 0.045f, "WoodDark");
                }
            }
        }

        private enum Side { North, South, East, West }

        /// <summary>Wall runs (start, end along the wall, which wall), skipping the doorway on the north wall.</summary>
        private static IEnumerable<(float, float, Side)> WallRuns()
        {
            yield return (-Inner, -DoorHalf - 0.3f, Side.North);
            yield return (DoorHalf + 0.3f, Inner, Side.North);
            yield return (-Inner, Inner, Side.South);
            yield return (-Inner, Inner, Side.East);
            yield return (-Inner, Inner, Side.West);
        }

        /// <summary>A strip on a wall's inner face: from..to along the wall, y0..y1, standing out by depth.</summary>
        private static void WallStrip(Transform root, string name, float from, float to, Side wall, float y0, float y1,
            float depth, string material)
        {
            switch (wall)
            {
                case Side.North: ArtKit.Span(root, name, new Vector3(from, y0, Inner - depth), new Vector3(to, y1, Inner), material); break;
                case Side.South: ArtKit.Span(root, name, new Vector3(from, y0, -Inner), new Vector3(to, y1, -Inner + depth), material); break;
                case Side.East: ArtKit.Span(root, name, new Vector3(Inner - depth, y0, from), new Vector3(Inner, y1, to), material); break;
                case Side.West: ArtKit.Span(root, name, new Vector3(-Inner, y0, from), new Vector3(-Inner + depth, y1, to), material); break;
            }
        }

        // ---------- Floor ----------

        private static void Floor(Transform root)
        {
            ArtKit.Span(root, "Floor_Hall", new Vector3(-Inner, -0.02f, -Inner), new Vector3(Inner, 0.005f, Inner), "MarbleFloor", GameLayers.Environment);
            // Dark border band and an inner pinstripe.
            BorderFrame(root, "FloorBorder", 3.45f, 0.35f, 0.008f, "MarbleDark");
            BorderFrame(root, "FloorPinstripe", 2.9f, 0.05f, 0.008f, "Brass");
            // Central medallion: a dark diamond inside a brass ring, in front of the spawn line.
            Material dark = ArtKit.Mat("MarbleDark");
            Material brass = ArtKit.Mat("Brass");
            ArtMeshBuilder.Place(root, "Medallion", ArtMeshBuilder.Cylinder(1.05f, 0.006f, 48, 1.5f), dark,
                new Vector3(0f, 0.008f, 1.2f), Quaternion.identity, 0);
            ArtMeshBuilder.Place(root, "MedallionRing", ArtMeshBuilder.Ring(1.05f, 1.12f, 0.006f, 0f, 360f, 64, 1f), brass,
                new Vector3(0f, 0.008f, 1.2f), Quaternion.Euler(90f, 0f, 0f), 0);
            ArtKit.Box(root, "MedallionDiamond", new Vector3(0f, 0.0125f, 1.2f), new Vector3(0.9f, 0.003f, 0.9f), "MarbleFloor")
                .transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            ArtKit.Box(root, "MedallionCore", new Vector3(0f, 0.0155f, 1.2f), new Vector3(0.36f, 0.003f, 0.36f), "Brass")
                .transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        }

        /// <summary>A square frame of strips on the floor, outer half-size "half", strip width "width".</summary>
        private static void BorderFrame(Transform root, string name, float half, float width, float top, string material)
        {
            float bottom = top - 0.003f;
            ArtKit.Span(root, name, new Vector3(-half, bottom, half - width), new Vector3(half, top, half), material);
            ArtKit.Span(root, name, new Vector3(-half, bottom, -half), new Vector3(half, top, -half + width), material);
            ArtKit.Span(root, name, new Vector3(-half, bottom, -half + width), new Vector3(-half + width, top, half - width), material);
            ArtKit.Span(root, name, new Vector3(half - width, bottom, -half + width), new Vector3(half, top, half - width), material);
        }

        // ---------- Columns ----------

        private const float ColumnInset = 3.25f;

        private static void Columns(Transform root)
        {
            foreach (float x in new[] { -ColumnInset, ColumnInset })
                foreach (float z in new[] { -ColumnInset, ColumnInset })
                    Column(root, new Vector3(x, 0f, z));
        }

        private static void Column(Transform root, Vector3 at)
        {
            const float shaftRadius = 0.27f, baseHeight = 0.32f, capHeight = 0.34f;
            float shaftHeight = Ceiling - 0.36f - baseHeight - capHeight;
            var light = new List<(Mesh, Matrix4x4)>();
            var dark = new List<(Mesh, Matrix4x4)>();
            var brass = new List<(Mesh, Matrix4x4)>();
            dark.Add((ArtMeshBuilder.Box(new Vector3(0.78f, 0.12f, 0.78f), 1f), Matrix4x4.Translate(new Vector3(0f, 0.06f, 0f))));
            light.Add((ArtMeshBuilder.Box(new Vector3(0.7f, baseHeight - 0.12f, 0.7f), 2f), Matrix4x4.Translate(new Vector3(0f, 0.12f + (baseHeight - 0.12f) * 0.5f, 0f))));
            brass.Add((ArtMeshBuilder.Cylinder(shaftRadius + 0.05f, 0.05f, 24, 1f), Matrix4x4.Translate(new Vector3(0f, baseHeight + 0.025f, 0f))));
            // A faceted 20-sided shaft reads as fluting under raking light.
            light.Add((ArtMeshBuilder.Cylinder(shaftRadius, shaftHeight, 20, 2f, false, true), Matrix4x4.Translate(new Vector3(0f, baseHeight + shaftHeight * 0.5f, 0f))));
            float capY = baseHeight + shaftHeight;
            brass.Add((ArtMeshBuilder.Cylinder(shaftRadius + 0.04f, 0.05f, 24, 1f), Matrix4x4.Translate(new Vector3(0f, capY + 0.025f, 0f))));
            light.Add((ArtMeshBuilder.Cone(0.42f, shaftRadius + 0.03f, capHeight - 0.1f, 24), Matrix4x4.Translate(new Vector3(0f, capY + 0.05f + (capHeight - 0.1f) * 0.5f, 0f))));
            dark.Add((ArtMeshBuilder.Box(new Vector3(0.9f, 0.1f, 0.9f), 1f), Matrix4x4.Translate(new Vector3(0f, capY + capHeight - 0.05f, 0f))));
            dark.Add((ArtMeshBuilder.Box(new Vector3(0.6f, 0.36f, 0.6f), 1f), Matrix4x4.Translate(new Vector3(0f, Ceiling - 0.18f, 0f))));

            GameObject column = Merge(root, "Column", light, "MarbleFloor", at);
            var collider = column.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1.5f, 0f);
            collider.radius = 0.38f;
            collider.height = 3f;
            Merge(root, "ColumnDark", dark, "MarbleDark", at);
            Merge(root, "ColumnBrass", brass, "Brass", at);
        }

        private static GameObject Merge(Transform parent, string name, List<(Mesh, Matrix4x4)> parts, string material, Vector3 at)
        {
            Mesh mesh = ArtMeshBuilder.Combine(name, parts.ToArray());
            foreach (var part in parts) Object.DestroyImmediate(part.Item1);
            return ArtMeshBuilder.Place(parent, name, mesh, ArtKit.Mat(material), at, Quaternion.identity, 0);
        }

        // ---------- Ceiling ----------

        private static void Ceilings(Transform root)
        {
            ArtKit.Span(root, "Ceiling_Hall", new Vector3(-Outer, Ceiling, -Outer), new Vector3(Outer, Ceiling + 0.2f, Outer), "Plaster", GameLayers.Environment);
            // Coffers: a 3 x 3 grid of deep beams with a wood edge and a recessed panel.
            const float beamDepth = 0.34f, beamWidth = 0.22f;
            float y0 = Ceiling - beamDepth;
            foreach (float c in new[] { -1.3f, 1.3f })
            {
                ArtKit.Span(root, "CofferBeamX", new Vector3(-Inner, y0, c - beamWidth * 0.5f), new Vector3(Inner, Ceiling, c + beamWidth * 0.5f), "Plaster");
                ArtKit.Span(root, "CofferBeamZ", new Vector3(c - beamWidth * 0.5f, y0, -Inner), new Vector3(c + beamWidth * 0.5f, Ceiling, Inner), "Plaster");
                ArtKit.Span(root, "CofferEdgeX", new Vector3(-Inner, y0 - 0.03f, c - beamWidth * 0.5f - 0.02f), new Vector3(Inner, y0, c + beamWidth * 0.5f + 0.02f), "WoodDark");
                ArtKit.Span(root, "CofferEdgeZ", new Vector3(c - beamWidth * 0.5f - 0.02f, y0 - 0.03f, -Inner), new Vector3(c + beamWidth * 0.5f + 0.02f, y0, Inner), "WoodDark");
            }
            // Gilded rosette in the centre coffer, where the chandelier hangs.
            Material brass = ArtKit.Mat("Brass");
            ArtMeshBuilder.Place(root, "Rosette", ArtMeshBuilder.Cylinder(0.34f, 0.05f, 32, 1f), brass,
                new Vector3(0f, Ceiling - 0.025f, 0f), Quaternion.identity, 0);
        }

        // ---------- Doorway ----------

        private static void Doorway(Transform root)
        {
            const float frame = 0.26f, depth = 0.14f;
            Material wood = ArtKit.Mat("WoodDark");
            Mesh arch = ArtMeshBuilder.Arch(DoorHalf * 2f, DoorTop, frame, depth, 32, ArtMaterials.TileMeters(wood), "DoorArch");
            ArtMeshBuilder.Place(root, "DoorArch", arch, wood, new Vector3(0f, 0f, Inner - depth * 0.5f), Quaternion.identity, 0);
            // Dark marble tympanum fills the arch above the corridor ceiling.
            Material dark = ArtKit.Mat("MarbleDark");
            ArtMeshBuilder.Place(root, "Tympanum", ArtMeshBuilder.Ring(0.001f, DoorHalf, 0.04f, 0f, 180f, 32, 1.5f), dark,
                new Vector3(0f, DoorTop, Inner - 0.02f), Quaternion.identity, 0);
            ArtKit.Span(root, "DoorHeader", new Vector3(-DoorHalf, DoorTop - 0.02f, Inner - 0.05f), new Vector3(DoorHalf, DoorTop + 0.06f, Inner), "Brass");
            Sign(root, "VAULT", new Vector3(0f, DoorTop + 0.62f, Inner - 0.05f), Quaternion.identity, 4.2f, BrassText, 2f);
            Sign(root, "AUTHORISED PERSONNEL ONLY", new Vector3(0f, DoorTop + 0.3f, Inner - 0.05f), Quaternion.identity, 1.5f, BrassText, 2.4f);
        }

        // ---------- Teller counter ----------

        private const float CounterZ0 = -3.2f, CounterZ1 = -2.6f, CounterX = 2.5f, CounterTop = 1.05f;

        private static void Counter(Transform root)
        {
            GameObject body = ArtKit.Span(root, "CounterBody", new Vector3(-CounterX, 0f, CounterZ0), new Vector3(CounterX, CounterTop, CounterZ1), "WoodDark");
            var collider = body.AddComponent<BoxCollider>();
            collider.center = body.GetComponent<MeshFilter>().sharedMesh.bounds.center;
            collider.size = new Vector3(CounterX * 2f, 1.9f, CounterZ1 - CounterZ0);
            ArtKit.Span(root, "CounterPlinth", new Vector3(-CounterX - 0.03f, 0f, CounterZ0), new Vector3(CounterX + 0.03f, 0.12f, CounterZ1 + 0.04f), "MarbleDark");
            ArtKit.Span(root, "CounterTop", new Vector3(-CounterX - 0.06f, CounterTop, CounterZ0 - 0.02f), new Vector3(CounterX + 0.06f, CounterTop + 0.06f, CounterZ1 + 0.1f), "MarbleFloor");
            // Front panels with brass trim.
            for (int i = 0; i < 5; i++)
            {
                float x = -CounterX + 0.5f + i * 1f;
                ArtKit.Span(root, "CounterPanel", new Vector3(x - 0.4f, 0.22f, CounterZ1), new Vector3(x + 0.4f, 0.92f, CounterZ1 + 0.025f), "WoodDark");
                ArtKit.Span(root, "CounterPanelTrim", new Vector3(x - 0.42f, 0.2f, CounterZ1 + 0.02f), new Vector3(x + 0.42f, 0.22f, CounterZ1 + 0.03f), "Brass");
            }

            // Glass partitions with brass frames and three teller windows.
            const float glassY0 = CounterTop + 0.06f, glassY1 = 1.95f, glassZ = -2.95f;
            Material glass = ArtKit.Mat("Glass");
            for (int w = 0; w < 3; w++)
            {
                float cx = -1.66f + w * 1.66f;
                ArtMeshBuilder.PlaceBox(root, "Glass", new Vector3(cx, (glassY0 + 0.35f + glassY1) * 0.5f, glassZ),
                    new Vector3(1.5f, glassY1 - glassY0 - 0.35f, 0.012f), glass, 0);
                ArtKit.Span(root, "WindowSill", new Vector3(cx - 0.35f, glassY0, glassZ - 0.02f), new Vector3(cx + 0.35f, glassY0 + 0.02f, glassZ + 0.12f), "Brass");
                ArtKit.Span(root, "GlassLowerL", new Vector3(cx - 0.75f, glassY0, glassZ - 0.006f), new Vector3(cx - 0.35f, glassY0 + 0.35f, glassZ + 0.006f), "WoodDark");
                ArtKit.Span(root, "GlassLowerR", new Vector3(cx + 0.35f, glassY0, glassZ - 0.006f), new Vector3(cx + 0.75f, glassY0 + 0.35f, glassZ + 0.006f), "WoodDark");
                ArtKit.Span(root, "NumberPlate", new Vector3(cx - 0.14f, glassY1 + 0.05f, glassZ - 0.01f), new Vector3(cx + 0.14f, glassY1 + 0.25f, glassZ + 0.01f), "MarbleDark");
                Sign(root, (w + 1).ToString(), new Vector3(cx, glassY1 + 0.15f, glassZ + 0.012f), Quaternion.Euler(0f, 180f, 0f), 2.6f, BrassText, 0.3f);
                DeskLamp(root, new Vector3(cx + 0.5f, CounterTop + 0.06f, CounterZ1 - 0.05f));
            }
            foreach (float x in new[] { -2.5f, -0.83f, 0.83f, 2.5f })
                ArtKit.Span(root, "GlassPost", new Vector3(x - 0.025f, glassY0, glassZ - 0.025f), new Vector3(x + 0.025f, glassY1 + 0.04f, glassZ + 0.025f), "Brass");
            ArtKit.Span(root, "GlassHeader", new Vector3(-CounterX - 0.03f, glassY1, glassZ - 0.03f), new Vector3(CounterX + 0.03f, glassY1 + 0.05f, glassZ + 0.03f), "Brass");
        }

        /// <summary>A banker's lamp: brass stand and a green-shaded glowing top.</summary>
        private static void DeskLamp(Transform root, Vector3 at)
        {
            Material brass = ArtKit.Mat("Brass");
            ArtMeshBuilder.Place(root, "LampBase", ArtMeshBuilder.Cylinder(0.07f, 0.02f, 16, 1f), brass, at + new Vector3(0f, 0.01f, 0f), Quaternion.identity, 0);
            ArtMeshBuilder.Place(root, "LampStem", ArtMeshBuilder.Cylinder(0.012f, 0.26f, 8, 1f), brass, at + new Vector3(0f, 0.15f, 0f), Quaternion.identity, 0);
            ArtMeshBuilder.Place(root, "LampShade", ArtMeshBuilder.Cylinder(0.07f, 0.2f, 16, 1f), ArtKit.Mat("EmissiveWarm"),
                at + new Vector3(0f, 0.3f, 0.05f), Quaternion.Euler(0f, 0f, 90f), 0);
        }

        // ---------- Furniture ----------

        private static void Furniture(Transform root)
        {
            // Queue stanchions along the west side, guiding to window 1.
            Material brass = ArtKit.Mat("Brass");
            const float lineX = -2.95f;
            float[] posts = { -2.3f, -1.2f, -0.1f, 1.0f };
            foreach (float z in posts)
            {
                ArtMeshBuilder.Place(root, "StanchionBase", ArtMeshBuilder.Cylinder(0.14f, 0.03f, 20, 1f), brass, new Vector3(lineX, 0.015f, z), Quaternion.identity, 0);
                ArtMeshBuilder.Place(root, "StanchionPost", ArtMeshBuilder.Cylinder(0.025f, 0.9f, 12, 1f), brass, new Vector3(lineX, 0.45f, z), Quaternion.identity, 0);
                ArtMeshBuilder.Place(root, "StanchionTop", ArtMeshBuilder.Cylinder(0.04f, 0.05f, 12, 1f), brass, new Vector3(lineX, 0.92f, z), Quaternion.identity, 0);
            }
            Material rope = ArtKit.Mat("PaintRed");
            for (int i = 0; i + 1 < posts.Length; i++)
            {
                float z0 = posts[i] + 0.05f, z1 = posts[i + 1] - 0.05f;
                for (int s = 0; s < 6; s++)
                {
                    // A sagging rope from short straight pieces.
                    float t0 = s / 6f, t1 = (s + 1) / 6f;
                    float y0 = 0.86f - Mathf.Sin(t0 * Mathf.PI) * 0.12f, y1 = 0.86f - Mathf.Sin(t1 * Mathf.PI) * 0.12f;
                    Vector3 a = new Vector3(lineX, y0, Mathf.Lerp(z0, z1, t0)), b = new Vector3(lineX, y1, Mathf.Lerp(z0, z1, t1));
                    Mesh piece = ArtMeshBuilder.Cylinder(0.014f, Vector3.Distance(a, b) + 0.01f, 8, 1f, false);
                    ArtMeshBuilder.Place(root, "Rope", piece, rope, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a), 0);
                }
            }
            var line = new GameObject("StanchionBlocker");
            line.transform.SetParent(root, false);
            var blocker = line.AddComponent<BoxCollider>();
            blocker.center = new Vector3(lineX, 0.5f, (posts[0] + posts[posts.Length - 1]) * 0.5f);
            blocker.size = new Vector3(0.12f, 1f, posts[posts.Length - 1] - posts[0] + 0.2f);

            // Waiting bench on the east wall between the columns.
            const float benchX = Inner - 0.32f;
            GameObject seat = ArtKit.Span(root, "BenchSeat", new Vector3(benchX - 0.24f, 0.42f, -1.6f), new Vector3(benchX + 0.24f, 0.48f, 1.6f), "WoodDark");
            ArtKit.Span(root, "BenchBack", new Vector3(benchX + 0.2f, 0.48f, -1.6f), new Vector3(benchX + 0.26f, 0.95f, 1.6f), "WoodDark");
            foreach (float z in new[] { -1.45f, 0f, 1.45f })
                ArtKit.Span(root, "BenchLeg", new Vector3(benchX - 0.2f, 0f, z - 0.04f), new Vector3(benchX + 0.2f, 0.42f, z + 0.04f), "Brass");
            var seatCollider = seat.AddComponent<BoxCollider>();
            seatCollider.center = new Vector3(benchX, 0.48f, 0f) - seat.transform.position;
            seatCollider.size = new Vector3(0.55f, 0.96f, 3.2f);

            Clock(root, new Vector3(Inner - 0.02f, 4.2f, 0f));
        }

        /// <summary>Wall clock on the east wall, facing -X, showing ten to two.</summary>
        private static void Clock(Transform root, Vector3 at)
        {
            Quaternion faceWest = Quaternion.Euler(0f, 0f, 90f); // cylinder axis Y -> -X
            ArtMeshBuilder.Place(root, "ClockBody", ArtMeshBuilder.Cylinder(0.5f, 0.08f, 40, 1f), ArtKit.Mat("WoodDark"), at + new Vector3(-0.04f, 0f, 0f), faceWest, 0);
            ArtMeshBuilder.Place(root, "ClockFace", ArtMeshBuilder.Cylinder(0.42f, 0.01f, 40, 1f), ArtKit.Mat("PaintWhite"), at + new Vector3(-0.085f, 0f, 0f), faceWest, 0);
            Material brass = ArtKit.Mat("Brass");
            ArtMeshBuilder.Place(root, "ClockRim", ArtMeshBuilder.Ring(0.42f, 0.5f, 0.03f, 0f, 360f, 40, 1f), brass, at + new Vector3(-0.09f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 0);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Vector3 p = at + new Vector3(-0.093f, Mathf.Cos(a) * 0.35f, Mathf.Sin(a) * 0.35f);
                ArtKit.Box(root, "ClockTick", p, new Vector3(0.004f, i % 3 == 0 ? 0.07f : 0.035f, 0.018f), "MarbleDark")
                    .transform.rotation = Quaternion.Euler(-i * 30f, 0f, 0f);
            }
            Hand(root, at, -60f, 0.32f, 0.016f); // minute hand at ten to
            Hand(root, at, 55f, 0.2f, 0.024f);   // hour hand near two
        }

        private static void Hand(Transform root, Vector3 centre, float degreesFromTwelve, float length, float width)
        {
            float a = degreesFromTwelve * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)); // seen from -X, clockwise is towards -Z
            ArtKit.Box(root, "ClockHand", centre + new Vector3(-0.097f, 0f, 0f) + dir * length * 0.4f, new Vector3(0.004f, length, width), "MarbleDark")
                .transform.rotation = Quaternion.Euler(-degreesFromTwelve, 0f, 0f);
        }

        // ---------- Bank sign ----------

        private static void Sign(Transform root)
        {
            // On the south wall above the counter, facing +Z (into the room).
            Quaternion faceRoom = Quaternion.Euler(0f, 180f, 0f);
            float z = -Inner;
            ArtKit.Span(root, "SignBoard", new Vector3(-2.3f, 3.45f, z), new Vector3(2.3f, 4.55f, z + 0.05f), "MarbleDark");
            ArtKit.Span(root, "SignFrameT", new Vector3(-2.36f, 4.55f, z), new Vector3(2.36f, 4.61f, z + 0.07f), "Brass");
            ArtKit.Span(root, "SignFrameB", new Vector3(-2.36f, 3.39f, z), new Vector3(2.36f, 3.45f, z + 0.07f), "Brass");
            ArtKit.Span(root, "SignFrameL", new Vector3(-2.36f, 3.45f, z), new Vector3(-2.3f, 4.55f, z + 0.07f), "Brass");
            ArtKit.Span(root, "SignFrameR", new Vector3(2.3f, 3.45f, z), new Vector3(2.36f, 4.55f, z + 0.07f), "Brass");
            Sign(root, "VALEMONT", new Vector3(-0.45f, 4.14f, z + 0.06f), faceRoom, 4.4f, BrassText, 3f);
            Sign(root, "RESERVE  BANK", new Vector3(-0.45f, 3.76f, z + 0.06f), faceRoom, 2.4f, BrassText, 3f);

            // V monogram: two bars in a brass ring, left of the words (viewer's left is +X here).
            Material brass = ArtKit.Mat("Brass");
            Vector3 centre = new Vector3(1.75f, 4f, z + 0.07f);
            ArtMeshBuilder.Place(root, "MonogramRing", ArtMeshBuilder.Ring(0.36f, 0.42f, 0.03f, 0f, 360f, 40, 1f), brass, centre, faceRoom, 0);
            foreach (float side in new[] { -1f, 1f })
            {
                float tilt = -22f * side; // seen from +Z, +X is on the left
                Vector3 offset = new Vector3(side * 0.085f, 0.02f, 0f);
                ArtKit.Box(root, "MonogramBar", centre + offset, new Vector3(0.07f, 0.5f, 0.03f), "Brass")
                    .transform.rotation = Quaternion.Euler(0f, 0f, tilt);
            }
        }

        /// <summary>Brass lettering in the display face (Cinzel) when it is installed.</summary>
        private static void Sign(Transform root, string text, Vector3 position, Quaternion rotation, float size, Color color, float width)
        {
            HalfSeen.UI.UiFonts.Apply(ArtKit.Text(root, text, position, rotation, size, color, width), true);
        }

        // ---------- Light ----------

        private static void Lights(Transform root)
        {
            // Chandelier in the centre coffer: brass rod, ring and a warm glowing bowl.
            Material brass = ArtKit.Mat("Brass");
            Material glow = ArtKit.Mat("EmissiveWarm");
            const float hangY = 4.25f;
            ArtMeshBuilder.Place(root, "ChandelierRod", ArtMeshBuilder.Cylinder(0.02f, Ceiling - hangY, 8, 1f), brass,
                new Vector3(0f, (Ceiling + hangY) * 0.5f, 0f), Quaternion.identity, 0);
            ArtMeshBuilder.Place(root, "ChandelierRing", ArtMeshBuilder.Ring(0.5f, 0.56f, 0.05f, 0f, 360f, 40, 1f), brass,
                new Vector3(0f, hangY, 0f), Quaternion.Euler(90f, 0f, 0f), 0);
            ArtMeshBuilder.Place(root, "ChandelierBowl", ArtMeshBuilder.Cone(0.42f, 0.12f, 0.22f, 32), glow,
                new Vector3(0f, hangY - 0.1f, 0f), Quaternion.identity, 0);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.53f, hangY + 0.08f, Mathf.Sin(a) * 0.53f);
                ArtMeshBuilder.Place(root, "ChandelierBulb", ArtMeshBuilder.Cylinder(0.035f, 0.12f, 10, 1f), glow, p, Quaternion.identity, 0);
            }
            ArtKit.Point(root, "ChandelierLight", new Vector3(0f, hangY - 0.3f, 0f), Warm, 10f, 3.2f, true);

            // Sconces: two per side wall and two on the south wall either side of the sign.
            foreach (float z in new[] { -2f, 2f })
            {
                Sconce(root, new Vector3(Inner, 2.4f, z), Vector3.left);
                Sconce(root, new Vector3(-Inner, 2.4f, z), Vector3.right);
            }
            Sconce(root, new Vector3(-2.75f, 2.4f, -Inner), Vector3.forward);
            Sconce(root, new Vector3(2.75f, 2.4f, -Inner), Vector3.forward);
            ArtKit.Point(root, "FillNorth", new Vector3(0f, 3.4f, 1.2f), Warm, 7f, 1.1f);
            ArtKit.Point(root, "FillCounter", new Vector3(0f, 2.3f, -2f), Warm, 6f, 1.2f);
        }

        /// <summary>A brass wall sconce with a glowing tulip; only the light from the side walls is real.</summary>
        private static void Sconce(Transform root, Vector3 wallPoint, Vector3 outward)
        {
            Material brass = ArtKit.Mat("Brass");
            Quaternion along = Quaternion.FromToRotation(Vector3.up, outward);
            ArtMeshBuilder.Place(root, "SconcePlate", ArtMeshBuilder.Cylinder(0.08f, 0.02f, 16, 1f), brass, wallPoint + outward * 0.01f, along, 0);
            ArtMeshBuilder.Place(root, "SconceArm", ArtMeshBuilder.Cylinder(0.012f, 0.18f, 8, 1f), brass, wallPoint + outward * 0.1f + Vector3.up * 0.02f, along, 0);
            ArtMeshBuilder.Place(root, "SconceTulip", ArtMeshBuilder.Cone(0.08f, 0.035f, 0.14f, 16), ArtKit.Mat("EmissiveWarm"),
                wallPoint + outward * 0.19f + Vector3.up * 0.1f, Quaternion.identity, 0);
            if (Mathf.Abs(outward.x) > 0.5f)
                ArtKit.Point(root, "SconceLight", wallPoint + outward * 0.3f + Vector3.up * 0.2f, Warm, 3.5f, 0.6f);
        }
    }
}
