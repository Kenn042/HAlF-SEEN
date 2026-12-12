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
        // ---------- Palette (design pass D8: navy, brass, off-white) ----------
        public static readonly Color Background = Hex(0x0E1420);
        public static readonly Color BackgroundTop = Hex(0x1A2436);
        public static readonly Color Surface = WithAlpha(Hex(0x131B2B), 0.94f);
        public static readonly Color SurfaceRaised = Hex(0x1E2940);
        public static readonly Color SurfaceHover = Hex(0x2A3854);
        public static readonly Color Line = WithAlpha(Hex(0xC9A45C), 0.28f);
        public static readonly Color Text = Hex(0xEDE8DF);
        public static readonly Color TextMuted = Hex(0x9C9A94);
        public static readonly Color TextDark = Hex(0x0E1420);
        public static readonly Color Accent = Hex(0xC9A45C);
        public static readonly Color AccentHover = Hex(0xDDBC78);
        public static readonly Color AccentPressed = Hex(0xA8864A);
        public static readonly Color Frame = WithAlpha(Hex(0xC9A45C), 0.45f);
        public static readonly Color Danger = Hex(0xE5484D);
        public static readonly Color Warning = Hex(0xF0913A);
        public static readonly Color Info = Hex(0x5FD3E6);
        public static readonly Color Disabled = Hex(0x2A2F3A);

        /// <summary>A colour from 0xRRGGBB.</summary>
        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        // ---------- Sizes ----------
        public const float Radius = 14f;
        public const float TitleSize = 150f;
        public const float HeadingSize = 54f;
        public const float BodySize = 30f;
        public const float SmallSize = 26f;
        public const float ButtonTextSize = 30f;
        public const float HeadingSpacing = 12f;

        private const int SpriteSize = 64;
        private const int SpriteRadius = 20;
        private const int FrameThickness = 3;
        private static Sprite rounded;
        private static Sprite frame;
        private static Sprite scrim;
        private static Sprite circle;
        private static Sprite gradient;

        public static Color RoleColor(RoleType role)
        {
            switch (role)
            {
                case RoleType.Prism: return Hex(0xE5484D);
                case RoleType.Cipher: return Hex(0x3E8BFF);
                case RoleType.Atlas: return Hex(0xF5C842);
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
            if (color == Surface) AddFrame(image);
            return image;
        }

        /// <summary>A thin brass outline that follows a card's rounded edge.</summary>
        public static Image AddFrame(Image card)
        {
            RectTransform rect = NewRect(card.transform, "Frame");
            Stretch(rect);
            var line = rect.gameObject.AddComponent<Image>();
            line.sprite = FrameSprite();
            line.type = Image.Type.Sliced;
            line.pixelsPerUnitMultiplier = card.pixelsPerUnitMultiplier;
            line.color = Frame;
            line.raycastTarget = false;
            return line;
        }

        /// <summary>
        /// A see-through backdrop for screens drawn over the 3D title scene: dark on the left where the
        /// pitch text sits, lighter in the middle so the bank hall shows.
        /// </summary>
        public static RectTransform Scrim(Transform parent)
        {
            RectTransform rect = Panel(parent, "Scrim", Color.clear);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = ScrimSprite();
            image.raycastTarget = true;
            return rect;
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
            UiFonts.Apply(label, size >= HeadingSize);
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
            colors.pressedColor = primary ? AccentPressed : SurfaceRaised * 0.8f;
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
            UiFonts.Apply(field.textComponent, false);
            UiFonts.Apply(placeholderText, false);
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

        private static Sprite FrameSprite()
        {
            if (frame != null) return frame;
            Texture2D texture = NewTexture(SpriteSize, SpriteSize);
            var pixels = new Color32[SpriteSize * SpriteSize];
            for (int y = 0; y < SpriteSize; y++)
            for (int x = 0; x < SpriteSize; x++)
            {
                float dx = Mathf.Max(SpriteRadius - (x + 0.5f), (x + 0.5f) - (SpriteSize - SpriteRadius), 0f);
                float dy = Mathf.Max(SpriteRadius - (y + 0.5f), (y + 0.5f) - (SpriteSize - SpriteRadius), 0f);
                float outside = Mathf.Sqrt(dx * dx + dy * dy) - SpriteRadius; // < 0 inside the rounded edge
                // A band FrameThickness wide just inside the edge, antialiased on both sides.
                float alpha = Mathf.Clamp01(0.5f - outside) * Mathf.Clamp01(outside + FrameThickness + 0.5f);
                pixels[y * SpriteSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            var border = new Vector4(SpriteRadius, SpriteRadius, SpriteRadius, SpriteRadius);
            frame = Sprite.Create(texture, new UnityEngine.Rect(0, 0, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, border);
            return frame;
        }

        private static Sprite ScrimSprite()
        {
            if (scrim != null) return scrim;
            const int width = 256;
            Texture2D texture = NewTexture(width, 1);
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                // Dark behind the pitch (left), clearer over the hall (centre), a little darker behind the play card.
                float alpha;
                if (t < 0.42f) alpha = Mathf.Lerp(0.94f, 0.86f, t / 0.42f);
                else if (t < 0.6f) alpha = Mathf.Lerp(0.86f, 0.36f, Mathf.SmoothStep(0f, 1f, (t - 0.42f) / 0.18f));
                else alpha = Mathf.Lerp(0.36f, 0.62f, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f));
                texture.SetPixel(x, 0, WithAlpha(Background, alpha));
            }
            texture.Apply();
            scrim = Sprite.Create(texture, new UnityEngine.Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
            return scrim;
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
