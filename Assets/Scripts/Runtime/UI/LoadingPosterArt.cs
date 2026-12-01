using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Procedural textures and IMGUI drawing helpers for the poster-style loading screen (UI-8): sunburst rays,
    /// halftone vignette, spotlight beams, bunting flags, a swallowtail ribbon end and paper grain. Everything is
    /// generated once in code, so the screen needs no image files. All textures are white; tint them with GUI.color.
    /// </summary>
    static class LoadingPosterArt
    {
        const int k_SunburstRays = 18;

        static Texture2D s_Sunburst;
        static Texture2D s_Halftone;
        static Texture2D s_Beam;
        static Texture2D s_Pennant;
        static Texture2D s_Swallowtail;
        static Texture2D s_Grain;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Sunburst = s_Halftone = s_Beam = s_Pennant = s_Swallowtail = s_Grain = null;
        }

        /// <summary>Alternating rays from the centre that fade out towards the edge, like an old circus poster.</summary>
        public static Texture2D Sunburst => s_Sunburst != null ? s_Sunburst : (s_Sunburst = MakeSunburst(256));

        /// <summary>Halftone dots that grow towards the edges (16:9). Draw over the whole screen as a print vignette.</summary>
        public static Texture2D Halftone => s_Halftone != null ? s_Halftone : (s_Halftone = MakeHalftone(640, 360, 12));

        /// <summary>A spotlight cone, narrow at the bottom and fading out towards the top.</summary>
        public static Texture2D Beam => s_Beam != null ? s_Beam : (s_Beam = MakeBeam(64, 256));

        /// <summary>A bunting flag: a triangle pointing down.</summary>
        public static Texture2D Pennant => s_Pennant != null ? s_Pennant : (s_Pennant = MakePennant(64));

        /// <summary>A ribbon end with a V notch cut into its left side. Flip the UVs for the right end.</summary>
        public static Texture2D Swallowtail => s_Swallowtail != null ? s_Swallowtail : (s_Swallowtail = MakeSwallowtail(64, 32));

        /// <summary>Tileable paper specks (white with alpha), repeat-wrapped.</summary>
        public static Texture2D Grain => s_Grain != null ? s_Grain : (s_Grain = MakeGrain(128));

        /// <summary>
        /// Rotates and scales everything drawn after it around <paramref name="pivot"/>. Returns the previous matrix;
        /// put it back with <c>GUI.matrix = previous</c>. Builds the matrix by hand because
        /// GUIUtility.RotateAroundPivot puts the pivot in the wrong place when GUI.matrix is already scaled.
        /// </summary>
        public static Matrix4x4 PushTransform(Vector2 pivot, float angle, float scale = 1f)
        {
            var previous = GUI.matrix;
            var pivot3 = new Vector3(pivot.x, pivot.y, 0f);
            GUI.matrix = previous
                * Matrix4x4.TRS(pivot3, Quaternion.Euler(0f, 0f, angle), new Vector3(scale, scale, 1f))
                * Matrix4x4.TRS(-pivot3, Quaternion.identity, Vector3.one);
            return previous;
        }

        /// <summary>A straight line of the given thickness from a to b.</summary>
        public static void Line(Vector2 a, Vector2 b, float thickness, Color color)
        {
            var delta = b - a;
            var length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            var previous = PushTransform(a, angle);
            var oldColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(a.x, a.y - thickness * 0.5f, length, thickness), Texture2D.whiteTexture);
            GUI.color = oldColor;
            GUI.matrix = previous;
        }

        /// <summary>A rectangle outline drawn inside <paramref name="rect"/>.</summary>
        public static void Frame(Rect rect, float thickness, Color color)
        {
            var oldColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.color = oldColor;
        }

        /// <summary>The most saturated colour in a palette (used for the background and the ribbon tails).</summary>
        public static Color MostSaturated(Color[] colors, Color fallback)
        {
            var best = fallback;
            var bestScore = -1f;
            if (colors == null)
            {
                return best;
            }

            foreach (var color in colors)
            {
                Color.RGBToHSV(color, out _, out var saturation, out var value);
                var score = saturation * Mathf.Sqrt(value);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = color;
                }
            }

            return best;
        }

        /// <summary>The lightest colour in a palette (used for the sunburst rays).</summary>
        public static Color Lightest(Color[] colors, Color fallback)
        {
            var best = fallback;
            var bestValue = -1f;
            if (colors == null)
            {
                return best;
            }

            foreach (var color in colors)
            {
                var value = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
                if (value > bestValue)
                {
                    bestValue = value;
                    best = color;
                }
            }

            return best;
        }

        static Texture2D NewTexture(int width, int height, TextureWrapMode wrap)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = wrap,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
        }

        static Texture2D Finish(Texture2D texture, Color32[] pixels)
        {
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static Color32 White(float alpha) => new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));

        static Texture2D MakeSunburst(int size)
        {
            var texture = NewTexture(size, size, TextureWrapMode.Clamp);
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - half) / half;
                    var dy = (y + 0.5f - half) / half;
                    var radius = Mathf.Sqrt(dx * dx + dy * dy);
                    var turn = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) * k_SunburstRays;
                    var phase = turn - Mathf.Floor(turn);

                    // Soft edges on each ray so the rotation doesn't shimmer; wider edge near the centre.
                    var edge = Mathf.Lerp(0.2f, 0.03f, Mathf.Clamp01(radius * 2f));
                    var ray = Mathf.Clamp01((0.5f - Mathf.Abs(phase - 0.5f) - 0.25f) / edge + 0.5f);
                    var fade = Mathf.Clamp01(1f - radius) * Mathf.Clamp01(radius * 6f);
                    pixels[y * size + x] = White(ray * fade);
                }
            }

            return Finish(texture, pixels);
        }

        static Texture2D MakeHalftone(int width, int height, int cell)
        {
            var texture = NewTexture(width, height, TextureWrapMode.Clamp);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var cellX = Mathf.Floor((float)x / cell);
                    var cellY = Mathf.Floor((float)y / cell);
                    var centerX = (cellX + 0.5f) * cell;
                    var centerY = (cellY + 0.5f) * cell;

                    // Dot size from the cell centre's elliptical distance to the screen centre.
                    var u = (centerX / width - 0.5f) * 2f;
                    var v = (centerY / height - 0.5f) * 2f;
                    var distance = Mathf.Sqrt(u * u + v * v);
                    var dotRadius = cell * 0.55f * Mathf.Clamp01((distance - 0.6f) / 0.7f);
                    if (dotRadius <= 0.01f)
                    {
                        pixels[y * width + x] = White(0f);
                        continue;
                    }

                    var px = x + 0.5f - centerX;
                    var py = y + 0.5f - centerY;
                    var d = Mathf.Sqrt(px * px + py * py);
                    pixels[y * width + x] = White(Mathf.Clamp01(dotRadius - d + 0.5f));
                }
            }

            return Finish(texture, pixels);
        }

        static Texture2D MakeBeam(int width, int height)
        {
            var texture = NewTexture(width, height, TextureWrapMode.Clamp);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                // Texture row 0 is drawn at the bottom of the rect: the lamp.
                var v = (float)y / (height - 1);
                var halfWidth = Mathf.Lerp(0.06f, 0.5f, v);
                var heightFade = Mathf.Pow(1f - v, 1.3f) * Mathf.Clamp01(v * 12f + 0.3f);
                for (var x = 0; x < width; x++)
                {
                    var u = Mathf.Abs((x + 0.5f) / width - 0.5f);
                    var side = Mathf.Clamp01(1f - u / halfWidth);
                    pixels[y * width + x] = White(heightFade * side * side);
                }
            }

            return Finish(texture, pixels);
        }

        static Texture2D MakePennant(int size)
        {
            var texture = NewTexture(size, size, TextureWrapMode.Clamp);
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                // Full width at the top row (drawn at the top), apex at row 0 (drawn at the bottom).
                var v = (y + 0.5f) / size;
                for (var x = 0; x < size; x++)
                {
                    var u = Mathf.Abs((x + 0.5f) / size - 0.5f);
                    var inside = (0.5f * v - u) * size;
                    pixels[y * size + x] = White(Mathf.Clamp01(inside + 0.5f));
                }
            }

            return Finish(texture, pixels);
        }

        static Texture2D MakeSwallowtail(int width, int height)
        {
            var texture = NewTexture(width, height, TextureWrapMode.Clamp);
            var pixels = new Color32[width * height];
            var notch = width * 0.4f;
            for (var y = 0; y < height; y++)
            {
                var v = Mathf.Abs((y + 0.5f) / height - 0.5f) * 2f;
                var cut = notch * (1f - v);
                for (var x = 0; x < width; x++)
                {
                    pixels[y * width + x] = White(Mathf.Clamp01(x + 0.5f - cut));
                }
            }

            return Finish(texture, pixels);
        }

        static Texture2D MakeGrain(int size)
        {
            var texture = NewTexture(size, size, TextureWrapMode.Repeat);
            var pixels = new Color32[size * size];
            var random = new System.Random(1883);
            for (var i = 0; i < pixels.Length; i++)
            {
                var roll = random.NextDouble();
                var alpha = roll > 0.985 ? 0.6f : roll > 0.9 ? 0.18f : (float)(random.NextDouble() * 0.06);
                pixels[i] = White(alpha);
            }

            return Finish(texture, pixels);
        }
    }
}
