using TMPro;
using UnityEngine;

namespace HalfSeen.UI
{
    /// <summary>The two UI typefaces: a display face for titles and signs, a sans face for everything else.</summary>
    [CreateAssetMenu(menuName = "HALF-SEEN/UI Font Set")]
    public class UiFontSet : ScriptableObject
    {
        [Tooltip("Titles, headings, bank signs (Cinzel). Empty = TextMeshPro default.")]
        public TMP_FontAsset title;
        [Tooltip("HUD, buttons, body text (Inter). Empty = TextMeshPro default.")]
        public TMP_FontAsset body;
    }

    /// <summary>Loads Resources/UiFontSet once. Missing fonts fall back to the TextMeshPro default.</summary>
    public static class UiFonts
    {
        public const string ResourceName = "UiFontSet";
        private static UiFontSet set;
        private static bool loaded;

        public static TMP_FontAsset Title => Set != null ? Set.title : null;
        public static TMP_FontAsset Body => Set != null ? Set.body : null;

        private static UiFontSet Set
        {
            get
            {
                if (!loaded)
                {
                    set = Resources.Load<UiFontSet>(ResourceName);
                    loaded = true;
                }
                return set;
            }
        }

        /// <summary>Applies the title or body face to a text, if that face exists.</summary>
        public static void Apply(TMP_Text text, bool title)
        {
            TMP_FontAsset font = title ? Title : Body;
            if (font != null) text.font = font;
        }
    }
}
