using System.IO;
using System.Linq;
using HalfSeen.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// Makes dynamic TextMeshPro font assets from the .ttf files in Assets/_HalfSeen/Fonts (Cinzel for
    /// titles, Inter for UI) and writes Resources/UiFontSet. Missing files leave that face empty, so the
    /// UI keeps the TextMeshPro default font.
    /// </summary>
    public static class ArtFonts
    {
        private const string FontFolder = "Assets/_HalfSeen/Fonts";
        private const string OutputFolder = "Assets/_HalfSeen/Art/Fonts";
        private const string SetPath = "Assets/_HalfSeen/Resources/" + UiFonts.ResourceName + ".asset";

        [MenuItem("Tools/HALF-SEEN/Art/Build Fonts", priority = 62)]
        public static void Build()
        {
            var set = AssetDatabase.LoadAssetAtPath<UiFontSet>(SetPath);
            if (set == null)
            {
                ArtRender.EnsureFolder("Assets/_HalfSeen/Resources");
                set = ScriptableObject.CreateInstance<UiFontSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.title = MakeFont("Cinzel", "Bold", "SemiBold", "Regular");
            set.body = MakeFont("Inter", "SemiBold", "Medium", "Regular", "Bold");
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HALF-SEEN] Fonts: title={(set.title != null ? set.title.name : "default (Cinzel missing)")}, " +
                      $"body={(set.body != null ? set.body.name : "default (Inter missing)")}");
        }

        /// <summary>Finds Family-Style.ttf (first style that exists) and returns its dynamic SDF asset.</summary>
        private static TMP_FontAsset MakeFont(string family, params string[] styles)
        {
            if (!Directory.Exists(FontFolder)) return null;
            string[] files = Directory.GetFiles(FontFolder, "*.ttf", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(FontFolder, "*.otf", SearchOption.AllDirectories))
                .Select(p => p.Replace('\\', '/')).ToArray();
            string source = null;
            foreach (string style in styles)
            {
                source = files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f)
                    .Equals(family + "-" + style, System.StringComparison.OrdinalIgnoreCase));
                if (source != null) break;
            }
            // Variable fonts ("Inter[opsz,wght].ttf") as a last resort.
            source ??= files.FirstOrDefault(f => Path.GetFileName(f).StartsWith(family, System.StringComparison.OrdinalIgnoreCase));
            if (source == null) return null;

            var font = AssetDatabase.LoadAssetAtPath<Font>(source);
            if (font == null) return null;
            string name = Path.GetFileNameWithoutExtension(source) + " SDF";
            string path = $"{OutputFolder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            ArtRender.EnsureFolder(OutputFolder);
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            asset.name = name;
            AssetDatabase.CreateAsset(asset, path);
            asset.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            // Glyphs the face lacks (arrows, symbols) come from the default font.
            if (TMP_Settings.defaultFontAsset != null)
                asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
