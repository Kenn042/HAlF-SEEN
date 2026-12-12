using UnityEngine;

namespace HalfSeen.Art
{
    /// <summary>
    /// A tired fluorescent tube: mostly steady, now and then a short burst of flickers.
    /// Purely visual and local to each machine.
    /// </summary>
    public class LightFlicker : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Light tubeLight;
        [SerializeField] private Renderer tube;
        [SerializeField] private Color emission = new Color(2.4f, 3f, 3.6f);
        [SerializeField] private float minPause = 2.5f;
        [SerializeField] private float maxPause = 7f;
        [SerializeField] private int minFlickers = 2;
        [SerializeField] private int maxFlickers = 6;
        [SerializeField] private float flickerSeconds = 0.06f;
        [SerializeField] private float dimLevel = 0.15f;

        private MaterialPropertyBlock block;
        private float baseIntensity;
        private float nextBurst;
        private int flickersLeft;
        private float nextToggle;
        private bool dim;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            baseIntensity = tubeLight != null ? tubeLight.intensity : 1f;
            nextBurst = Time.time + Random.Range(minPause, maxPause);
        }

        private void Update()
        {
            if (flickersLeft == 0)
            {
                if (Time.time < nextBurst) return;
                flickersLeft = Random.Range(minFlickers, maxFlickers + 1) * 2;
                nextToggle = Time.time;
            }
            if (Time.time < nextToggle) return;

            dim = !dim;
            Apply(dim ? Random.Range(0f, dimLevel) : 1f);
            nextToggle = Time.time + flickerSeconds * Random.Range(0.5f, 2f);
            if (--flickersLeft > 0) return;
            dim = false;
            Apply(1f);
            nextBurst = Time.time + Random.Range(minPause, maxPause);
        }

        private void Apply(float level)
        {
            if (tubeLight != null) tubeLight.intensity = baseIntensity * level;
            if (tube == null) return;
            tube.GetPropertyBlock(block);
            block.SetColor(EmissionColor, emission * level);
            tube.SetPropertyBlock(block);
        }
    }
}
