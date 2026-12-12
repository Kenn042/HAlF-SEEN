using UnityEngine;

namespace HalfSeen.Core
{
    public enum Sound
    {
        PickUp,
        Drop,
        DoorOpen,
        Lift,
        StepLeft,
        StepRight
    }

    /// <summary>Short sounds made in code (no audio assets). 3D at a point, or 2D for everyone.</summary>
    public static class SoundFx
    {
        private const int SampleRate = 44100;
        private const float Volume = 0.6f;

        private static AudioClip[] clips;
        private static AudioSource flat;
        private static AudioSource ambience;

        public static void PlayAmbience()
        {
            if (ambience != null) return;
            var go = new GameObject("VaultAmbience");
            Object.DontDestroyOnLoad(go);
            ambience = go.AddComponent<AudioSource>();
            ambience.spatialBlend = 0f;
            ambience.clip = VaultHum();
            ambience.loop = true;
            ambience.volume = 0.23f;
            ambience.Play();
        }

        private static AudioClip VaultHum()
        {
            const int duration = 8;
            var samples = new float[SampleRate * duration];
            for (int i = 0; i < samples.Length; i++)
            {
                float phase = i * (2f * Mathf.PI / samples.Length);
                float hum = 0.10f * Mathf.Sin(phase * 400f) + 0.05f * Mathf.Sin(phase * 800f);
                float ventilation = 0.025f * Mathf.Sin(phase * 563f) * Mathf.Sin(phase * 3f);
                samples[i] = hum * (0.8f + 0.2f * Mathf.Sin(phase)) + ventilation;
            }
            return Make("VaultHum", samples);
        }

        public static void PlayAt(Sound sound, Vector3 point) => AudioSource.PlayClipAtPoint(Clip(sound), point, Volume);

        public static void Play2D(Sound sound, float volume = Volume)
        {
            if (flat == null)
            {
                var go = new GameObject("SoundFx2D");
                Object.DontDestroyOnLoad(go);
                flat = go.AddComponent<AudioSource>();
                flat.spatialBlend = 0f;
            }
            flat.PlayOneShot(Clip(sound), volume);
        }

        private static AudioClip Clip(Sound sound)
        {
            if (clips == null)
            {
                clips = new[]
                {
                    Notes("PickUp", new[] { 523f, 784f }, 0.07f),
                    Thud(),
                    Rumble(),
                    Notes("Lift", new[] { 523f, 659f, 784f, 1047f }, 0.13f),
                    Footstep("StepLeft", 41, 108f),
                    Footstep("StepRight", 83, 96f)
                };
            }
            return clips[(int)sound];
        }

        /// <summary>A quick run of soft sine notes.</summary>
        private static AudioClip Notes(string name, float[] hz, float noteSeconds)
        {
            int perNote = Mathf.RoundToInt(SampleRate * noteSeconds);
            var samples = new float[perNote * hz.Length];
            for (int n = 0; n < hz.Length; n++)
            {
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)SampleRate;
                    float envelope = Mathf.Min(1f, i / 200f) * (1f - i / (float)perNote);
                    samples[n * perNote + i] = Mathf.Sin(2f * Mathf.PI * hz[n] * t) * envelope * 0.5f;
                }
            }
            return Make(name, samples);
        }

        private static AudioClip Thud()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.22f);
            var samples = new float[length];
            var random = new System.Random(3);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float decay = Mathf.Exp(-t * 22f);
                float noise = (float)random.NextDouble() * 2f - 1f;
                samples[i] = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 60f, i / (float)length) * t) * 0.8f + noise * 0.25f) * decay;
            }
            return Make("Drop", samples);
        }

        private static AudioClip Rumble()
        {
            int length = Mathf.RoundToInt(SampleRate * 1.3f);
            var samples = new float[length];
            var random = new System.Random(5);
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float k = i / (float)length;
                phase += Mathf.Lerp(55f, 110f, k) / SampleRate;
                float envelope = Mathf.Min(1f, k * 8f) * (1f - k);
                float noise = (float)random.NextDouble() * 2f - 1f;
                samples[i] = (Mathf.Sin(2f * Mathf.PI * phase) * 0.7f + noise * 0.15f) * envelope * 0.6f;
            }
            return Make("DoorOpen", samples);
        }

        private static AudioClip Footstep(string name, int seed, float frequency)
        {
            var random = new System.Random(seed);
            var samples = new float[Mathf.RoundToInt(SampleRate * 0.18f)];
            float filteredNoise = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)SampleRate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                filteredNoise = Mathf.Lerp(filteredNoise, noise, 0.18f);
                float impact = Mathf.Sin(2f * Mathf.PI * frequency * time) * Mathf.Exp(-35f * time);
                float scuff = filteredNoise * Mathf.Exp(-22f * time);
                samples[i] = (0.65f * impact + 0.35f * scuff) * Mathf.Clamp01(time * 300f);
            }
            return Make(name, samples);
        }

        private static AudioClip Make(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
