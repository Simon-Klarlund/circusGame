using System;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// The truck radio's Romanian pop tune (AR-1), made in code and cached: a looping 4-bar groove in A minor with a
    /// kick, a hi-hat, a bouncy bass and a "manele"-style melody with the raised 7th. A band-pass makes it sound like
    /// a small car speaker. There are no audio files.
    /// </summary>
    public static class RadioSounds
    {
        const float k_Bpm = 104f;
        const int k_Bars = 4;
        const int k_BeatsPerBar = 4;

        static AudioClip s_Loop;

        // Bass roots per bar (MIDI): Am, Am, Dm, E.
        static readonly int[] s_Bass = { 45, 45, 50, 52 };

        // Melody per half beat (8 per bar), 0 = rest. Notes from A harmonic minor (G# makes the Romanian bite).
        static readonly int[] s_Melody =
        {
            69, 0, 72, 71, 69, 0, 68, 69,
            72, 0, 76, 74, 72, 0, 71, 72,
            74, 0, 77, 76, 74, 0, 72, 74,
            76, 0, 75, 76, 71, 68, 71, 0,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Loop = null;
        }

        public static AudioClip Loop => s_Loop != null ? s_Loop : s_Loop = Make();

        static float Frequency(int midi) => 440f * (float)Math.Pow(2.0, (midi - 69) / 12.0);

        static AudioClip Make()
        {
            var beat = 60f / k_Bpm;
            var data = SoundSynth.Buffer(k_Bars * k_BeatsPerBar * beat);
            var random = new System.Random(7);

            for (var bar = 0; bar < k_Bars; bar++)
            {
                var barStart = bar * k_BeatsPerBar * beat;
                var root = Frequency(s_Bass[bar]);
                for (var b = 0; b < k_BeatsPerBar; b++)
                {
                    var t = barStart + b * beat;
                    // Kick on every beat, hat on the off-beats, bass on the 1 and the "and" of 2.
                    SoundSynth.Ping(data, t, 0.14f, 120f, 45f, 0.6f, 14f);
                    SoundSynth.Burst(data, random, t + beat * 0.5f, 0.04f, 0.12f);
                    if (b == 0 || b == 2)
                    {
                        SoundSynth.Harmonic(data, t, beat * 0.8f, root, 0.3f, 3);
                    }
                    else
                    {
                        SoundSynth.Harmonic(data, t + beat * 0.5f, beat * 0.4f, root * 2f, 0.18f, 2);
                    }
                }

                for (var h = 0; h < k_BeatsPerBar * 2; h++)
                {
                    var note = s_Melody[bar * 8 + h];
                    if (note != 0)
                    {
                        SoundSynth.Harmonic(data, barStart + h * beat * 0.5f, beat * 0.45f, Frequency(note), 0.22f, 4);
                    }
                }
            }

            // Small speaker: no deep lows, no sparkle.
            SoundSynth.HighPass(data, 0.92f);
            SoundSynth.LowPass(data, 0.5f);
            return SoundSynth.Make("Truck radio", data);
        }
    }
}
