using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>Builds simple flat UI from code.</summary>
    public static class UiFactory
    {
        public static readonly Color Background = new Color(0.06f, 0.07f, 0.1f, 1f);
        public static readonly Color ButtonColor = new Color(0.16f, 0.2f, 0.3f, 1f);
        public static readonly Color Accent = new Color(0.95f, 0.75f, 0.2f, 1f);

        public static Color RoleColor(HalfSeen.Core.RoleType role)
        {
            switch (role)
            {
                case HalfSeen.Core.RoleType.Prism: return new Color(0.95f, 0.25f, 0.25f);
                case HalfSeen.Core.RoleType.Cipher: return new Color(0.25f, 0.55f, 1f);
                case HalfSeen.Core.RoleType.Atlas: return new Color(1f, 0.82f, 0.2f);
                default: return Color.white;
            }
        }

        /// <summary>A rectangle anchored to one point of its parent (0-1 coordinates).</summary>
        public static RectTransform Anchored(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = NewRect(parent, name);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        public static RectTransform CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return (RectTransform)go.transform;
        }

        /// <summary>Full-screen container. Use a clear colour for an invisible group.</summary>
        public static RectTransform Panel(Transform parent, string name, Color color)
        {
            RectTransform rect = NewRect(parent, name);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            if (color.a > 0f) rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 position, Vector2 area)
        {
            RectTransform rect = NewRect(parent, "Label");
            Place(rect, position, area);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        public static Button Button(Transform parent, string text, Vector2 position, Vector2 area, UnityAction onClick)
        {
            RectTransform rect = NewRect(parent, "Button " + text);
            Place(rect, position, area);
            rect.gameObject.AddComponent<Image>().color = ButtonColor;
            var button = rect.gameObject.AddComponent<Button>();
            button.onClick.AddListener(onClick);
            Label(rect, text, 34f, Vector2.zero, area);
            return button;
        }

        public static TMP_InputField Input(Transform parent, string placeholder, Vector2 position, Vector2 area)
        {
            GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, position, area);

            var field = go.GetComponent<TMP_InputField>();
            field.pointSize = 30f;
            ((TMP_Text)field.placeholder).text = placeholder;
            return field;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 area)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = area;
        }
    }
}
