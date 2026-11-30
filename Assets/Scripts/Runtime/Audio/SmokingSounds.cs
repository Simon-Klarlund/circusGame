using UnityEngine;
using Random = System.Random;

namespace CircusGame.Audio
{
    /// <summary>
    /// The sounds of a cigarette, made in code and cached: lighter flick, the crackle of the tip while inhaling, the
    /// breath out for a smoke ring and a smoker's cough.
    /// </summary>
    public static class SmokingSounds
    {
        static AudioClip s_Lighter;
        static AudioClip s_Inhale;
        static AudioClip s_Exhale;
        static AudioClip s_Cough;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Lighter = s_Inhale = s_Exhale = s_Cough = null;
        }

        public static AudioClip Lighter => s_Lighter != null ? s_Lighter : s_Lighter = MakeLighter();

        /// <summary>A loop: breath in with the tip crackling.</summary>
        public static AudioClip InhaleLoop => s_Inhale != null ? s_Inhale : s_Inhale = MakeInhale();

        public static AudioClip Exhale => s_Exhale != null ? s_Exhale : s_Exhale = MakeExhale();

        public static AudioClip Cough => s_Cough != null ? s_Cough : s_Cough = MakeCough();

        static AudioClip MakeLighter()
        {
            // Metal wheel rasp, the spark click, then a soft whoomph of gas catching.
            var random = new Random(401);
            var data = SoundSynth.Buffer(0.55f);
            for (var i = 0; i < (int)(0.08f * SoundSynth.Rate); i++)
            {
                data[i] += SoundSynth.Noise(random) * 0.25f * (1f - (float)i / (0.08f * SoundSynth.Rate));
            }

            SoundSynth.HighPass(data, 0.6f);
            SoundSynth.Ping(data, 0.09f, 0.03f, 3200f, 2400f, 0.35f, 5f);
            SoundSynth.Ping(data, 0.1f, 0.12f, 1500f, 900f, 0.12f, 6f);
            var flame = SoundSynth.Buffer(0.55f);
            SoundSynth.Burst(flame, random, 0.12f, 0.3f, 0.5f);
            SoundSynth.LowPass(flame, 0.12f);
            for (var i = 0; i < data.Length; i++)
            {
                data[i] += flame[i] * 1.5f;
            }

            return SoundSynth.Make("Lighter", data);
        }

        static AudioClip MakeInhale()
        {
            // A breath of filtered noise with small crackles from the burning tip.
            var random = new Random(402);
            var data = SoundSynth.Buffer(1.4f);
            for (var i = 0; i < data.Length; i++)
            {
                data[i] = SoundSynth.Noise(random) * 0.5f;
            }

            SoundSynth.HighPass(data, 0.3f);
            SoundSynth.LowPass(data, 0.3f);
            SoundSynth.Gain(data, 0.6f);
            for (var c = 0; c < 28; c++)
            {
                SoundSynth.Burst(data, random, (float)random.NextDouble() * 1.35f, 0.006f + (float)random.NextDouble() * 0.01f,
                    0.2f + (float)random.NextDouble() * 0.35f);
            }

            return SoundSynth.Make("Cigarette inhale", SoundSynth.MakeLoopable(data, 0.1f));
        }

        static AudioClip MakeExhale()
        {
            var random = new Random(403);
            var data = SoundSynth.Buffer(0.9f);
            for (var i = 0; i < data.Length; i++)
            {
                data[i] = SoundSynth.Noise(random);
            }

            SoundSynth.HighPass(data, 0.35f);
            SoundSynth.LowPass(data, 0.25f);
            SoundSynth.Swell(data, 0f, 0.9f);
            SoundSynth.Gain(data, 0.55f);
            return SoundSynth.Make("Cigarette exhale", data);
        }

        static AudioClip MakeCough()
        {
            // Three barks of throat noise, each with a rough low voice under it, getting weaker.
            var random = new Random(404);
            var data = SoundSynth.Buffer(1f);
            var starts = new[] { 0f, 0.3f, 0.55f };
            var volumes = new[] { 0.7f, 0.55f, 0.4f };
            for (var c = 0; c < starts.Length; c++)
            {
                SoundSynth.Burst(data, random, starts[c], 0.16f - c * 0.02f, volumes[c]);
                SoundSynth.Ping(data, starts[c], 0.14f, 230f - c * 20f, 150f, volumes[c] * 0.5f, 5f);
            }

            SoundSynth.LowPass(data, 0.35f);
            SoundSynth.Gain(data, 1.5f);
            return SoundSynth.Make("Cough", data);
        }
    }
}
