using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// D2 material library. Scans Assets/_HalfSeen/Textures/&lt;Name&gt;/ for ambientCG or Poly Haven maps and
    /// builds Materials/Art/M_&lt;Name&gt;.mat. A missing folder gives a solid-colour material instead.
    /// Re-runnable: materials are updated in place, so scene references survive.
    /// </summary>
    public static class ArtMaterials
    {
        public const string TextureRoot = "Assets/_HalfSeen/Textures";
        public const string MaterialFolder = "Assets/_HalfSeen/Materials/Art";
        private const string GeneratedFolder = ArtRender.ArtFolder + "/Generated";
        private const string LitShader = "Universal Render Pipeline/Lit";

        /// <summary>One library entry: fallback look and how many metres one texture tile covers.</summary>
        public class Def
        {
            public string Name;
            public Color Color;
            public float Smoothness;
            public float Metallic;
            public float TileMeters;
            public bool Optional;

            public Def(string name, Color color, float smoothness, float metallic, float tileMeters, bool optional = false)
            {
                Name = name; Color = color; Smoothness = smoothness; Metallic = metallic;
                TileMeters = tileMeters; Optional = optional;
            }
        }

        public static readonly Def[] Textured =
        {
            new Def("MarbleFloor", new Color(0.86f, 0.84f, 0.80f), 0.80f, 0f, 2f),
            new Def("MarbleDark", new Color(0.07f, 0.07f, 0.08f), 0.85f, 0f, 1.5f),
            new Def("Plaster", new Color(0.86f, 0.83f, 0.77f), 0.20f, 0f, 2f),
            new Def("WoodDark", new Color(0.17f, 0.10f, 0.06f), 0.55f, 0f, 1.5f),
            new Def("ConcreteFloor", new Color(0.42f, 0.42f, 0.41f), 0.35f, 0f, 3f),
            new Def("ConcreteWall", new Color(0.50f, 0.50f, 0.49f), 0.15f, 0f, 3f),
            new Def("SteelBrushed", new Color(0.62f, 0.63f, 0.65f), 0.60f, 1f, 1.5f),
            new Def("SteelPainted", new Color(0.12f, 0.13f, 0.14f), 0.35f, 0.6f, 1.5f),
            new Def("DiamondPlate", new Color(0.50f, 0.50f, 0.52f), 0.50f, 1f, 1f),
            new Def("SteelPlates", new Color(0.45f, 0.46f, 0.48f), 0.45f, 1f, 2f, optional: true),
        };

        private static readonly Dictionary<string, float> TileByMaterial = new Dictionary<string, float>();

        /// <summary>Metres per texture tile for a library material; 1 for anything else.</summary>
        public static float TileMeters(Material material)
        {
            if (TileByMaterial.Count == 0)
            {
                foreach (Def def in Textured) TileByMaterial["M_" + def.Name] = def.TileMeters;
                TileByMaterial["M_HazardStripes"] = HazardTileMeters;
            }
            return material != null && TileByMaterial.TryGetValue(material.name, out float tile) ? tile : 1f;
        }

        public static Material Get(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/M_{name}.mat");

        [MenuItem("Tools/HALF-SEEN/Art/Build Materials", priority = 62)]
        public static void BuildAll()
        {
            ArtRender.EnsureFolder(MaterialFolder);
            ArtRender.EnsureFolder(GeneratedFolder);
            var missing = new List<string>();
            foreach (Def def in Textured)
            {
                bool textured = BuildTextured(def);
                if (!textured && !def.Optional) missing.Add(def.Name);
            }
            BuildExtras();
            AssetDatabase.SaveAssets();
            Debug.Log(missing.Count == 0
                ? "[HALF-SEEN] Art materials built; every texture folder was found."
                : "[HALF-SEEN] Art materials built; solid-colour fallback for: " + string.Join(", ", missing));
        }

        // ---------- Textured materials ----------

        private class Maps
        {
            public string Color, NormalGL, NormalDX, Roughness, AO, Metalness;
        }

        private static bool BuildTextured(Def def)
        {
            Material material = Material("M_" + def.Name);
            Reset(material, def.Color, def.Smoothness, def.Metallic);
            string folder = $"{TextureRoot}/{def.Name}";
            if (!AssetDatabase.IsValidFolder(folder)) return false;

            Maps maps = FindMaps(folder);
            if (maps.Color == null)
            {
                Debug.LogWarning($"[HALF-SEEN] {folder} has no colour map; using the solid colour.");
                return false;
            }

            Import(maps.Color, TextureImporterType.Default, true, false);
            material.SetTexture("_BaseMap", Load(maps.Color));
            material.SetColor("_BaseColor", Color.white);

            string normal = maps.NormalGL ?? maps.NormalDX;
            if (normal != null)
            {
                Import(normal, TextureImporterType.NormalMap, false, maps.NormalGL == null);
                material.SetTexture("_BumpMap", Load(normal));
                material.EnableKeyword("_NORMALMAP");
            }

            string packed = Pack(def, maps, folder);
            if (packed != null)
            {
                Texture2D mask = Load(packed);
                material.SetTexture("_MetallicGlossMap", mask);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_SmoothnessTextureChannel", 0f);
                material.SetFloat("_Smoothness", 1f);
                if (maps.AO != null)
                {
                    material.SetTexture("_OcclusionMap", mask);
                    material.SetFloat("_OcclusionStrength", 1f);
                    material.EnableKeyword("_OCCLUSIONMAP");
                }
            }
            EditorUtility.SetDirty(material);
            return true;
        }

        private static Maps FindMaps(string folder)
        {
            var maps = new Maps();
            foreach (string file in Directory.GetFiles(folder))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".tga" && ext != ".exr") continue;
                string name = Path.GetFileNameWithoutExtension(file);
                if (name.EndsWith("_MaskPacked")) continue;
                string path = file.Replace('\\', '/');
                var tokens = new HashSet<string>(name.ToLowerInvariant().Split('_', '-', ' ', '.'));

                if (Has(tokens, "color", "diff", "diffuse", "albedo", "basecolor")) maps.Color ??= path;
                else if (Has(tokens, "normalgl") || (Has(tokens, "nor", "normal") && Has(tokens, "gl"))) maps.NormalGL ??= path;
                else if (Has(tokens, "normaldx") || (Has(tokens, "nor", "normal") && Has(tokens, "dx"))) maps.NormalDX ??= path;
                else if (Has(tokens, "roughness", "rough")) maps.Roughness ??= path;
                else if (Has(tokens, "ambientocclusion", "ao")) maps.AO ??= path;
                else if (Has(tokens, "metalness", "metallic", "metal")) maps.Metalness ??= path;
            }
            return maps;
        }

        private static bool Has(HashSet<string> tokens, params string[] any) => any.Any(tokens.Contains);

        /// <summary>R = metallic, G = AO, A = 1 - roughness, as URP Lit reads a metallic map.</summary>
        private static string Pack(Def def, Maps maps, string folder)
        {
            if (maps.Roughness == null && maps.AO == null && maps.Metalness == null) return null;
            Texture2D rough = ReadRaw(maps.Roughness);
            Texture2D ao = ReadRaw(maps.AO);
            Texture2D metal = ReadRaw(maps.Metalness);
            Texture2D size = rough ?? ao ?? metal;
            int width = size.width, height = size.height;

            var result = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[width * height];
            byte[] metalChannel = Channel(metal, width, height);
            byte[] aoChannel = Channel(ao, width, height);
            byte[] roughChannel = Channel(rough, width, height);
            byte constantMetal = (byte)Mathf.RoundToInt(def.Metallic * 255f);
            byte constantSmooth = (byte)Mathf.RoundToInt(def.Smoothness * 255f);
            for (int i = 0; i < pixels.Length; i++)
            {
                byte r = metalChannel != null ? metalChannel[i] : constantMetal;
                byte g = aoChannel != null ? aoChannel[i] : (byte)255;
                byte a = roughChannel != null ? (byte)(255 - roughChannel[i]) : constantSmooth;
                pixels[i] = new Color32(r, g, 0, a);
            }
            result.SetPixels32(pixels);
            string path = $"{folder}/{def.Name}_MaskPacked.png";
            File.WriteAllBytes(path, result.EncodeToPNG());
            Object.DestroyImmediate(result);
            foreach (Texture2D t in new[] { rough, ao, metal }) if (t != null) Object.DestroyImmediate(t);

            AssetDatabase.ImportAsset(path);
            Import(path, TextureImporterType.Default, false, false);
            return path;
        }

        /// <summary>The red channel at the given size (resampled if the map is a different size).</summary>
        private static byte[] Channel(Texture2D texture, int width, int height)
        {
            if (texture == null) return null;
            var channel = new byte[width * height];
            if (texture.width == width && texture.height == height)
            {
                Color32[] source = texture.GetPixels32();
                for (int i = 0; i < channel.Length; i++) channel[i] = source[i].r;
                return channel;
            }
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    channel[y * width + x] = (byte)Mathf.RoundToInt(
                        texture.GetPixelBilinear((x + 0.5f) / width, (y + 0.5f) / height).r * 255f);
            return channel;
        }

        /// <summary>The file's own pixels, without import conversions.</summary>
        private static Texture2D ReadRaw(string path)
        {
            if (path == null) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        private static void Import(string path, TextureImporterType type, bool srgb, bool flipGreen)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { AssetDatabase.ImportAsset(path); importer = (TextureImporter)AssetImporter.GetAtPath(path); }
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.flipGreenChannel = flipGreen;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }

        private static Texture2D Load(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        // ---------- Extras without textures ----------

        private const float HazardTileMeters = 0.5f;
        private const int HazardSize = 256;

        private static void BuildExtras()
        {
            Reset(Material("M_Brass"), new Color(0.78f, 0.58f, 0.28f), 0.82f, 1f);
            Reset(Material("M_BlackRubber"), new Color(0.03f, 0.03f, 0.03f), 0.12f, 0f);

            Material glass = Material("M_Glass");
            Reset(glass, new Color(0.72f, 0.84f, 0.95f, 0.16f), 0.95f, 0f);
            MakeTransparent(glass);

            Emissive("M_EmissiveWarm", new Color(1f, 0.78f, 0.5f), new Color(4f, 2.7f, 1.5f));
            Emissive("M_EmissiveCold", new Color(0.8f, 0.92f, 1f), new Color(2.4f, 3f, 3.6f));
            Emissive("M_EmissiveRed", new Color(1f, 0.1f, 0.08f), new Color(4f, 0.25f, 0.15f));

            Reset(Material("M_PaintYellow"), new Color(0.88f, 0.66f, 0.1f), 0.3f, 0f);
            Reset(Material("M_PaintRed"), new Color(0.62f, 0.06f, 0.05f), 0.45f, 0f);
            Reset(Material("M_PaintWhite"), new Color(0.86f, 0.86f, 0.84f), 0.25f, 0f);
            Reset(Material("M_PlasticLight"), new Color(0.78f, 0.79f, 0.8f), 0.5f, 0f);
            StainDecal();
            LightShaft();

            Material stripes = Material("M_HazardStripes");
            Reset(stripes, Color.white, 0.35f, 0.2f);
            stripes.SetTexture("_BaseMap", HazardTexture());
            EditorUtility.SetDirty(stripes);
        }

        private static void Emissive(string name, Color baseColor, Color emission)
        {
            Material material = Material(name);
            Reset(material, baseColor, 0.5f, 0f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            // URP enables _EMISSION only with the realtime flag; baked keeps it in lightmaps later.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission |
                                               MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(material);
        }

        /// <summary>Faint additive unlit material for fake light shafts under spotlights.</summary>
        private static void LightShaft()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            string path = $"{MaterialFolder}/M_LightShaft.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(unlit) { name = "M_LightShaft" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = unlit;
            material.SetColor("_BaseColor", new Color(0.55f, 0.7f, 1f, 0.045f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f); // additive
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
        }

        private const int StainSize = 256;

        /// <summary>A soft, blotchy grime decal for floors and walls (URP decal shader graph).</summary>
        private static void StainDecal()
        {
            string texturePath = $"{GeneratedFolder}/Stain.png";
            var texture = new Texture2D(StainSize, StainSize, TextureFormat.RGBA32, false);
            var grime = new Color(0.12f, 0.1f, 0.08f);
            for (int y = 0; y < StainSize; y++)
                for (int x = 0; x < StainSize; x++)
                {
                    float u = x / (float)StainSize, v = y / (float)StainSize;
                    float edge = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2.1f);
                    float noise = Mathf.PerlinNoise(u * 6f, v * 6f) * 0.65f + Mathf.PerlinNoise(u * 19f + 7f, v * 19f + 3f) * 0.35f;
                    float alpha = Mathf.Clamp01((noise - 0.38f) * 2.4f) * Mathf.SmoothStep(0f, 1f, edge) * 0.75f;
                    texture.SetPixel(x, y, new Color(grime.r, grime.g, grime.b, alpha));
                }
            File.WriteAllBytes(texturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(texturePath);
            Import(texturePath, TextureImporterType.Default, true, false);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            Shader decal = Shader.Find("Shader Graphs/Decal");
            if (decal == null) { Debug.LogWarning("[HALF-SEEN] URP decal shader not found; no stain decal."); return; }
            string path = $"{MaterialFolder}/M_DecalStain.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(decal) { name = "M_DecalStain" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = decal;
            material.SetTexture("Base_Map", Load(texturePath));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        private static Texture2D HazardTexture()
        {
            string path = $"{GeneratedFolder}/HazardStripes.png";
            var texture = new Texture2D(HazardSize, HazardSize, TextureFormat.RGB24, false);
            var yellow = new Color(0.96f, 0.76f, 0.1f);
            var black = new Color(0.05f, 0.05f, 0.05f);
            for (int y = 0; y < HazardSize; y++)
                for (int x = 0; x < HazardSize; x++)
                    texture.SetPixel(x, y, ((x + y) / (HazardSize / 2)) % 2 == 0 ? yellow : black);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            Import(path, TextureImporterType.Default, true, false);
            return Load(path);
        }

        // ---------- Material helpers ----------

        private static Material Material(string name)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(LitShader)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        /// <summary>Back to a plain opaque Lit material with the given look, maps and keywords cleared.</summary>
        private static void Reset(Material material, Color color, float smoothness, float metallic)
        {
            material.shader = Shader.Find(LitShader);
            foreach (string map in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" })
                material.SetTexture(map, null);
            foreach (string keyword in material.shaderKeywords) material.DisableKeyword(keyword);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.Zero);
            material.renderQueue = (int)RenderQueue.Geometry;
            material.SetOverrideTag("RenderType", "Opaque");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        private static void MakeTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
        }
    }
}
