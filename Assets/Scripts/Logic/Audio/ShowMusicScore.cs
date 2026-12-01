using System;
using CircusGame.Show;

namespace CircusGame.Audio
{
    /// <summary>
    /// The score and the maths for the show's circus organ (#99), without any engine types so it can be tested: an
    /// eight-bar waltz in C major (oom-pah-pah), the notes of each bar, how tempo and the bright layer follow the crowd's
    /// hype, and how the music fades in and out. The runtime <c>ShowMusic</c> turns this into sound.
    /// </summary>
    public static class ShowMusicScore
    {
        public const int BeatsPerBar = 3;
        public const int Bars = 8;
        public const int TotalBeats = BeatsPerBar * Bars;

        // Bass note (MIDI) and chord (MIDI, played on beats 2 and 3) of each bar: C | F | C | G | C | F | G | C.
        static readonly int[] s_Bass = { 36, 41, 36, 43, 36, 41, 43, 36 };

        static readonly int[][] s_Chords =
        {
            new[] { 60, 64, 67 },
            new[] { 57, 60, 65 },
            new[] { 60, 64, 67 },
            new[] { 59, 62, 67 },
            new[] { 60, 64, 67 },
            new[] { 57, 60, 65 },
            new[] { 59, 62, 67 },
            new[] { 60, 64, 67 },
        };

        // One melody note (MIDI) per beat, from a fixed table. Every note belongs to the chord of its bar.
        static readonly int[] s_Melody =
        {
            76, 72, 76,
            77, 72, 69,
            72, 76, 79,
            74, 71, 67,
            76, 72, 76,
            77, 81, 77,
            74, 71, 74,
            72, 67, 72,
        };

        /// <summary>Length of the loop in seconds at the base tempo.</summary>
        public static float LoopSeconds => TotalBeats * BeatSeconds(AudioTuning.MusicBaseBpm);

        public static float BeatSeconds(float bpm) => 60f / Math.Max(1f, bpm);

        public static float MidiToFrequency(int midi) => 440f * (float)Math.Pow(2.0, (midi - 69) / 12.0);

        /// <summary>The bass note of a bar (wraps around the loop).</summary>
        public static int BassNote(int bar) => s_Bass[Wrap(bar, Bars)];

        /// <summary>The three notes of the chord of a bar (wraps around the loop). Do not change the returned array.</summary>
        public static int[] ChordNotes(int bar) => s_Chords[Wrap(bar, Bars)];

        /// <summary>The melody note of a beat counted from the start of the loop (wraps around the loop).</summary>
        public static int MelodyNote(int beat) => s_Melody[Wrap(beat, TotalBeats)];

        /// <summary>Playback speed of the music for a hype value: a little slower in a cold house, a little quicker in a hot one.</summary>
        public static float TempoScale(float hype)
        {
            return AudioTuning.MusicTempoMin + (AudioTuning.MusicTempoMax - AudioTuning.MusicTempoMin) * Hype01(hype);
        }

        /// <summary>Volume of the bright upper layer from 0 to 1: silent until the crowd warms up, full at top hype.</summary>
        public static float BrightLayer(float hype)
        {
            var t = (Hype01(hype) - AudioTuning.MusicBrightStart) / (1f - AudioTuning.MusicBrightStart);
            return Clamp01(t);
        }

        /// <summary>The music plays during the entrance, the act and the finale, not in the lobby, prep room or result board.</summary>
        public static bool PlaysIn(ShowPhase phase)
        {
            return phase == ShowPhase.Entre || phase == ShowPhase.Act || phase == ShowPhase.Finale;
        }

        /// <summary>Moves the fade level (0 to 1) towards its target at the fade-in or fade-out speed.</summary>
        public static float FadeStep(float level, bool playing, float deltaTime)
        {
            var seconds = playing ? AudioTuning.MusicFadeInSeconds : AudioTuning.MusicFadeOutSeconds;
            var step = deltaTime / Math.Max(0.0001f, seconds);
            return playing ? Math.Min(1f, level + step) : Math.Max(0f, level - step);
        }

        static float Hype01(float hype) => Clamp01(hype / 100f);

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        static int Wrap(int value, int length) => ((value % length) + length) % length;
    }
}
