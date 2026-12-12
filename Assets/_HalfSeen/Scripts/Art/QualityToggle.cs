using HalfSeen.Core;
using HalfSeen.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HalfSeen.Art
{
    /// <summary>
    /// F10 switches between the "High" and "Laptop" render presets. The choice is remembered
    /// between runs and shown in a corner for a moment after each switch.
    /// </summary>
    public class QualityToggle : MonoBehaviour
    {
        private const string PrefKey = "HalfSeen.QualityLaptop";
        private const float LabelSeconds = 2f;
        private const int CanvasOrder = 95;
        private static readonly Vector2 LabelSize = new Vector2(360f, 64f);
        private static readonly Vector2 LabelOffset = new Vector2(24f, 24f);

        private RenderPresets presets;
        private bool laptop;
        private GameObject labelRoot;
        private TextMeshProUGUI label;
        private float hideAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var presets = Resources.Load<RenderPresets>(RenderPresets.ResourceName);
            if (presets == null || presets.High == null || presets.Laptop == null) return;
            var go = new GameObject("QualityToggle");
            DontDestroyOnLoad(go);
            go.AddComponent<QualityToggle>().presets = presets;
        }

        private void Start()
        {
            BuildLabel();
            laptop = PlayerPrefs.GetInt(PrefKey, 0) == 1;
            Apply(false);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyBloom();

        private void Update()
        {
            if (labelRoot.activeSelf && Time.unscaledTime >= hideAt) labelRoot.SetActive(false);
            if (Keyboard.current == null || !Keyboard.current.f10Key.wasPressedThisFrame) return;
            laptop = !laptop;
            PlayerPrefs.SetInt(PrefKey, laptop ? 1 : 0);
            PlayerPrefs.Save();
            Apply(true);
        }

        private void Apply(bool show)
        {
            QualitySettings.renderPipeline = laptop ? presets.Laptop : presets.High;
            ApplyBloom();
            Debug.Log("[HALF-SEEN] Render preset " + (laptop ? "Laptop" : "High"));
            if (!show) return;
            label.text = UIText.QualityPreset(laptop);
            labelRoot.SetActive(true);
            hideAt = Time.unscaledTime + LabelSeconds;
        }

        /// <summary>Laptop renders bloom at quarter resolution instead of half.</summary>
        private void ApplyBloom()
        {
            foreach (Volume volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!volume.isGlobal || volume.sharedProfile == null) continue;
                if (volume.profile.TryGet(out Bloom bloom))
                    bloom.downscale.Override(laptop ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);
            }
        }

        // A bare canvas without an EventSystem: this object outlives every scene.
        private void BuildLabel()
        {
            var go = new GameObject("QualityCanvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image card = UiFactory.Card(go.transform, "QualityCard", Vector2.zero, LabelOffset, LabelSize, UiFactory.Surface);
            label = UiFactory.Label(card.transform, string.Empty, UiFactory.SmallSize, new Vector2(0.5f, 0.5f),
                Vector2.zero, LabelSize, UiFactory.Accent);
            labelRoot = card.gameObject;
            labelRoot.SetActive(false);
        }
    }
}
