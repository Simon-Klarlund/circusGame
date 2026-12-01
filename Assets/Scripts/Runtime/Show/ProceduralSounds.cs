using System;
using UnityEngine;
using Random = System.Random;

namespace CircusGame.Show
{
    /// <summary>
    /// Placeholder sounds made in code (noise and sine waves), so the grey-box show can be heard without audio
    /// assets. Real crowd sounds and show music are issues #100 and #99.
    /// </summary>
    static class ProceduralSounds
    {
        const int k_Rate = 22050;

        public static AudioClip CrowdLoop(CrowdMood mood)
        {
            var random = new Random(100 + (int)mood);
            const float seconds = 4f;
            var data = new float[(int)(k_Rate * seconds)];

            switch (mood)
            {
                case CrowdMood.Hostile:
                    Murmur(data, random, 0.05f);
                    for (var i = 0; i < 4; i++) Voices(data, random, i * 1.0f + (float)random.NextDouble() * 0.3f, 0.9f, 140f, 0.6f, 6, false);
                    break;
                case CrowdMood.Murmur:
                    Murmur(data, random, 0.12f);
                    Claps(data, random, 6, 0.15f);
                    break;
                case CrowdMood.Applause:
                    Murmur(data, random, 0.06f);
                    Claps(data, random, 160, 0.22f);
                    break;
                case CrowdMood.Cheer:
                    Claps(data, random, 260, 0.22f);
                    for (var i = 0; i < 3; i++) Voices(data, random, i * 1.3f, 1.2f, 320f, 0.35f, 8, true);
                    break;
                default:
                    Claps(data, random, 400, 0.25f);
                    for (var i = 0; i < 4; i++) Voices(data, random, i * 1.0f, 1.4f, 300f, 0.45f, 12, true);
                    break;
            }

            // Fade the ends a little so the loop does not click.
            var fade = k_Rate / 20;
            for (var i = 0; i < fade; i++)
            {
                var t = (float)i / fade;
                data[i] *= t;
                data[data.Length - 1 - i] *= t;
            }

            return Make($"Crowd {mood}", data);
        }

        public static AudioClip Reaction(CrowdReaction reaction)
        {
            var random = new Random(200 + (int)reaction);
            switch (reaction)
            {
                case CrowdReaction.Gasp:
                {
                    var data = new float[(int)(k_Rate * 0.9f)];
                    for (var i = 0; i < data.Length; i++)
                    {
                        var t = (float)i / data.Length;
                        data[i] = Noise(random) * Mathf.Sin(t * Mathf.PI) * 0.35f * (0.4f + t);
                    }

                    LowPass(data, 0.25f);
                    return Make("Gasp", data);
                }
                case CrowdReaction.Laugh:
                {
                    var data = new float[(int)(k_Rate * 2.2f)];
                    for (var v = 0; v < 7; v++)
                    {
                        var start = (float)random.NextDouble() * 0.3f;
                        var pitch = 180f + (float)random.NextDouble() * 220f;
                        for (var h = 0; h < 6; h++)
                        {
                            Tone(data, start + h * 0.28f, 0.16f, pitch * (1f - h * 0.04f), 0.08f, true);
                        }
                    }

                    return Make("Laugh", data);
                }
                case CrowdReaction.Ooh:
                {
                    var data = new float[(int)(k_Rate * 1.3f)];
                    Voices(data, random, 0f, 1.2f, 260f, 0.5f, 10, true);
                    return Make("Ooh", data);
                }
                case CrowdReaction.Cheer:
                {
                    var data = new float[(int)(k_Rate * 2f)];
                    Claps(data, random, 200, 0.25f);
                    Voices(data, random, 0f, 1.8f, 340f, 0.5f, 12, true);
                    return Make("Cheer", data);
                }
                case CrowdReaction.Boo:
                {
                    var data = new float[(int)(k_Rate * 1.6f)];
                    Voices(data, random, 0f, 1.5f, 130f, 0.6f, 10, false);
                    return Make("Boo", data);
                }
                case CrowdReaction.Applause:
                {
                    var data = new float[(int)(k_Rate * 2.5f)];
                    Claps(data, random, 220, 0.3f);
                    return Make("Applause", data);
                }
                case CrowdReaction.DrumRoll:
                {
                    var data = new float[(int)(k_Rate * 2.5f)];
                    for (var hit = 0f; hit < 2.4f; hit += 0.045f)
                    {
                        Burst(data, random, hit, 0.04f, 0.18f + hit * 0.08f);
                    }

                    LowPass(data, 0.12f);
                    return Make("Drum roll", data);
                }
                case CrowdReaction.Cymbal:
                {
                    var data = new float[(int)(k_Rate * 1.6f)];
                    for (var i = 0; i < data.Length; i++)
                    {
                        var t = (float)i / k_Rate;
                        data[i] = Noise(random) * Mathf.Exp(-t * 3f) * 0.5f;
                    }

                    HighPass(data, 0.6f);
                    return Make("Cymbal", data);
                }
                case CrowdReaction.Splat:
                {
                    var data = new float[(int)(k_Rate * 0.35f)];
                    Burst(data, random, 0f, 0.3f, 0.7f);
                    LowPass(data, 0.08f);
                    return Make("Splat", data);
                }
                case CrowdReaction.Clonk:
                {
                    var data = new float[(int)(k_Rate * 0.5f)];
                    Tone(data, 0f, 0.45f, 720f, 0.4f, false);
                    Tone(data, 0f, 0.3f, 1130f, 0.25f, false);
                    return Make("Clonk", data);
                }
                case CrowdReaction.Cough:
                {
                    var data = new float[(int)(k_Rate * 0.9f)];
                    Burst(data, random, 0.0f, 0.18f, 0.6f);
                    Burst(data, random, 0.32f, 0.15f, 0.5f);
                    Burst(data, random, 0.6f, 0.12f, 0.35f);
                    LowPass(data, 0.2f);
                    return Make("Cough", data);
                }
                case CrowdReaction.Chant:
                {
                    // One shouted count: a short, punchy group vowel.
                    var data = new float[(int)(k_Rate * 0.5f)];
                    Voices(data, random, 0f, 0.4f, 210f, 0.7f, 12, false);
                    Claps(data, random, 40, 0.2f);
                    return Make("Chant", data);
                }
                case CrowdReaction.Whistle:
                {
                    // Wolf whistle: a quick slide up, then a longer slide up and down.
                    var data = new float[(int)(k_Rate * 1.0f)];
                    var phase = 0f;
                    for (var i = 0; i < data.Length; i++)
                    {
                        var t = (float)i / k_Rate;
                        float f;
                        float env;
                        if (t < 0.25f)
                        {
                            f = Mathf.Lerp(900f, 2200f, t / 0.25f);
                            env = Mathf.Sin(t / 0.25f * Mathf.PI);
                        }
                        else if (t > 0.35f)
                        {
                            var u = (t - 0.35f) / 0.6f;
                            f = u < 0.4f ? Mathf.Lerp(1000f, 2400f, u / 0.4f) : Mathf.Lerp(2400f, 1100f, (u - 0.4f) / 0.6f);
                            env = Mathf.Clamp01(Mathf.Sin(u * Mathf.PI));
                        }
                        else
                        {
                            f = 1000f;
                            env = 0f;
                        }

                        phase += 2f * Mathf.PI * f / k_Rate;
                        data[i] = Mathf.Sin(phase) * env * 0.25f;
                    }

                    return Make("Whistle", data);
                }
                case CrowdReaction.Wave:
                {
                    var data = new float[(int)(k_Rate * 3.2f)];
                    Voices(data, random, 0f, 3.0f, 300f, 0.55f, 14, true);
                    Claps(data, random, 300, 0.2f);
                    return Make("Wave", data);
                }
                case CrowdReaction.Faint:
                {
                    // A thud on the bench and a gasp from the neighbours.
                    var data = new float[(int)(k_Rate * 1.0f)];
                    Burst(data, random, 0.05f, 0.25f, 0.9f);
                    LowPass(data, 0.06f);
                    Voices(data, random, 0.25f, 0.7f, 240f, 0.35f, 8, true);
                    return Make("Faint", data);
                }
                case CrowdReaction.Encore:
                {
                    // Stamping on the benches, then "eks-tra-num-mer!".
                    var data = new float[(int)(k_Rate * 3f)];
                    for (var stomp = 0f; stomp < 2.9f; stomp += 0.42f)
                    {
                        Burst(data, random, stomp, 0.12f, 0.8f);
                    }

                    LowPass(data, 0.08f);
                    for (var syllable = 0; syllable < 4; syllable++)
                    {
                        Voices(data, random, 1.4f + syllable * 0.32f, 0.26f, syllable == 3 ? 250f : 200f, 0.6f, 10, false);
                    }

                    return Make("Encore", data);
                }
                default:
                {
                    var data = new float[(int)(k_Rate * 0.6f)];
                    for (var g = 0; g < 3; g++)
                    {
                        Tone(data, g * 0.18f, 0.12f, 160f + g * 15f, 0.35f, true);
                    }

                    LowPass(data, 0.15f);
                    return Make("Gulp", data);
                }
            }
        }

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, k_Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise(Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

        static void Murmur(float[] data, Random random, float volume)
        {
            var smooth = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                smooth += (Noise(random) - smooth) * 0.05f;
                var wobble = 0.6f + 0.4f * Mathf.Sin(i / (float)k_Rate * 3.1f);
                data[i] += smooth * volume * 4f * wobble;
            }
        }

        static void Claps(float[] data, Random random, int count, float volume)
        {
            var seconds = data.Length / (float)k_Rate;
            for (var c = 0; c < count; c++)
            {
                Burst(data, random, (float)random.NextDouble() * seconds, 0.02f, volume * (0.5f + (float)random.NextDouble() * 0.5f));
            }

            HighPass(data, 0.3f);
        }

        static void Burst(float[] data, Random random, float startSeconds, float lengthSeconds, float volume)
        {
            var start = (int)(startSeconds * k_Rate);
            var length = Math.Max(1, (int)(lengthSeconds * k_Rate));
            for (var i = 0; i < length && start + i < data.Length; i++)
            {
                if (start + i < 0) continue;
                var envelope = 1f - (float)i / length;
                data[start + i] += Noise(random) * volume * envelope * envelope;
            }
        }

        static void Tone(float[] data, float startSeconds, float lengthSeconds, float frequency, float volume, bool vowel)
        {
            var start = (int)(startSeconds * k_Rate);
            var length = (int)(lengthSeconds * k_Rate);
            for (var i = 0; i < length && start + i < data.Length; i++)
            {
                var t = (float)i / k_Rate;
                var envelope = vowel ? Mathf.Sin((float)i / length * Mathf.PI) : Mathf.Exp(-t * 10f);
                var phase = 2f * Mathf.PI * frequency * t;
                var sample = Mathf.Sin(phase) + (vowel ? 0.5f * Mathf.Sin(phase * 2f) + 0.25f * Mathf.Sin(phase * 3f) : 0f);
                data[start + i] += sample * volume * envelope;
            }
        }

        /// <summary>A group of voices on a vowel: rising "ooh"/cheer, or falling "booo".</summary>
        static void Voices(float[] data, Random random, float startSeconds, float lengthSeconds, float baseFrequency, float volume, int count, bool rising)
        {
            var start = (int)(startSeconds * k_Rate);
            var length = (int)(lengthSeconds * k_Rate);
            for (var v = 0; v < count; v++)
            {
                var frequency = baseFrequency * (0.8f + (float)random.NextDouble() * 0.5f);
                var vibrato = 4f + (float)random.NextDouble() * 3f;
                var phase = 0f;
                for (var i = 0; i < length && start + i < data.Length; i++)
                {
                    var t = (float)i / length;
                    var glide = rising ? 1f + 0.35f * t : 1f - 0.2f * t;
                    var f = frequency * glide * (1f + 0.02f * Mathf.Sin(2f * Mathf.PI * vibrato * i / k_Rate));
                    phase += 2f * Mathf.PI * f / k_Rate;
                    var envelope = Mathf.Sin(t * Mathf.PI);
                    data[start + i] += (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 2f)) * envelope * volume / count;
                }
            }
        }

        static void LowPass(float[] data, float amount)
        {
            var value = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                value += (data[i] - value) * amount;
                data[i] = value * 1.5f;
            }
        }

        static void HighPass(float[] data, float amount)
        {
            var low = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                low += (data[i] - low) * (1f - amount);
                data[i] -= low;
            }
        }
    }
}
