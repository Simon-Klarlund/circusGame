using UnityEngine;
using Random = System.Random;

namespace CircusGame.Audio
{
    /// <summary>
    /// The town ambience (LY-10), made in code like the other sounds: a day bed (soft wind, far-off crowd murmur, small
    /// birds), a night bed (low wind, crickets) and two one-shots (a crow, an owl). Clips are made on first use and cached.
    /// </summary>
    public static class AmbienceSounds
    {
        const float k_LoopSeconds = 8f;

        static AudioClip s_Day;
        static AudioClip s_Night;
        static AudioClip s_Crow;
        static AudioClip s_Owl;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Day = null;
            s_Night = null;
            s_Crow = null;
            s_Owl = null;
        }

        public static AudioClip DayBed => s_Day != null ? s_Day : s_Day = MakeDay();

        public static AudioClip NightBed => s_Night != null ? s_Night : s_Night = MakeNight();

        public static AudioClip Crow => s_Crow != null ? s_Crow : s_Crow = MakeCrow();

        public static AudioClip Owl => s_Owl != null ? s_Owl : s_Owl = MakeOwl();

        static float[] Wind(Random random, float seconds, float amount, float gain)
        {
            var wind = SoundSynth.Buffer(seconds);
            for (var i = 0; i < wind.Length; i++)
            {
                wind[i] = SoundSynth.Noise(random);
            }

            SoundSynth.LowPass(wind, amount);
            // Slow gusts: two sines that fit the loop length, so the loop point is silent.
            for (var i = 0; i < wind.Length; i++)
            {
                var t = (float)i / wind.Length;
                wind[i] *= gain * (0.6f + 0.25f * Mathf.Sin(2f * Mathf.PI * t * 2f) + 0.15f * Mathf.Sin(2f * Mathf.PI * t * 5f + 1f));
            }

            return wind;
        }

        static AudioClip MakeDay()
        {
            var random = new Random(701);
            var data = Wind(random, k_LoopSeconds + 0.5f, 0.04f, 3f);

            // Crowd murmur: band-limited noise that swells now and then.
            var murmur = SoundSynth.Buffer(k_LoopSeconds + 0.5f);
            for (var i = 0; i < murmur.Length; i++)
            {
                murmur[i] = SoundSynth.Noise(random);
            }

            SoundSynth.LowPass(murmur, 0.1f);
            SoundSynth.HighPass(murmur, 0.9f);
            for (var i = 0; i < murmur.Length; i++)
            {
                var t = (float)i / murmur.Length;
                data[i] += murmur[i] * 1.6f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t * 3f));
            }

            // A few small birds: quick rising chirps.
            for (var b = 0; b < 7; b++)
            {
                var start = (float)(random.NextDouble() * (k_LoopSeconds - 0.6f));
                var pitch = 2800f + (float)random.NextDouble() * 1400f;
                for (var c = 0; c < 2 + b % 2; c++)
                {
                    SoundSynth.Ping(data, start + c * 0.13f, 0.09f, pitch, pitch * 1.35f, 0.05f, 4f);
                }
            }

            return SoundSynth.Make("Ambience day", SoundSynth.MakeLoopable(data, 0.5f));
        }

        static AudioClip MakeNight()
        {
            var random = new Random(702);
            var data = Wind(random, k_LoopSeconds + 0.5f, 0.025f, 2.2f);

            // Crickets: short tick trains at a high pitch, in a few overlapping groups.
            for (var group = 0; group < 3; group++)
            {
                var pitch = 4200f + group * 330f;
                var offset = (float)random.NextDouble() * 0.2f;
                for (var tick = 0; tick < (int)(k_LoopSeconds * 9f); tick++)
                {
                    var swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * tick / (k_LoopSeconds * 9f) * 2f + group);
                    SoundSynth.Ping(data, offset + tick / 9f + group * 0.03f, 0.03f, pitch, pitch, 0.012f + 0.014f * swell, 3f);
                }
            }

            return SoundSynth.Make("Ambience night", SoundSynth.MakeLoopable(data, 0.5f));
        }

        static AudioClip MakeCrow()
        {
            // Two harsh caws: a falling tone with noise on top.
            var random = new Random(703);
            var data = SoundSynth.Buffer(0.9f);
            foreach (var start in new[] { 0.05f, 0.4f })
            {
                SoundSynth.Ping(data, start, 0.25f, 720f, 480f, 0.35f, 2.5f);
                SoundSynth.Ping(data, start, 0.25f, 1440f, 960f, 0.15f, 3f);
                SoundSynth.Burst(data, random, start, 0.25f, 0.12f);
            }

            SoundSynth.LowPass(data, 0.5f);
            return SoundSynth.Make("Crow", data);
        }

        static AudioClip MakeOwl()
        {
            // "hoo, hoo-hoo": soft low tones with a slight dip.
            var data = SoundSynth.Buffer(1.6f);
            SoundSynth.Ping(data, 0.1f, 0.35f, 420f, 380f, 0.4f, 1.8f);
            SoundSynth.Ping(data, 0.7f, 0.25f, 440f, 380f, 0.4f, 1.8f);
            SoundSynth.Ping(data, 1.05f, 0.4f, 400f, 340f, 0.4f, 1.6f);
            return SoundSynth.Make("Owl", data);
        }
    }
}
