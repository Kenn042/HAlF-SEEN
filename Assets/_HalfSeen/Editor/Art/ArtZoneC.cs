using System.Collections.Generic;
using HalfSeen.Art;
using HalfSeen.Core;
using UnityEditor;
using UnityEngine;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// D4, Zone C: antechamber (code panel), Cipher room and the vault.
    /// Round vault face on the existing sliding door (logic untouched), safe-deposit walls,
    /// diamond-plate floor, dark stone pedestal under a spotlight, a matte backing for the
    /// Cipher UV text, a code panel housing with a status LED and cold white light.
    /// Re-runnable: replaces "ART_ZoneC" and the door's "ArtVisual" child.
    /// </summary>
    public static class ArtZoneC
    {
        public const string RootName = "ART_ZoneC";
        private const string DoorVisualName = "ArtVisual";

        private const float RoomCeiling = 3.4f;
        private const float CipherCeiling = 3.0f;
        private const float CorridorCeiling = 2.8f;
        private const float DoorLine = 44f;
        private const float DoorSlot = 0.5f; // ceiling gap the door rises into
        private const float Face = 0.15f;    // half wall thickness

        private static readonly Color ColdWhite = new Color(0.86f, 0.93f, 1f);

        [MenuItem("Tools/HALF-SEEN/Art/Build Zone C (Vault)", priority = 71)]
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
            VaultDoor(root);
            DepositWalls(root);
            Pedestal(root);
            CipherBacking(root);
            CodePanelHousing(root);
            Lights(root);
            Debug.Log("[HALF-SEEN] Art Zone C built.");
        }

        // ---------- Shell ----------

        private static void Shell(Transform root)
        {
            ArtKit.Reskin(root, ArtKit.Mat("ConcreteWall"), "Antechamber_N", "Antechamber_E", "Antechamber_W",
                "CipherCorridor_", "CipherRoom_");
            ArtKit.Reskin(root, ArtKit.Mat("SteelPainted"), "Vault_");

            // Floors.
            ArtKit.Span(root, "Floor_Antechamber", new Vector3(-6f + Face, -0.02f, 36f + Face), new Vector3(6f - Face, 0.005f, DoorLine), "ConcreteFloor", GameLayers.Environment);
            ArtKit.Span(root, "Floor_Vault", new Vector3(-6f + Face, -0.02f, DoorLine), new Vector3(6f - Face, 0.006f, 54f - Face), "DiamondPlate", GameLayers.Environment);
            ArtKit.Span(root, "Floor_CipherCorridor", new Vector3(6f - Face, -0.02f, 38f + Face), new Vector3(10f + Face, 0.005f, 40f - Face), "ConcreteFloor", GameLayers.Environment);
            ArtKit.Span(root, "Floor_CipherRoom", new Vector3(10f + Face, -0.02f, 34f + Face), new Vector3(16f - Face, 0.005f, 44f - Face), "ConcreteFloor", GameLayers.Environment);

            // Ceilings, with a slot over the door line for the sliding door, capped above.
            ArtKit.Span(root, "Ceiling_Antechamber", new Vector3(-6f, RoomCeiling, 36f - Face), new Vector3(6f, RoomCeiling + 0.2f, DoorLine - DoorSlot), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Ceiling_Vault", new Vector3(-6f, RoomCeiling, DoorLine + DoorSlot), new Vector3(6f, RoomCeiling + 0.2f, 54f + Face), "SteelPainted", GameLayers.Environment);
            ArtKit.Span(root, "DoorSlotCap", new Vector3(-6f, 3.5f, DoorLine - DoorSlot), new Vector3(6f, 3.6f, DoorLine + DoorSlot), "SteelPainted", GameLayers.Environment);
            foreach (float side in new[] { -1f, 1f })
                ArtKit.Span(root, "DoorSlotSide", new Vector3(side > 0 ? 1.25f : -6f, RoomCeiling, DoorLine - DoorSlot), new Vector3(side > 0 ? 6f : -1.25f, 3.5f, DoorLine + DoorSlot), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Ceiling_CipherCorridor", new Vector3(6f - Face, CorridorCeiling, 38f - Face), new Vector3(10f + Face, CorridorCeiling + 0.2f, 40f + Face), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Ceiling_CipherRoom", new Vector3(10f - Face, CipherCeiling, 34f - Face), new Vector3(16f + Face, CipherCeiling + 0.2f, 44f + Face), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Lintel_CipherCorridor", new Vector3(6f - Face, CorridorCeiling, 38f), new Vector3(6f + Face, 3.5f, 40f), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Lintel_CipherRoom", new Vector3(10f - Face, CorridorCeiling, 38f), new Vector3(10f + Face, 3.5f, 40f), "ConcreteWall", GameLayers.Environment);
            ArtKit.Span(root, "Lintel_ReturnCorridor", new Vector3(-6f - Face, 2.8f, 49.6f), new Vector3(-6f + Face, 3.5f, 52.4f), "SteelPainted", GameLayers.Environment);

            // Steel cladding on the antechamber's vault wall, either side of the door.
            float wallFace = DoorLine - Face;
            foreach (float side in new[] { -1f, 1f })
            {
                float inner = side * 1.2f, outer = side * 5.85f;
                ArtKit.Span(root, "VaultWallCladding", new Vector3(Mathf.Min(inner, outer), 0f, wallFace - 0.03f), new Vector3(Mathf.Max(inner, outer), RoomCeiling, wallFace), "SteelBrushed");
                for (float x = 2.9f; x < 5.8f; x += 1.2f)
                    ArtKit.Span(root, "CladdingSeam", new Vector3(side * x - 0.012f, 0f, wallFace - 0.035f), new Vector3(side * x + 0.012f, RoomCeiling, wallFace - 0.03f), "SteelPainted");
                // Jambs dressing the opening edges.
                ArtKit.Span(root, "DoorJamb", new Vector3(side * 1.2f - (side > 0 ? 0f : 0.02f) , 0f, DoorLine - Face), new Vector3(side * 1.2f + (side > 0 ? 0.02f : 0f), 3.5f, DoorLine + Face), "SteelBrushed");
            }
            // Wainscot band and skirting in the antechamber.
            ArtKit.Span(root, "AnteSkirting_W", new Vector3(-6f + Face, 0f, 36f + Face), new Vector3(-6f + Face + 0.02f, 0.14f, DoorLine - Face), "SteelPainted");
            ArtKit.Span(root, "AnteSkirting_E", new Vector3(6f - Face - 0.02f, 0f, 36f + Face), new Vector3(6f - Face, 0.14f, 38f), "SteelPainted");
            ArtKit.Span(root, "AnteSkirting_E2", new Vector3(6f - Face - 0.02f, 0f, 40f), new Vector3(6f - Face, 0.14f, DoorLine - Face), "SteelPainted");
            ArtKit.Span(root, "VaultHazard", new Vector3(-1.2f, 0.006f, DoorLine - 0.6f), new Vector3(1.2f, 0.01f, DoorLine - Face), "HazardStripes");
            ArtKit.Text(root, "VAULT 01", new Vector3(0f, 3.15f, wallFace - 0.04f), Quaternion.identity, 5f, new Color(0.82f, 0.84f, 0.86f), 3f);
        }

        // ---------- Vault door: a round vault face on the existing sliding slab ----------

        private static void VaultDoor(Transform root)
        {
            Transform door = GameObject.Find("VaultDoor")?.transform;
            if (door == null) { Debug.LogError("[HALF-SEEN] VaultDoor not found."); return; }
            Transform old = door.Find(DoorVisualName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var doorRenderer = door.GetComponent<MeshRenderer>();
            if (doorRenderer != null) doorRenderer.enabled = false;

            // Children of the scaled slab get the inverse scale, so the meshes below are in metres.
            var visual = new GameObject(DoorVisualName).transform;
            visual.SetParent(door, false);
            Vector3 s = door.localScale;
            visual.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

            const float front = -0.1f; // slab front face, towards the antechamber (-Z)
            var steel = new List<(Mesh, Matrix4x4)>();
            var brushed = new List<(Mesh, Matrix4x4)>();
            var brass = new List<(Mesh, Matrix4x4)>();
            Quaternion faceOut = Quaternion.Euler(-90f, 0f, 0f); // cylinder axis -> -Z

            steel.Add((ArtMeshBuilder.Box(new Vector3(2.4f, 3f, 0.2f), 1.5f), Matrix4x4.identity));
            brushed.Add((ArtMeshBuilder.Cylinder(1.15f, 0.08f, 48, 1.5f), Matrix4x4.TRS(new Vector3(0f, 0f, front - 0.04f), faceOut, Vector3.one)));
            brushed.Add((ArtMeshBuilder.Ring(0.86f, 0.94f, 0.05f, 0f, 360f, 48, 1f), Matrix4x4.Translate(new Vector3(0f, 0f, front - 0.1f))));
            brushed.Add((ArtMeshBuilder.Cylinder(0.55f, 0.04f, 40, 1f), Matrix4x4.TRS(new Vector3(0f, 0f, front - 0.1f), faceOut, Vector3.one)));
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                var at = new Vector3(Mathf.Cos(a) * 1.04f, Mathf.Sin(a) * 1.04f, front - 0.105f);
                steel.Add((ArtMeshBuilder.Cylinder(0.04f, 0.05f, 10, 1f, true, true), Matrix4x4.TRS(at, faceOut, Vector3.one)));
            }
            // Wheel handle: rim, three spokes and a hub.
            float wheelZ = front - 0.2f;
            brass.Add((ArtMeshBuilder.Ring(0.36f, 0.41f, 0.05f, 0f, 360f, 36, 1f), Matrix4x4.Translate(new Vector3(0f, 0f, wheelZ))));
            for (int i = 0; i < 3; i++)
                brass.Add((ArtMeshBuilder.Box(new Vector3(0.8f, 0.045f, 0.04f), 1f),
                    Matrix4x4.TRS(new Vector3(0f, 0f, wheelZ), Quaternion.Euler(0f, 0f, i * 60f), Vector3.one)));
            brass.Add((ArtMeshBuilder.Cylinder(0.08f, 0.14f, 20, 1f), Matrix4x4.TRS(new Vector3(0f, 0f, wheelZ + 0.05f), faceOut, Vector3.one)));
            // Locking bars on the slab corners outside the round face.
            foreach (float x in new[] { -1.05f, 1.05f })
                foreach (float y in new[] { -1.25f, 1.25f })
                    brushed.Add((ArtMeshBuilder.Box(new Vector3(0.18f, 0.32f, 0.04f), 1f), Matrix4x4.Translate(new Vector3(x, y, front - 0.02f))));

            DoorPart(visual, "Slab", steel, "SteelPainted");
            DoorPart(visual, "Face", brushed, "SteelBrushed");
            DoorPart(visual, "Wheel", brass, "Brass");

            // Fixed frame: heavy riveted pilasters either side of the opening (clear of the rising door)
            // and a hinge block on the left.
            float wall = DoorLine - Face;
            foreach (float side in new[] { -1f, 1f })
            {
                float inner = side * 1.25f, outer = side * 1.62f;
                ArtKit.Span(root, "Pilaster", new Vector3(Mathf.Min(inner, outer), 0f, wall - 0.2f), new Vector3(Mathf.Max(inner, outer), RoomCeiling, wall), "SteelBrushed");
                for (float y = 0.35f; y < RoomCeiling; y += 0.45f)
                {
                    Material rivet = ArtKit.Mat("SteelPainted");
                    ArtMeshBuilder.Place(root, "Rivet", ArtMeshBuilder.Cylinder(0.025f, 0.03f, 8, 1f), rivet,
                        new Vector3(side * 1.435f, y, wall - 0.215f), Quaternion.Euler(-90f, 0f, 0f), 0);
                }
            }
            ArtKit.Span(root, "HingeBlock", new Vector3(-1.98f, 0.75f, wall - 0.26f), new Vector3(-1.6f, 2.25f, wall), "SteelPainted");
            foreach (float y in new[] { 0.95f, 1.5f, 2.05f })
                ArtMeshBuilder.Place(root, "HingeKnuckle", ArtMeshBuilder.Cylinder(0.09f, 0.3f, 16, 1f), ArtKit.Mat("SteelBrushed"),
                    new Vector3(-1.79f, y, wall - 0.3f), Quaternion.identity, 0);
        }

        private static void DoorPart(Transform visual, string name, List<(Mesh, Matrix4x4)> parts, string material)
        {
            Mesh mesh = ArtMeshBuilder.Combine("VaultDoor_" + name, parts.ToArray());
            foreach (var part in parts) if (part.Item1 != null) Object.DestroyImmediate(part.Item1);
            GameObject go = ArtMeshBuilder.Place(visual, name, mesh, ArtKit.Mat(material), Vector3.zero, Quaternion.identity, 0);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            GameObjectUtility.SetStaticEditorFlags(go, 0); // the door moves
        }

        // ---------- Safe-deposit walls ----------

        private const float BoxWidth = 0.46f;
        private const float BoxHeight = 0.3f;
        private const float CabinetDepth = 0.32f;
        private const float GridBottom = 0.3f;
        private const int Rows = 7;

        private static void DepositWalls(Transform root)
        {
            float innerX = 6f - Face;
            // East wall, full length; west wall stops before the return-corridor opening; north wall.
            DepositWall(root, "East", new Vector3(innerX, 0f, 49.3f), Quaternion.LookRotation(Vector3.left), 8.6f);
            DepositWall(root, "West", new Vector3(-innerX, 0f, 46.95f), Quaternion.LookRotation(Vector3.right), 4.4f);
            DepositWall(root, "North", new Vector3(0f, 0f, 54f - Face), Quaternion.LookRotation(Vector3.back), 9.4f);
        }

        /// <summary>A cabinet against a wall: origin at the wall face, local +Z into the room.</summary>
        private static void DepositWall(Transform root, string name, Vector3 wallPoint, Quaternion rotation, float width)
        {
            var wall = new GameObject("Deposit_" + name).transform;
            wall.SetParent(root, false);
            wall.SetPositionAndRotation(wallPoint, rotation);

            int columns = Mathf.FloorToInt(width / BoxWidth);
            float gridWidth = columns * BoxWidth;
            float gridTop = GridBottom + Rows * BoxHeight;

            // Carcass with a collider so nobody walks into the boxes.
            GameObject carcass = Local(wall, "Carcass", ArtMeshBuilder.Box(new Vector3(gridWidth + 0.12f, gridTop + 0.1f, CabinetDepth), 1.5f),
                "SteelPainted", new Vector3(0f, (gridTop + 0.1f) * 0.5f, CabinetDepth * 0.5f));
            var collider = carcass.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = new Vector3(gridWidth + 0.12f, gridTop + 0.1f, CabinetDepth);
            Local(wall, "Cornice", ArtMeshBuilder.Box(new Vector3(gridWidth + 0.2f, 0.08f, CabinetDepth + 0.06f), 1.5f), "Brass",
                new Vector3(0f, gridTop + 0.14f, CabinetDepth * 0.5f + 0.03f));

            var doors = new List<(Mesh, Matrix4x4)>();
            var handles = new List<(Mesh, Matrix4x4)>();
            var keyholes = new List<(Mesh, Matrix4x4)>();
            Mesh doorMesh = ArtMeshBuilder.Box(new Vector3(BoxWidth - 0.025f, BoxHeight - 0.025f, 0.02f), 1f);
            Mesh handleMesh = ArtMeshBuilder.Box(new Vector3(0.012f, 0.07f, 0.02f), 1f);
            Mesh keyMesh = ArtMeshBuilder.Cylinder(0.011f, 0.006f, 10, 1f);
            var plates = new List<(Mesh, Matrix4x4)>();
            Mesh plateMesh = ArtMeshBuilder.Box(new Vector3(0.09f, 0.035f, 0.004f), 1f);
            float front = CabinetDepth + 0.01f;
            for (int row = Rows - 1; row >= 0; row--)
                for (int c = 0; c < columns; c++)
                {
                    float x = -gridWidth * 0.5f + (c + 0.5f) * BoxWidth;
                    float y = GridBottom + (row + 0.5f) * BoxHeight;
                    doors.Add((doorMesh, Matrix4x4.Translate(new Vector3(x, y, front))));
                    handles.Add((handleMesh, Matrix4x4.Translate(new Vector3(x + BoxWidth * 0.36f, y, front + 0.02f))));
                    keyholes.Add((keyMesh, Matrix4x4.TRS(new Vector3(x + BoxWidth * 0.36f, y + 0.07f, front + 0.012f), Quaternion.Euler(90f, 0f, 0f), Vector3.one)));
                    plates.Add((plateMesh, Matrix4x4.Translate(new Vector3(x - BoxWidth * 0.18f, y + 0.08f, front + 0.012f))));
                }
            Combined(wall, "Doors", doors, "SteelBrushed");
            Combined(wall, "Handles", handles, "Brass");
            Combined(wall, "Keyholes", keyholes, "BlackRubber");
            Combined(wall, "NumberPlates", plates, "Brass");
            Object.DestroyImmediate(doorMesh);
            Object.DestroyImmediate(handleMesh);
            Object.DestroyImmediate(keyMesh);
            Object.DestroyImmediate(plateMesh);
        }

        private static void Combined(Transform parent, string name, List<(Mesh, Matrix4x4)> parts, string material)
        {
            Mesh mesh = ArtMeshBuilder.Combine(parent.name + "_" + name, parts.ToArray());
            Local(parent, name, mesh, material, Vector3.zero);
        }

        // ---------- Pedestal, Cipher wall, code panel ----------

        private static void Pedestal(Transform root)
        {
            ArtKit.Reskin(root, ArtKit.Mat("MarbleDark"), "LootPedestalBase");
            GameObject reskinned = GameObject.Find("Art_LootPedestalBase");
            if (reskinned != null) Object.DestroyImmediate(reskinned); // replaced by the tiered stone below
            ArtKit.Span(root, "Pedestal_Plinth", new Vector3(-0.75f, 0f, 49.25f), new Vector3(0.75f, 0.14f, 50.75f), "MarbleDark");
            ArtKit.Span(root, "Pedestal_Body", new Vector3(-0.56f, 0.14f, 49.44f), new Vector3(0.56f, 0.9f, 50.56f), "MarbleDark");
            ArtKit.Span(root, "Pedestal_Top", new Vector3(-0.66f, 0.9f, 49.34f), new Vector3(0.66f, 1.0f, 50.66f), "MarbleDark");
            ArtKit.Span(root, "Pedestal_Band", new Vector3(-0.57f, 0.78f, 49.43f), new Vector3(0.57f, 0.82f, 50.57f), "Brass");
            ArtKit.Span(root, "Pedestal_Plaque", new Vector3(-0.2f, 0.4f, 49.425f), new Vector3(0.2f, 0.52f, 49.44f), "Brass");
        }

        private static void CipherBacking(Transform root)
        {
            Transform slot = GameObject.Find("CipherWallSlot")?.transform;
            if (slot == null) return;
            Vector3 p = slot.position;
            // Matte black field behind the plate (plate front is at about z - 0.02), framed in painted steel.
            ArtKit.Span(root, "CipherBacking", new Vector3(p.x - 1.7f, p.y - 0.9f, 43.835f), new Vector3(p.x + 1.7f, p.y + 0.9f, 43.85f), "BlackRubber");
            ArtKit.Span(root, "CipherFrame_T", new Vector3(p.x - 1.78f, p.y + 0.9f, 43.8f), new Vector3(p.x + 1.78f, p.y + 0.98f, 43.85f), "SteelPainted");
            ArtKit.Span(root, "CipherFrame_B", new Vector3(p.x - 1.78f, p.y - 0.98f, 43.8f), new Vector3(p.x + 1.78f, p.y - 0.9f, 43.85f), "SteelPainted");
            ArtKit.Span(root, "CipherFrame_L", new Vector3(p.x - 1.78f, p.y - 0.9f, 43.8f), new Vector3(p.x - 1.7f, p.y + 0.9f, 43.85f), "SteelPainted");
            ArtKit.Span(root, "CipherFrame_R", new Vector3(p.x + 1.7f, p.y - 0.9f, 43.8f), new Vector3(p.x + 1.78f, p.y + 0.9f, 43.85f), "SteelPainted");
            ArtKit.Text(root, "ARCHIVE  C-3", new Vector3(p.x, p.y + 1.15f, 43.84f), Quaternion.identity, 3f, new Color(0.7f, 0.72f, 0.75f), 3f);
        }

        private static void CodePanelHousing(Transform root)
        {
            GameObject panel = GameObject.Find(CipherBuilder.PanelName);
            if (panel == null) return;
            Vector3 p = panel.transform.position;
            // The keypad body spans z p+0.01 .. p+0.09; the housing sits behind and around it.
            ArtKit.Span(root, "KeypadBackplate", new Vector3(p.x - 0.36f, p.y - 0.47f, p.z + 0.03f), new Vector3(p.x + 0.36f, p.y + 0.52f, p.z + 0.05f), "SteelBrushed");
            ArtKit.Span(root, "KeypadHood", new Vector3(p.x - 0.36f, p.y + 0.42f, p.z - 0.09f), new Vector3(p.x + 0.36f, p.y + 0.46f, p.z + 0.03f), "SteelBrushed");
            ArtKit.Span(root, "KeypadRail_L", new Vector3(p.x - 0.36f, p.y - 0.47f, p.z - 0.04f), new Vector3(p.x - 0.32f, p.y + 0.42f, p.z + 0.03f), "SteelBrushed");
            ArtKit.Span(root, "KeypadRail_R", new Vector3(p.x + 0.32f, p.y - 0.47f, p.z - 0.04f), new Vector3(p.x + 0.36f, p.y + 0.42f, p.z + 0.03f), "SteelBrushed");
            ArtKit.Span(root, "ScreenFrame", new Vector3(p.x - 0.24f, p.y + 0.06f, p.z + 0.002f), new Vector3(p.x + 0.24f, p.y + 0.24f, p.z + 0.012f), "BlackRubber");
            GameObject led = ArtKit.Span(root, "StatusLed", new Vector3(p.x - 0.03f, p.y + 0.3f, p.z - 0.005f), new Vector3(p.x + 0.03f, p.y + 0.36f, p.z + 0.01f), "EmissiveRed");
            GameObjectUtility.SetStaticEditorFlags(led, 0);
            var status = led.AddComponent<DoorStatusLed>();
            NetworkSceneBuilder.Set(status, "panel", panel.GetComponent<HalfSeen.Cipher.CodePanel>());
            NetworkSceneBuilder.Set(status, "led", led.GetComponent<Renderer>());
        }

        // ---------- Light ----------

        private static void Lights(Transform root)
        {
            // Cold ceiling panels in the vault and the antechamber.
            foreach (Vector3 at in new[] { new Vector3(-3f, 0f, 47f), new Vector3(3f, 0f, 47f), new Vector3(-3f, 0f, 52f), new Vector3(3f, 0f, 52f) })
                CeilingPanel(root, at, RoomCeiling, 2.4f);
            foreach (Vector3 at in new[] { new Vector3(-3f, 0f, 40f), new Vector3(3f, 0f, 40f) })
                CeilingPanel(root, at, RoomCeiling, 2.2f);
            CeilingPanel(root, new Vector3(13f, 0f, 37f), CipherCeiling, 0.6f);

            // Spotlight on the loot, with a faint fake light shaft.
            var spot = new GameObject("LootSpot").AddComponent<Light>();
            spot.transform.SetParent(root, false);
            spot.transform.SetPositionAndRotation(new Vector3(0f, RoomCeiling - 0.05f, 50f), Quaternion.Euler(90f, 0f, 0f));
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.96f, 0.9f);
            spot.spotAngle = 34f;
            spot.innerSpotAngle = 18f;
            spot.range = 6f;
            spot.intensity = 9f;
            spot.shadows = LightShadows.Soft;
            spot.lightmapBakeType = LightmapBakeType.Realtime;
            ArtKit.Span(root, "SpotHousing", new Vector3(-0.16f, RoomCeiling - 0.18f, 49.84f), new Vector3(0.16f, RoomCeiling, 50.16f), "BlackRubber");
            Material shaft = ArtKit.Mat("LightShaft");
            if (shaft != null)
            {
                float height = RoomCeiling - 1.05f;
                ArtMeshBuilder.Place(root, "LightShaft", ArtMeshBuilder.Cone(0.12f, 0.72f, height, 24), shaft,
                    new Vector3(0f, 1.05f + height * 0.5f, 50f), Quaternion.identity, 0);
                ArtMeshBuilder.Place(root, "LightShaftCore", ArtMeshBuilder.Cone(0.1f, 0.45f, height, 24), shaft,
                    new Vector3(0f, 1.05f + height * 0.5f, 50f), Quaternion.identity, 0);
            }
        }

        private static void CeilingPanel(Transform root, Vector3 at, float ceiling, float intensity)
        {
            ArtKit.Span(root, "PanelFrame", new Vector3(at.x - 0.65f, ceiling - 0.05f, at.z - 0.65f), new Vector3(at.x + 0.65f, ceiling, at.z + 0.65f), "SteelPainted");
            ArtKit.Span(root, "PanelLight", new Vector3(at.x - 0.58f, ceiling - 0.06f, at.z - 0.58f), new Vector3(at.x + 0.58f, ceiling - 0.05f, at.z + 0.58f), "EmissiveCold");
            ArtKit.Point(root, "PanelLightSource", new Vector3(at.x, ceiling - 0.4f, at.z), ColdWhite, 9f, intensity);
        }

        private static GameObject Local(Transform parent, string name, Mesh mesh, string material, Vector3 localPosition)
        {
            GameObject go = ArtMeshBuilder.Place(parent, name, mesh, ArtKit.Mat(material), Vector3.zero, Quaternion.identity, 0);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }
    }
}
