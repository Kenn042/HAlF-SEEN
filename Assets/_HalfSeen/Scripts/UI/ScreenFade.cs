using HalfSeen.Round;
using UnityEngine;
using UnityEngine.UI;

namespace HalfSeen.UI
{
    /// <summary>Fades in from black when the scene loads and whenever the round phase changes.</summary>
    public class ScreenFade : MonoBehaviour
    {
        private const float FadeSeconds = 0.45f;

        private Image cover;
        private float startedAt;
        private RoundManager subscribed;

        private void Start()
        {
            RectTransform canvas = UiFactory.CreateCanvas(this, "FadeCanvas", 100);
            cover = UiFactory.Panel(canvas, "Fade", Color.black).GetComponent<Image>();
            cover.raycastTarget = false;
            startedAt = Time.unscaledTime;
        }

        private void Update()
        {
            if (subscribed == null && RoundManager.Instance != null)
            {
                subscribed = RoundManager.Instance;
                subscribed.PhaseChanged += Restart;
            }
            float alpha = 1f - Mathf.Clamp01((Time.unscaledTime - startedAt) / FadeSeconds);
            cover.color = new Color(0f, 0f, 0f, alpha * alpha);
            cover.enabled = alpha > 0f;
        }

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.PhaseChanged -= Restart;
        }

        private void Restart() => startedAt = Time.unscaledTime;
    }
}
