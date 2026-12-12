using System.IO;
using HalfSeen.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HalfSeen.Editor.Art
{
    /// <summary>Renders a swatch sheet of the art materials and test shapes to Docs/art/D2/materials.png.</summary>
    public static class ArtPreview
    {
        private const string OutputFolder = "Docs/art/D2";
        private const int Width = 1920;
        private const int Height = 1080;
        private const float Spacing = 1.7f;
        private const int PerRow = 8;

        private static readonly string[] Swatches =
        {
            "MarbleFloor", "MarbleDark", "Plaster", "WoodDark", "ConcreteFloor", "ConcreteWall", "SteelBrushed", "SteelPainted",
            "DiamondPlate", "Brass", "Glass", "BlackRubber", "EmissiveWarm", "EmissiveCold", "EmissiveRed", "HazardStripes"
        };

        [MenuItem("Tools/HALF-SEEN/Art/Preview Materials", priority = 63)]
        public static void MaterialSheet()
        {
            ArtMaterials.BuildAll();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Preview").transform;

            Material floor = ArtMaterials.Get("ConcreteFloor");
            ArtMeshBuilder.PlaceBox(root, "Floor", new Vector3(0f, -0.1f, 2f), new Vector3(18f, 0.2f, 12f), floor, GameLayers.Environment);
            Material wall = ArtMaterials.Get("Plaster");
            ArtMeshBuilder.PlaceBox(root, "BackWall", new Vector3(0f, 3f, 5f), new Vector3(18f, 6f, 0.3f), wall, GameLayers.Environment);

            for (int i = 0; i < Swatches.Length; i++)
            {
                int row = i / PerRow, column = i % PerRow;
                float x = (column - (PerRow - 1) * 0.5f) * Spacing;
                float z = row * 2.6f;
                Material material = ArtMaterials.Get(Swatches[i]);
                Mesh cube = ArtMeshBuilder.Box(Vector3.one, ArtMaterials.TileMeters(material), default, Swatches[i]);
                ArtMeshBuilder.Place(root, Swatches[i], cube, material, new Vector3(x, 0.5f + row * 0.2f, z),
                    Quaternion.Euler(0f, 35f, 0f), 0);
                Label(root, Swatches[i], new Vector3(x, 0.08f, z - 0.95f));
            }

            Material dark = ArtMaterials.Get("MarbleDark");
            Mesh arch = ArtMeshBuilder.Arch(2f, 2.2f, 0.4f, 0.5f, 24, ArtMaterials.TileMeters(dark));
            ArtMeshBuilder.Place(root, "Arch", arch, dark, new Vector3(0f, 0f, 4.6f), Quaternion.identity, 0);
            Material steel = ArtMaterials.Get("SteelBrushed");
            Mesh ring = ArtMeshBuilder.Ring(0.9f, 1.3f, 0.35f, 0f, 360f, 48, ArtMaterials.TileMeters(steel));
            ArtMeshBuilder.Place(root, "Ring", ring, steel, new Vector3(-5.5f, 2.9f, 4.6f), Quaternion.identity, 0);
            Mesh pillar = ArtMeshBuilder.Cylinder(0.35f, 4f, 20, ArtMaterials.TileMeters(wall), true, true);
            ArtMeshBuilder.Place(root, "Column", pillar, wall, new Vector3(5.5f, 2f, 4.2f), Quaternion.identity, 0);

            var sun = new GameObject("Key").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.color = new Color(1f, 0.93f, 0.84f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, -25f, 0f);
            Point(new Vector3(-4f, 3f, -1.5f), new Color(1f, 0.8f, 0.55f));
            Point(new Vector3(4f, 3f, -1.5f), new Color(0.7f, 0.85f, 1f));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.29f, 0.32f);

            var volume = new GameObject("Global").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = ArtRender.LoadProfile(ArtRender.GlobalProfile);

            Directory.CreateDirectory(OutputFolder);
            bool async = EditorSettings.asyncShaderCompilation;
            EditorSettings.asyncShaderCompilation = false;
            Render(new Vector3(0f, 3.2f, -8.5f), Quaternion.Euler(17f, 0f, 0f), 50f, null); // warm-up
            Render(new Vector3(0f, 3.2f, -8.5f), Quaternion.Euler(17f, 0f, 0f), 50f, $"{OutputFolder}/materials.png");
            Render(new Vector3(-2.5f, 1.6f, -1.8f), Quaternion.Euler(14f, 18f, 0f), 50f, $"{OutputFolder}/materials_close.png");
            EditorSettings.asyncShaderCompilation = async;
            Debug.Log($"[HALF-SEEN] Saved {OutputFolder}/materials.png and materials_close.png");
        }

        /// <summary>Renders fixed views of the built Game scene into Docs/art/&lt;folder&gt;/ (editor, no build needed).</summary>
        public static void GameViews(string folder, params (string name, Vector3 eye, Vector3 target)[] views)
        {
            EditorSceneManager.OpenScene("Assets/_HalfSeen/Scenes/Game.unity");
            // Laser lines only get their points at runtime; in the editor they sit at the origin.
            GameObject lasers = GameObject.Find("Lasers");
            if (lasers != null) lasers.SetActive(false);
            string output = "Docs/art/" + folder;
            Directory.CreateDirectory(output);
            bool async = EditorSettings.asyncShaderCompilation;
            EditorSettings.asyncShaderCompilation = false;
            Render(views[0].eye, Quaternion.LookRotation(views[0].target - views[0].eye), 70f, null); // warm-up
            foreach (var view in views)
                Render(view.eye, Quaternion.LookRotation(view.target - view.eye), 70f, $"{output}/{view.name}.png");
            EditorSettings.asyncShaderCompilation = async;
            Debug.Log($"[HALF-SEEN] Saved {views.Length} views to {output}");
        }

        public static void VaultViews() => GameViews("D4",
            ("antechamber_door", new Vector3(0.6f, 1.6f, 37.2f), new Vector3(0f, 1.6f, 44f)),
            ("vault_from_door", new Vector3(0f, 1.6f, 44.6f), new Vector3(0f, 1.1f, 52f)),
            ("deposit_wall", new Vector3(-2.5f, 1.6f, 47f), new Vector3(5.8f, 1.3f, 50.5f)),
            ("code_panel", new Vector3(1.6f, 1.55f, 41.9f), new Vector3(2.2f, 1.45f, 43.8f)),
            ("cipher_room", new Vector3(13f, 1.6f, 37.5f), new Vector3(13f, 1.7f, 43.8f)));

        public static void LightingViews() => GameViews("D7",
            ("hall_wide", new Vector3(-2.4f, 1.7f, 2.6f), new Vector3(1.2f, 1.6f, -3.8f)),
            ("corridor", new Vector3(0f, 1.6f, 13f), new Vector3(0f, 1.3f, 30f)),
            ("antechamber_door", new Vector3(0.6f, 1.6f, 37.2f), new Vector3(0f, 1.6f, 44f)),
            ("vault_from_door", new Vector3(0f, 1.6f, 44.6f), new Vector3(0f, 1.1f, 52f)),
            ("deposit_wall", new Vector3(-2.5f, 1.6f, 47f), new Vector3(5.8f, 1.3f, 50.5f)));

        public static void BankViews() => GameViews("D5",
            ("hall_from_counter", new Vector3(0.4f, 1.65f, -2.1f), new Vector3(0f, 2.2f, 4f)),
            ("hall_wide", new Vector3(-2.4f, 1.7f, 2.6f), new Vector3(1.2f, 1.6f, -3.8f)),
            ("teller_counter", new Vector3(0.9f, 1.6f, -0.6f), new Vector3(-0.3f, 1.4f, -3.4f)),
            ("ceiling_columns", new Vector3(0f, 1.6f, 0f), new Vector3(3.2f, 4.8f, 3.2f)),
            ("spawn_view", new Vector3(0f, 1.65f, -1.5f), new Vector3(0f, 1.5f, 8f)));

        private static void Point(Vector3 position, Color color)
        {
            var light = new GameObject("Fill").AddComponent<Light>();
            light.type = LightType.Point;
            light.transform.position = position;
            light.color = color;
            light.range = 9f;
            light.intensity = 2f;
        }

        private static void Label(Transform parent, string text, Vector3 position)
        {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(60f, 0f, 0f));
            var label = go.AddComponent<TextMeshPro>();
            label.text = text;
            label.fontSize = 1.6f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.rectTransform.sizeDelta = new Vector2(1.7f, 0.4f);
        }

        private static void Render(Vector3 position, Quaternion rotation, float fov, string path)
        {
            var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            if (path != null) File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
