using HalfSeen.Cipher;
using UnityEngine;

namespace HalfSeen.Art
{
    /// <summary>
    /// Rotating red beacons in the corridor and vault. They only read CodePanel.AlarmActive: while a
    /// wrong-code alarm runs, the spot lights turn on and spin and the domes glow; otherwise they are dark.
    /// </summary>
    public class AlarmBeacons : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Transform[] pivots;
        [SerializeField] private Light[] lights;
        [SerializeField] private Renderer[] domes;
        [SerializeField] private float degreesPerSecond = 300f;
        [SerializeField] private float lightIntensity = 6f;
        [SerializeField] private Color glow = new Color(6f, 0.25f, 0.15f);
        [SerializeField] private Color idle = new Color(0.25f, 0.01f, 0.01f);

        private MaterialPropertyBlock block;
        private bool shown;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            Show(false);
        }

        private void Update()
        {
            CodePanel panel = CodePanel.Instance;
            bool on = panel != null && panel.AlarmActive;
            if (on != shown) Show(on);
            if (!on) return;
            float step = degreesPerSecond * Time.deltaTime;
            foreach (Transform pivot in pivots) pivot.Rotate(0f, step, 0f, Space.World);
        }

        private void Show(bool on)
        {
            shown = on;
            foreach (Light light in lights)
            {
                light.enabled = on;
                light.intensity = lightIntensity;
            }
            block.SetColor(EmissionColor, on ? glow : idle);
            foreach (Renderer dome in domes) dome.SetPropertyBlock(block);
        }
    }
}
