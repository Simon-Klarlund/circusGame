using UnityEngine;
using Random = System.Random;

namespace CircusGame.Audio
{
    /// <summary>
    /// The opening splash's sounds (ST-1), made in code and cached: a match scraping and flaring up, and the first hard
    /// draw on the cigarette with the tip crackling.
    /// </summary>
    public static class SplashSounds
    {
        static AudioClip s_MatchStrike;
        static AudioClip s_FirstDraw;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_MatchStrike = s_FirstDraw = null;
        }

        public static AudioClip MatchStrike => s_MatchStrike != null ? s_MatchStrike : s_MatchStrike = MakeMatchStrike();

        public static AudioClip FirstDraw => s_FirstDraw != null ? s_FirstDraw : s_FirstDraw = MakeFirstDraw();

        static AudioClip MakeMatchStrike()
        {
            // A short rough scrape on the box, a crack as the head catches, then the soft roar of the flare dying down.
            var random = new Random(611);
            var data = SoundSynth.Buffer(0.9f);
            var scrape = SoundSynth.Buffer(0.9f);
            SoundSynth.Burst(scrape, random, 0f, 0.07f, 0.5f);
            SoundSynth.Burst(scrape, random, 0.05f, 0.09f, 0.7f);
            SoundSynth.HighPass(scrape, 0.75f);

            var flare = SoundSynth.Buffer(0.9f);
            SoundSynth.Burst(flare, random, 0.11f, 0.75f, 0.9f);
            SoundSynth.LowPass(flare, 0.08f);

            for (var i = 0; i < data.Length; i++)
            {
                data[i] = scrape[i] + flare[i] * 2.2f;
            }

            SoundSynth.Ping(data, 0.11f, 0.03f, 2600f, 1800f, 0.3f, 6f);
            return SoundSynth.Make("Splash match", data);
        }

        static AudioClip MakeFirstDraw()
        {
            // Breath in through the filter with a handful of crackles from the tip, louder in the middle of the draw.
            var random = new Random(612);
            var data = SoundSynth.Buffer(1.1f);
            var breath = SoundSynth.Buffer(1.1f);
            for (var i = 0; i < breath.Length; i++)
            {
                breath[i] = SoundSynth.Noise(random) * 0.18f;
            }

            SoundSynth.LowPass(breath, 0.18f);
            SoundSynth.Swell(breath, 0f, 1.1f);
            for (var i = 0; i < data.Length; i++)
            {
                data[i] = breath[i];
            }

            for (var c = 0; c < 22; c++)
            {
                var at = 0.1f + (float)random.NextDouble() * 0.85f;
                SoundSynth.Burst(data, random, at, 0.006f + (float)random.NextDouble() * 0.01f, 0.35f + (float)random.NextDouble() * 0.3f);
            }

            return SoundSynth.Make("Splash first draw", data);
        }
    }
}
