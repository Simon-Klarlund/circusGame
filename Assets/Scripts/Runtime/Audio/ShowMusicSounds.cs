using System;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// The show's circus organ, made in code and cached: two looping clips of the same waltz (<see cref="ShowMusicScore"/>).
    /// <see cref="Base"/> is the oom-pah-pah with the melody; <see cref="Bright"/> is the melody an octave up with a
    /// brighter tone, which fades in when the crowd is hot. Both have exactly the same length, so they stay in step.
    /// Every note is two slightly detuned voices with a few soft harmonics, and the result is low-passed to stay warm.
    /// </summary>
    public static class ShowMusicSounds
    {
        static AudioClip s_Base;
        static AudioClip s_Bright;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Base = s_Bright = null;
        }

        public static AudioClip Base => s_Base != null ? s_Base : s_Base = MakeBase();

        public static AudioClip Bright => s_Bright != null ? s_Bright : s_Bright = MakeBright();

        static float[] LoopBuffer()
        {
            return new float[(int)Math.Round(ShowMusicScore.LoopSeconds * SoundSynth.Rate)];
        }

        static AudioClip MakeBase()
        {
            var data = LoopBuffer();
            var beat = ShowMusicScore.BeatSeconds(AudioTuning.MusicBaseBpm);
            for (var bar = 0; bar < ShowMusicScore.Bars; bar++)
            {
                var barStart = bar * ShowMusicScore.BeatsPerBar * beat;
                AddNote(data, barStart, beat * 0.9f, ShowMusicScore.MidiToFrequency(ShowMusicScore.BassNote(bar)), 0.5f, 3, 0.0015f);
                foreach (var note in ShowMusicScore.ChordNotes(bar))
                {
                    for (var b = 1; b < ShowMusicScore.BeatsPerBar; b++)
                    {
                        AddNote(data, barStart + b * beat, beat * 0.55f, ShowMusicScore.MidiToFrequency(note), 0.12f, 3, 0.003f);
                    }
                }
            }

            for (var b = 0; b < ShowMusicScore.TotalBeats; b++)
            {
                AddNote(data, b * beat, beat * 0.85f, ShowMusicScore.MidiToFrequency(ShowMusicScore.MelodyNote(b)), 0.3f, 4, 0.004f);
            }

            SoundSynth.LowPass(data, 0.45f);
            return Finish("Show music", data, 0.8f);
        }

        static AudioClip MakeBright()
        {
            var data = LoopBuffer();
            var beat = ShowMusicScore.BeatSeconds(AudioTuning.MusicBaseBpm);
            for (var b = 0; b < ShowMusicScore.TotalBeats; b++)
            {
                AddNote(data, b * beat, beat * 0.5f, ShowMusicScore.MidiToFrequency(ShowMusicScore.MelodyNote(b) + 12), 0.25f, 5, 0.005f);
            }

            SoundSynth.LowPass(data, 0.55f);
            return Finish("Show music bright", data, 0.6f);
        }

        /// <summary>Scales the buffer so its peak is <paramref name="peakLevel"/> (under clipping) and wraps it as a clip.</summary>
        static AudioClip Finish(string name, float[] data, float peakLevel)
        {
            var peak = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }

            var scale = peak > 0f ? peakLevel / peak : 1f;
            for (var i = 0; i < data.Length; i++)
            {
                data[i] *= scale;
            }

            var clip = AudioClip.Create(name, data.Length, 1, SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Adds one organ note: a soft attack, a gentle fall and a short release, two voices detuned by
        /// <paramref name="detune"/> (a share of the pitch) and the first <paramref name="harmonics"/> harmonics.
        /// A note that runs past the end wraps round to the start, so the loop has no gap.
        /// </summary>
        static void AddNote(float[] data, float startSeconds, float lengthSeconds, float frequency, float volume, int harmonics, float detune)
        {
            var start = (int)(startSeconds * SoundSynth.Rate);
            var length = (int)(lengthSeconds * SoundSynth.Rate);
            var attack = Math.Max(1, (int)(0.012f * SoundSynth.Rate));
            var release = Math.Max(1, (int)(0.05f * SoundSynth.Rate));
            for (var i = 0; i < length; i++)
            {
                var envelope = Mathf.Min(1f, (float)i / attack) * Mathf.Min(1f, (float)(length - i) / release)
                    * (1f - 0.35f * i / length);
                var sample = 0f;
                for (var h = 1; h <= harmonics; h++)
                {
                    var weight = 1f / (h * h * 0.6f + 0.4f);
                    var phase = 2f * Mathf.PI * frequency * h * i / SoundSynth.Rate;
                    sample += weight * (Mathf.Sin(phase) + Mathf.Sin(phase * (1f + detune))) * 0.5f;
                }

                data[(start + i) % data.Length] += sample * volume * envelope;
            }
        }
    }
}
