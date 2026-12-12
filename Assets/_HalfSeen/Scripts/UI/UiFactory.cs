using HalfSeen.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>
    /// Builds the game's UI from code in one consistent style: dark rounded cards, gold accent,
    /// role colours. Sprites are generated at runtime, so no UI assets are needed.
    /// </summary>
    public static class UiFactory
    {
        // ---------- Palette ----------
        public static readonly Color Background = new Color(0.035f, 0.04f, 0.06f, 1f);
        public static readonly Color BackgroundTop = new Color(0.08f, 0.1f, 0.16f, 1f);
        public static readonly Color Surface = new Color(0.075f, 0.09f, 0.125f, 0.94f);
        public static readonly Color SurfaceRaised = new Color(0.13f, 0.155f, 0.21f, 1f);
        public static readonly Color SurfaceHover = new Color(0.19f, 0.225f, 0.3f, 1f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color Text = new Color(0.93f, 0.94f, 0.97f, 1f);
        public static readonly Color TextMuted = new Color(0.6f, 0.64f, 0.72f, 1f);
        public static readonly Color TextDark = new Color(0.06f, 0.06f, 0.08f, 1f);
        public static readonly Color Accent = new Color(1f, 0.78f, 0.25f, 1f);
        public static readonly Color AccentHover = new Color(1f, 0.86f, 0.45f, 1f);
        public static readonly Color Danger = new Color(1f, 0.27f, 0.22f, 1f);
        public static readonly Color Warning = new Color(1f, 0.6f, 0.2f, 1f);
        public static readonly Color Info = new Color(0.35f, 0.95f, 1f, 1f);
        public static readonly Color Disabled = new Color(0.2f, 0.22f, 0.26f, 1f);

        // ---------- Sizes ----------
        public const float Radius = 14f;
        public const float TitleSize = 150f;
        public const float HeadingSize = 54f;
        public const float BodySize = 30f;
        public const float SmallSize = 24f;
        public const float ButtonTextSize = 30f;
        public const float HeadingSpacing = 12f;

        private const int SpriteSize = 64;
        private const int SpriteRadius = 20;
        private static Sprite rounded;
        private static Sprite circle;
        private static Sprite gradient;

        public static Color RoleColor(RoleType role)
        {
            switch (role)
            {
                case RoleType.Prism: return new Color(1f, 0.3f, 0.33f);
                case RoleType.Cipher: return new Color(0.35f, 0.6f, 1f);
                case RoleType.Atlas: return new Color(1f, 0.8f, 0.25f);
                default: return Text;
            }
        }

        public static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // ---------- Canvas and containers ----------

        /// <summary>A screen canvas parented to its owner, so it lives and dies with the owner's scene.</summary>
        public static RectTransform CreateCanvas(Component owner, string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(owner.transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
                    .transform.SetParent(owner.transform, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Full-screen container. Use a clear colour for an invisible group.</summary>
        public static RectTransform Panel(Transform parent, string name, Color color)
        {
            RectTransform rect = NewRect(parent, name);
            Stretch(rect);
            if (color.a > 0f)
            {
                var image = rect.gameObject.AddComponent<Image>();
                image.color = color;
            }
            return rect;
        }

        /// <summary>Full-screen dark vertical gradient.</summary>
        public static RectTransform GradientBackground(Transform parent)
        {
            RectTransform rect = Panel(parent, "Background", Color.clear);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = GradientSprite();
            image.raycastTarget = true; // blocks clicks to anything behind it
            return rect;
        }

        /// <summary>A rounded rectangle at a point of its parent (anchor in 0-1, pivot = anchor).</summary>
        public static Image Card(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = NewRect(parent, name);
            Place(rect, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = SpriteRadius / Radius;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A plain rectangle (no rounding) at a point of its parent.</summary>
        public static Image Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = NewRect(parent, name);
            Place(rect, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Dot(Transform parent, string name, Vector2 anchor, Vector2 position, float diameter, Color color)
        {
            Image dot = Rect(parent, name, anchor, position, new Vector2(diameter, diameter), color);
            dot.sprite = CircleSprite();
            return dot;
        }

        // ---------- Text ----------

        /// <summary>Centred text in a box at the centre of its parent.</summary>
        public static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 position, Vector2 area)
            => Label(parent, text, size, new Vector2(0.5f, 0.5f), position, area, Text);

        public static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 anchor, Vector2 position,
            Vector2 area, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            RectTransform rect = NewRect(parent, "Label");
            Place(rect, anchor, position, area);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        /// <summary>Small spaced capitals, used for section titles.</summary>
        public static TextMeshProUGUI Caption(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 area,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI label = Label(parent, text, SmallSize, anchor, position, area, TextMuted, alignment);
            label.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            label.characterSpacing = HeadingSpacing;
            return label;
        }

        // ---------- Controls ----------

        public static Button Button(Transform parent, string text, Vector2 position, Vector2 area, UnityAction onClick)
            => Button(parent, text, new Vector2(0.5f, 0.5f), position, area, onClick, false);

        /// <summary>Rounded button. Primary = gold with dark text; otherwise dark with light text.</summary>
        public static Button Button(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 area,
            UnityAction onClick, bool primary)
        {
            Image image = Card(parent, "Button " + text, anchor, position, area, Color.white);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = primary ? Accent : SurfaceRaised;
            colors.highlightedColor = primary ? AccentHover : SurfaceHover;
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = primary ? new Color(0.85f, 0.64f, 0.18f) : SurfaceRaised * 0.8f;
            colors.disabledColor = Disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            TextMeshProUGUI label = Label(image.transform, text, ButtonTextSize, Vector2.zero, area);
            label.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            label.characterSpacing = 6f;
            label.color = primary ? TextDark : Text;
            return button;
        }

        public static TMP_InputField Input(Transform parent, string placeholder, Vector2 anchor, Vector2 position, Vector2 area)
        {
            GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, anchor, position, area);

            var background = go.GetComponent<Image>();
            background.sprite = RoundedSprite();
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = SpriteRadius / Radius;
            background.color = Color.white;

            var field = go.GetComponent<TMP_InputField>();
            ColorBlock colors = field.colors;
            colors.normalColor = new Color(0.04f, 0.05f, 0.07f, 1f);
            colors.highlightedColor = new Color(0.07f, 0.085f, 0.115f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = colors.highlightedColor;
            field.colors = colors;
            field.pointSize = BodySize;
            field.caretColor = Accent;
            field.selectionColor = WithAlpha(Accent, 0.35f);
            field.textViewport.offsetMin = new Vector2(20f, 8f);
            field.textViewport.offsetMax = new Vector2(-20f, -8f);

            var placeholderText = (TMP_Text)field.placeholder;
            placeholderText.text = placeholder;
            placeholderText.color = WithAlpha(TextMuted, 0.6f);
            placeholderText.fontStyle = FontStyles.Normal;
            placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
            field.textComponent.color = Text;
            field.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            return field;
        }

        /// <summary>A horizontal bar; set the fill with SetBar.</summary>
        public static Image Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            Image track = Card(parent, name, anchor, position, size, new Color(1f, 1f, 1f, 0.1f));
            track.pixelsPerUnitMultiplier = SpriteRadius / (size.y * 0.5f);
            Image bar = Card(track.transform, "Fill", new Vector2(0f, 0.5f), Vector2.zero, size, fill);
            bar.pixelsPerUnitMultiplier = track.pixelsPerUnitMultiplier;
            return bar;
        }

        /// <summary>Sets a bar made by Bar to a fraction (0-1) of its track.</summary>
        public static void SetBar(Image bar, float fraction)
        {
            var track = (RectTransform)bar.transform.parent;
            float width = track.rect.width * Mathf.Clamp01(fraction);
            bar.rectTransform.sizeDelta = new Vector2(width, track.rect.height);
            bar.enabled = width > 1f;
        }

        /// <summary>A small rounded key cap, e.g. "E".</summary>
        public static TextMeshProUGUI KeyCap(Transform parent, string key, Vector2 anchor, Vector2 position, float size)
        {
            Image cap = Card(parent, "Key " + key, anchor, position, new Vector2(size, size), Text);
            TextMeshProUGUI label = Label(cap.transform, key, size * 0.55f, Vector2.zero, new Vector2(size, size));
            label.color = TextDark;
            label.fontStyle = FontStyles.Bold;
            return label;
        }

        // ---------- Layout helpers ----------

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        // ---------- Generated sprites ----------

        private static Sprite RoundedSprite()
        {
            if (rounded != null) return rounded;
            Texture2D texture = NewTexture(SpriteSize, SpriteSize);
            var pixels = new Color32[SpriteSize * SpriteSize];
            for (int y = 0; y < SpriteSize; y++)
            for (int x = 0; x < SpriteSize; x++)
            {
                // Distance outside the inner rectangle, antialiased over one pixel.
                float dx = Mathf.Max(SpriteRadius - (x + 0.5f), (x + 0.5f) - (SpriteSize - SpriteRadius), 0f);
                float dy = Mathf.Max(SpriteRadius - (y + 0.5f), (y + 0.5f) - (SpriteSize - SpriteRadius), 0f);
                float alpha = Mathf.Clamp01(SpriteRadius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                pixels[y * SpriteSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            var border = new Vector4(SpriteRadius, SpriteRadius, SpriteRadius, SpriteRadius);
            rounded = Sprite.Create(texture, new UnityEngine.Rect(0, 0, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, border);
            return rounded;
        }

        private static Sprite CircleSprite()
        {
            if (circle != null) return circle;
            Texture2D texture = NewTexture(SpriteSize, SpriteSize);
            var pixels = new Color32[SpriteSize * SpriteSize];
            float r = SpriteSize * 0.5f;
            for (int y = 0; y < SpriteSize; y++)
            for (int x = 0; x < SpriteSize; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                pixels[y * SpriteSize + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d) * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            circle = Sprite.Create(texture, new UnityEngine.Rect(0, 0, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f));
            return circle;
        }

        private static Sprite GradientSprite()
        {
            if (gradient != null) return gradient;
            const int height = 256;
            Texture2D texture = NewTexture(1, height);
            for (int y = 0; y < height; y++)
                texture.SetPixel(0, y, Color.Lerp(Background, BackgroundTop, Mathf.SmoothStep(0f, 1f, y / (height - 1f))));
            texture.Apply();
            gradient = Sprite.Create(texture, new UnityEngine.Rect(0, 0, 1, height), new Vector2(0.5f, 0.5f));
            return gradient;
        }

        private static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
        }
    }
}
