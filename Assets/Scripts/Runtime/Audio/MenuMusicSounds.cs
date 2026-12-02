using System;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// The main menu's "dusty gramophone waltz" (ST-3, POL-5): the show's circus-organ waltz played through a worn horn,
    /// heavily low-passed with a slow warble and a bed of crackle and pops. Made in code from the show score, cached, and
    /// loopable.
    /// </summary>
    public static class MenuMusicSounds
    {
        static AudioClip s_Clip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Clip = null;
        }

        public static AudioClip Clip => s_Clip != null ? s_Clip : s_Clip = Make();

        static AudioClip Make()
        {
            var source = ShowMusicSounds.Base;
            var data = new float[source.samples * source.channels];
            source.GetData(data, 0);

            // Muffle it like a horn, then wobble the level slowly as a warped record would.
            SoundSynth.LowPass(data, 0.22f);
            for (var i = 0; i < data.Length; i++)
            {
                var t = (float)i / SoundSynth.Rate;
                data[i] *= 0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * 0.55f * t);
            }

            // Crackle: a faint hiss everywhere plus the occasional sharp pop.
            var random = new System.Random(1931);
            var seconds = data.Length / (float)SoundSynth.Rate;
            for (var i = 0; i < data.Length; i++)
            {
                data[i] += SoundSynth.Noise(random) * 0.012f;
            }

            for (var pop = 0; pop < (int)(seconds * 6f); pop++)
            {
                var at = (float)random.NextDouble() * (seconds - 0.05f);
                SoundSynth.Burst(data, random, at, 0.004f + (float)random.NextDouble() * 0.01f, 0.05f + (float)random.NextDouble() * 0.12f);
            }

            return SoundSynth.Make("Menu waltz", data);
        }
    }
}
