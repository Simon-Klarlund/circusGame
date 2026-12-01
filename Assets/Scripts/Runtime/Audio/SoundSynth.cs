using System;
using UnityEngine;
using Random = System.Random;

namespace CircusGame.Audio
{
    /// <summary>
    /// Small building blocks for sounds made in code: noise, tones, clicks and two filters, written into float buffers
    /// and wrapped as one-channel <see cref="AudioClip"/>s. Shared by <see cref="TruckSounds"/>,
    /// <see cref="SmokingSounds"/> and <see cref="FactorySounds"/>. Everything is deterministic (fixed seeds), so every
    /// player hears the same clips.
    /// </summary>
    static class SoundSynth
    {
        public const int Rate = 22050;

        public static float[] Buffer(float seconds) => new float[Math.Max(1, (int)(Rate * seconds))];

        public static AudioClip Make(string name, float[] data)
        {
            // Keep the loudest peak under clipping, whatever the layers added up to.
            var peak = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }

            if (peak > 0.95f)
            {
                var scale = 0.95f / peak;
                for (var i = 0; i < data.Length; i++)
                {
                    data[i] *= scale;
                }
            }

            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static float Noise(Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

        /// <summary>White noise with a falling envelope (a thump, a puff, a click).</summary>
        public static void Burst(float[] data, Random random, float startSeconds, float lengthSeconds, float volume)
        {
            var start = (int)(startSeconds * Rate);
            var length = Math.Max(1, (int)(lengthSeconds * Rate));
            for (var i = 0; i < length && start + i < data.Length; i++)
            {
                if (start + i < 0)
                {
                    continue;
                }

                var envelope = 1f - (float)i / length;
                data[start + i] += Noise(random) * volume * envelope * envelope;
            }
        }

        /// <summary>A sine with an exponential decay and an optional sweep (<paramref name="endFrequency"/>).</summary>
        public static void Ping(float[] data, float startSeconds, float lengthSeconds, float frequency, float endFrequency, float volume, float decay)
        {
            var start = (int)(startSeconds * Rate);
            var length = (int)(lengthSeconds * Rate);
            var phase = 0f;
            for (var i = 0; i < length && start + i < data.Length; i++)
            {
                if (start + i < 0)
                {
                    continue;
                }

                var t = (float)i / Math.Max(1, length);
                phase += 2f * Mathf.PI * Mathf.Lerp(frequency, endFrequency, t) / Rate;
                data[start + i] += Mathf.Sin(phase) * volume * Mathf.Exp(-t * decay);
            }
        }

        /// <summary>Several harmonics of a base tone with a soft attack and release (a horn).</summary>
        public static void Harmonic(float[] data, float startSeconds, float lengthSeconds, float frequency, float volume, int harmonics)
        {
            var start = (int)(startSeconds * Rate);
            var length = (int)(lengthSeconds * Rate);
            var attack = Math.Max(1, (int)(0.03f * Rate));
            var release = Math.Max(1, (int)(0.06f * Rate));
            for (var i = 0; i < length && start + i < data.Length; i++)
            {
                var envelope = Mathf.Min(1f, (float)i / attack) * Mathf.Min(1f, (float)(length - i) / release);
                var sample = 0f;
                for (var h = 1; h <= harmonics; h += 2)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * h * i / Rate) / h;
                }

                data[start + i] += sample * volume * envelope;
            }
        }

        /// <summary>Multiplies a section of the buffer by a rising-then-falling hump, so a noise reads as a swell.</summary>
        public static void Swell(float[] data, float startSeconds, float lengthSeconds)
        {
            var start = (int)(startSeconds * Rate);
            var length = (int)(lengthSeconds * Rate);
            for (var i = 0; i < length && start + i < data.Length; i++)
            {
                data[start + i] *= Mathf.Sin((float)i / length * Mathf.PI);
            }
        }

        public static void LowPass(float[] data, float amount)
        {
            var value = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                value += (data[i] - value) * amount;
                data[i] = value;
            }
        }

        public static void HighPass(float[] data, float amount)
        {
            var low = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                low += (data[i] - low) * (1f - amount);
                data[i] -= low;
            }
        }

        /// <summary>Multiplies the whole buffer by a constant.</summary>
        public static void Gain(float[] data, float gain)
        {
            for (var i = 0; i < data.Length; i++)
            {
                data[i] *= gain;
            }
        }

        /// <summary>
        /// Makes the end flow into the start by crossfading the last <paramref name="fadeSeconds"/> over the first, and
        /// returns the buffer without that tail. Use for noisy loops that are not a whole number of cycles.
        /// </summary>
        public static float[] MakeLoopable(float[] data, float fadeSeconds)
        {
            var fade = Math.Min(data.Length / 2, (int)(fadeSeconds * Rate));
            var result = new float[data.Length - fade];
            Array.Copy(data, result, result.Length);
            for (var i = 0; i < fade; i++)
            {
                var t = (float)i / fade;
                result[i] = result[i] * t + data[result.Length + i] * (1f - t);
            }

            return result;
        }
    }
}
