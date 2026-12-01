using CircusGame.Night;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Small flat icons for the hotbar and the inventory (UI-10), painted in code at startup so they need no image
    /// files. Placeholders in the poster palette until real icon art exists; swap a texture here and every slot
    /// picks it up.
    /// </summary>
    public static class ItemIcons
    {
        const int k_Size = 48;

        static Texture2D s_Tobacco;
        static Texture2D s_Blend;
        static Texture2D s_Paper;
        static Texture2D s_Cigarette;
        static Texture2D s_Pack;
        static Texture2D s_Seed;
        static Texture2D s_Leaves;
        static Texture2D s_Ladder;
        static Texture2D s_Hand;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Tobacco = s_Blend = s_Paper = s_Cigarette = s_Pack = s_Seed = s_Leaves = s_Ladder = s_Hand = null;
        }

        /// <summary>The icon for a back room item, or the empty-hand icon.</summary>
        public static Texture2D For(NightItemKind kind)
        {
            switch (kind)
            {
                case NightItemKind.DriedTobacco:
                    return s_Tobacco != null ? s_Tobacco : (s_Tobacco = Paint(DrawTobacco));
                case NightItemKind.Blend:
                    return s_Blend != null ? s_Blend : (s_Blend = Paint(DrawBlend));
                case NightItemKind.RollingPaper:
                    return s_Paper != null ? s_Paper : (s_Paper = Paint(DrawPaper));
                case NightItemKind.Cigarette:
                    return s_Cigarette != null ? s_Cigarette : (s_Cigarette = Paint(DrawCigarette));
                case NightItemKind.Pack:
                    return Pack;
                case NightItemKind.Seed:
                    return s_Seed != null ? s_Seed : (s_Seed = Paint(DrawSeed));
                case NightItemKind.FreshLeaves:
                    return s_Leaves != null ? s_Leaves : (s_Leaves = Paint(DrawLeaves));
                default:
                    return Hand;
            }
        }

        /// <summary>A cigarette pack (also used for the show's pack).</summary>
        public static Texture2D Pack => s_Pack != null ? s_Pack : (s_Pack = Paint(DrawPack));

        /// <summary>The show ladder.</summary>
        public static Texture2D Ladder => s_Ladder != null ? s_Ladder : (s_Ladder = Paint(DrawLadder));

        /// <summary>An open hand, shown when nothing is held.</summary>
        public static Texture2D Hand => s_Hand != null ? s_Hand : (s_Hand = Paint(DrawHand));

        /// <summary>Short English name for a hotbar slot, without quality or count.</summary>
        public static string ShortName(NightItemKind kind)
        {
            switch (kind)
            {
                case NightItemKind.DriedTobacco:
                    return "Tobacco";
                case NightItemKind.Blend:
                    return "Blend";
                case NightItemKind.RollingPaper:
                    return "Papers";
                case NightItemKind.Cigarette:
                    return "Cigarette";
                case NightItemKind.Pack:
                    return "Pack";
                case NightItemKind.Seed:
                    return "Seeds";
                case NightItemKind.FreshLeaves:
                    return "Leaves";
                default:
                    return "Empty";
            }
        }

        delegate void Painter(Color32[] pixels);

        static Texture2D Paint(Painter painter)
        {
            var pixels = new Color32[k_Size * k_Size];
            painter(pixels);
            var texture = new Texture2D(k_Size, k_Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // Shapes are written in a 0..1 square with y up. Each shape gets a dark outline one step wider than the
        // fill, which keeps the icons readable on any slot colour.
        static void Ellipse(Color32[] pixels, float cx, float cy, float rx, float ry, Color fill, float angle = 0f)
        {
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);
            Shape(pixels, fill, (x, y) =>
            {
                var dx = x - cx;
                var dy = y - cy;
                var u = (dx * cos + dy * sin) / rx;
                var v = (-dx * sin + dy * cos) / ry;
                return Mathf.Sqrt(u * u + v * v) - 1f;
            }, Mathf.Min(rx, ry));
        }

        static void Box(Color32[] pixels, float x0, float y0, float x1, float y1, Color fill, float angle = 0f)
        {
            var cx = (x0 + x1) * 0.5f;
            var cy = (y0 + y1) * 0.5f;
            var hx = (x1 - x0) * 0.5f;
            var hy = (y1 - y0) * 0.5f;
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);
            Shape(pixels, fill, (x, y) =>
            {
                var dx = x - cx;
                var dy = y - cy;
                var u = Mathf.Abs(dx * cos + dy * sin) - hx;
                var v = Mathf.Abs(-dx * sin + dy * cos) - hy;
                return Mathf.Max(u, v) / Mathf.Min(hx, hy);
            }, Mathf.Min(hx, hy));
        }

        static void Shape(Color32[] pixels, Color fill, System.Func<float, float, float> distance, float scale)
        {
            var outline = new Color(0.10f, 0.09f, 0.08f, 1f);
            var edge = 1.6f / (k_Size * Mathf.Max(scale, 0.01f));
            for (var py = 0; py < k_Size; py++)
            {
                for (var px = 0; px < k_Size; px++)
                {
                    var d = distance((px + 0.5f) / k_Size, (py + 0.5f) / k_Size);
                    if (d > edge * 2f)
                    {
                        continue;
                    }

                    var color = d > 0f ? outline : fill;
                    var alpha = d > edge ? 1f - (d - edge) / edge : 1f;
                    var index = py * k_Size + px;
                    var under = (Color)pixels[index];
                    var over = new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(alpha));
                    var outAlpha = over.a + under.a * (1f - over.a);
                    var blended = outAlpha > 0f
                        ? (over * over.a + under * under.a * (1f - over.a)) / outAlpha
                        : Color.clear;
                    blended.a = outAlpha;
                    pixels[index] = blended;
                }
            }
        }

        static void DrawTobacco(Color32[] p)
        {
            var brown = new Color(0.55f, 0.36f, 0.18f);
            var light = new Color(0.72f, 0.52f, 0.26f);
            Ellipse(p, 0.38f, 0.38f, 0.22f, 0.16f, brown);
            Ellipse(p, 0.62f, 0.40f, 0.22f, 0.15f, brown);
            Ellipse(p, 0.50f, 0.58f, 0.24f, 0.17f, light);
        }

        static void DrawBlend(Color32[] p)
        {
            Ellipse(p, 0.5f, 0.50f, 0.30f, 0.10f, new Color(0.62f, 0.40f, 0.20f));
            Box(p, 0.20f, 0.22f, 0.80f, 0.48f, new Color(0.64f, 0.31f, 0.16f));
            Ellipse(p, 0.5f, 0.22f, 0.30f, 0.07f, new Color(0.64f, 0.31f, 0.16f));
        }

        static void DrawPaper(Color32[] p)
        {
            Box(p, 0.26f, 0.22f, 0.70f, 0.74f, new Color(0.86f, 0.82f, 0.72f), 0.12f);
            Box(p, 0.32f, 0.28f, 0.76f, 0.80f, new Color(0.96f, 0.93f, 0.84f), 0.12f);
        }

        static void DrawCigarette(Color32[] p)
        {
            Box(p, 0.14f, 0.42f, 0.66f, 0.58f, new Color(0.97f, 0.95f, 0.90f), 0.35f);
            Box(p, 0.62f, 0.50f, 0.84f, 0.66f, new Color(0.85f, 0.55f, 0.22f), 0.35f);
            Ellipse(p, 0.17f, 0.30f, 0.05f, 0.05f, new Color(0.95f, 0.35f, 0.15f));
        }

        static void DrawPack(Color32[] p)
        {
            Box(p, 0.26f, 0.14f, 0.74f, 0.80f, new Color(0.89f, 0.24f, 0.16f));
            Box(p, 0.26f, 0.44f, 0.74f, 0.58f, new Color(0.95f, 0.91f, 0.82f));
            Box(p, 0.34f, 0.80f, 0.42f, 0.90f, new Color(0.97f, 0.95f, 0.90f));
            Box(p, 0.46f, 0.80f, 0.54f, 0.92f, new Color(0.85f, 0.55f, 0.22f));
        }

        static void DrawSeed(Color32[] p)
        {
            var seed = new Color(0.47f, 0.33f, 0.18f);
            Ellipse(p, 0.36f, 0.42f, 0.10f, 0.14f, seed, 0.5f);
            Ellipse(p, 0.60f, 0.36f, 0.10f, 0.14f, seed, -0.4f);
            Ellipse(p, 0.52f, 0.62f, 0.10f, 0.14f, seed, 0.1f);
        }

        static void DrawLeaves(Color32[] p)
        {
            Ellipse(p, 0.40f, 0.48f, 0.12f, 0.30f, new Color(0.30f, 0.55f, 0.30f), 0.5f);
            Ellipse(p, 0.60f, 0.50f, 0.12f, 0.30f, new Color(0.38f, 0.66f, 0.34f), -0.5f);
            Box(p, 0.48f, 0.12f, 0.52f, 0.34f, new Color(0.30f, 0.45f, 0.25f));
        }

        static void DrawLadder(Color32[] p)
        {
            var wood = new Color(0.78f, 0.58f, 0.32f);
            Box(p, 0.28f, 0.10f, 0.36f, 0.90f, wood);
            Box(p, 0.64f, 0.10f, 0.72f, 0.90f, wood);
            for (var i = 0; i < 4; i++)
            {
                var y = 0.22f + i * 0.19f;
                Box(p, 0.34f, y, 0.66f, y + 0.06f, wood);
            }
        }

        static void DrawHand(Color32[] p)
        {
            var skin = new Color(0.80f, 0.70f, 0.60f, 0.55f);
            Ellipse(p, 0.50f, 0.38f, 0.18f, 0.18f, skin);
            for (var i = 0; i < 4; i++)
            {
                var x = 0.36f + i * 0.093f;
                Box(p, x - 0.035f, 0.46f, x + 0.035f, 0.74f - Mathf.Abs(i - 1.5f) * 0.05f, skin);
            }

            Box(p, 0.24f, 0.32f, 0.31f, 0.52f, skin, -0.5f);
        }
    }
}
