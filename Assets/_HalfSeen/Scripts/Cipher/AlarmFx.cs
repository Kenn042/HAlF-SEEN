using UnityEngine;

namespace HalfSeen.Cipher
{
    /// <summary>Flashing red lights and a two-tone siren after a wrong code. Local, on every machine.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AlarmFx : MonoBehaviour
    {
        private const float FlashHz = 2f;
        private const float LightIntensity = 4f;
        private const int SampleRate = 44100;
        private const float ToneSeconds = 0.4f;
        private const float LowHz = 600f;
        private const float HighHz = 900f;

        [SerializeField] private Light[] lights;

        private AudioSource source;
        private float until;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.clip = MakeSiren();
            source.loop = true;
            SetLights(0f);
        }

        public void Play(float seconds)
        {
            until = Time.time + seconds;
            if (!source.isPlaying) source.Play();
        }

        private void Update()
        {
            bool on = Time.time < until;
            if (!on && source.isPlaying) source.Stop();
            SetLights(on ? LightIntensity * (Mathf.Sin(Time.time * FlashHz * 2f * Mathf.PI) * 0.5f + 0.5f) : 0f);
        }

        private void SetLights(float intensity)
        {
            foreach (Light light in lights)
            {
                light.intensity = intensity;
                light.enabled = intensity > 0f;
            }
        }

        private static AudioClip MakeSiren()
        {
            int toneLength = Mathf.RoundToInt(SampleRate * ToneSeconds);
            var samples = new float[toneLength * 2];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                phase += (i < toneLength ? LowHz : HighHz) / SampleRate;
                samples[i] = Mathf.Sin(phase * 2f * Mathf.PI) * 0.35f;
            }
            AudioClip clip = AudioClip.Create("Siren", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
