using UnityEngine;

namespace HalfSeen.Lasers
{
    /// <summary>Spark burst and a short zap sound at a laser hit. Visible to every role.</summary>
    [RequireComponent(typeof(ParticleSystem), typeof(AudioSource))]
    public class LaserHitFx : MonoBehaviour
    {
        private const int SparkCount = 40;
        private const int SampleRate = 44100;
        private const float ZapSeconds = 0.25f;
        private const float ZapStartHz = 1800f;
        private const float ZapEndHz = 300f;

        private static AudioClip zap;
        private ParticleSystem sparks;
        private AudioSource source;

        private void Awake()
        {
            sparks = GetComponent<ParticleSystem>();
            source = GetComponent<AudioSource>();
            if (zap == null) zap = MakeZap();
        }

        public void Play(Vector3 point)
        {
            transform.position = point;
            sparks.Emit(SparkCount);
            source.PlayOneShot(zap);
        }

        /// <summary>A falling buzz with noise, made in code so no audio asset is needed.</summary>
        private static AudioClip MakeZap()
        {
            int length = Mathf.RoundToInt(SampleRate * ZapSeconds);
            var samples = new float[length];
            var random = new System.Random(7);
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                phase += Mathf.Lerp(ZapStartHz, ZapEndHz, t) / SampleRate;
                float square = (phase % 1f) < 0.5f ? 1f : -1f;
                float noise = (float)random.NextDouble() * 2f - 1f;
                samples[i] = (square * 0.6f + noise * 0.4f) * (1f - t) * 0.5f;
            }
            AudioClip clip = AudioClip.Create("LaserZap", length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
