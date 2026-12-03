using System;
using System.Collections.Generic;

namespace CircusGame.Lot
{
    /// <summary>One painted brush stroke of the caravan lettering, in metres from the text's left baseline (x right, y up).</summary>
    public readonly struct LetterStroke
    {
        public readonly float X0, Y0, X1, Y1;

        public LetterStroke(float x0, float y0, float x1, float y1)
        {
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
        }
    }

    /// <summary>
    /// A tiny hand-painted block alphabet for the caravan's circus name (#453): each letter is a few polylines in a unit box, laid out with
    /// a slant and a deterministic wobble so it looks brushed on, not printed. Only the letters of <see cref="CircusName"/> exist.
    /// </summary>
    public static class CaravanLettering
    {
        /// <summary>The fictional circus: a travelling freakshow out of Braila.</summary>
        public const string CircusName = "Circul Lazar";

        const float LetterWidth = 0.72f;
        const float Gap = 0.2f;
        const float Slant = 0.12f;
        const float Wobble = 0.025f;

        static readonly Dictionary<char, float[][]> s_Glyphs = new Dictionary<char, float[][]>
        {
            ['C'] = new[] { new[] { 0.95f, 0.85f, 0.7f, 1f, 0.3f, 1f, 0.05f, 0.8f, 0.05f, 0.2f, 0.3f, 0f, 0.7f, 0f, 0.95f, 0.15f } },
            ['I'] = new[] { new[] { 0.5f, 0f, 0.5f, 1f }, new[] { 0.2f, 1f, 0.8f, 1f }, new[] { 0.2f, 0f, 0.8f, 0f } },
            ['R'] = new[]
            {
                new[] { 0.1f, 0f, 0.1f, 1f },
                new[] { 0.1f, 1f, 0.7f, 1f, 0.95f, 0.85f, 0.95f, 0.65f, 0.7f, 0.5f, 0.1f, 0.5f },
                new[] { 0.5f, 0.5f, 0.95f, 0f },
            },
            ['U'] = new[] { new[] { 0.1f, 1f, 0.1f, 0.25f, 0.3f, 0f, 0.7f, 0f, 0.9f, 0.25f, 0.9f, 1f } },
            ['L'] = new[] { new[] { 0.1f, 1f, 0.1f, 0f, 0.9f, 0f } },
            ['A'] = new[] { new[] { 0.05f, 0f, 0.5f, 1f, 0.95f, 0f }, new[] { 0.25f, 0.38f, 0.75f, 0.38f } },
            ['Z'] = new[] { new[] { 0.1f, 1f, 0.9f, 1f, 0.1f, 0f, 0.9f, 0f } },
        };

        /// <summary>True for a letter this alphabet can paint (case does not matter) and for a space.</summary>
        public static bool Supports(char c) => c == ' ' || s_Glyphs.ContainsKey(char.ToUpperInvariant(c));

        /// <summary>Stroke thickness that suits letters <paramref name="height"/> tall.</summary>
        public static float Thickness(float height) => height * 0.17f;

        /// <summary>Width of <paramref name="text"/> in metres (without the slant), letters <paramref name="height"/> tall.</summary>
        public static float Width(string text, float height)
        {
            var advance = (text.Length > 0 ? text.Length : 0) * (LetterWidth + Gap) * height;
            return Math.Max(0f, advance - Gap * height);
        }

        /// <summary>The strokes of <paramref name="text"/>, left baseline at the origin. Unsupported characters are left as gaps.</summary>
        public static List<LetterStroke> Layout(string text, float height)
        {
            var strokes = new List<LetterStroke>();
            for (var i = 0; i < text.Length; i++)
            {
                if (!s_Glyphs.TryGetValue(char.ToUpperInvariant(text[i]), out var polylines))
                {
                    continue;
                }

                var left = i * (LetterWidth + Gap) * height;
                for (var p = 0; p < polylines.Length; p++)
                {
                    var pts = polylines[p];
                    for (var k = 0; k + 3 < pts.Length; k += 2)
                    {
                        float x0, y0, x1, y1;
                        Point(pts[k], pts[k + 1], left, height, i * 7 + p * 3 + k, out x0, out y0);
                        Point(pts[k + 2], pts[k + 3], left, height, i * 7 + p * 3 + k + 2, out x1, out y1);
                        strokes.Add(new LetterStroke(x0, y0, x1, y1));
                    }
                }
            }

            return strokes;
        }

        // Same point of the same letter always wobbles the same way, so the two passes (outline and fill) agree.
        static void Point(float gx, float gy, float left, float height, int seed, out float x, out float y)
        {
            var h = Math.Abs(Math.Sin(seed * 12.9898) * 43758.5453);
            var jitterX = (float)((h - Math.Floor(h)) * 2.0 - 1.0) * Wobble * height;
            h = Math.Abs(Math.Sin(seed * 78.233 + 1.0) * 43758.5453);
            var jitterY = (float)((h - Math.Floor(h)) * 2.0 - 1.0) * Wobble * height;
            y = gy * height + jitterY;
            x = left + gx * LetterWidth * height + y * Slant + jitterX;
        }
    }
}
