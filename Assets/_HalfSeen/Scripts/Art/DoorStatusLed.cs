using HalfSeen.Cipher;
using UnityEngine;

namespace HalfSeen.Art
{
    /// <summary>Status LED on the code panel: red while the vault is shut, green once it opens. Reads only.</summary>
    public class DoorStatusLed : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private CodePanel panel;
        [SerializeField] private Renderer led;
        [SerializeField] private Color locked = new Color(4f, 0.2f, 0.12f);
        [SerializeField] private Color open = new Color(0.25f, 4f, 0.6f);

        private MaterialPropertyBlock block;
        private bool? shown;

        private void Awake() => block = new MaterialPropertyBlock();

        private void Update()
        {
            if (panel == null || led == null || shown == panel.DoorOpen) return;
            shown = panel.DoorOpen;
            Color glow = panel.DoorOpen ? open : locked;
            led.GetPropertyBlock(block);
            block.SetColor(EmissionColor, glow);
            float peak = Mathf.Max(glow.r, Mathf.Max(glow.g, glow.b));
            block.SetColor(BaseColor, glow / peak);
            led.SetPropertyBlock(block);
        }
    }
}
