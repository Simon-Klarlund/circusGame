using System;
using CircusGame.Character;
using CircusGame.World;

namespace CircusGame.Art
{
    /// <summary>
    /// The big top, the prep room, the judges' table and the ticket booth as generated low-poly meshes (#479) instead of raw boxes and
    /// cylinders: planked walls and tables, bevelled kerbs, striped poles, pennants, a bench with riser slats. Every builder makes a mesh of
    /// the real size in metres, centred on the origin like the primitive it replaces; the runtime divides by the object's scale so the
    /// collider and the look keep the same size. The colour is baked in (the material is white), shade carries the crevices and highlights.
    /// </summary>
    public static class ArenaMeshes
    {
        static readonly Rgb k_Red = new Rgb(0.70f, 0.15f, 0.13f);
        static readonly Rgb k_Cream = new Rgb(0.93f, 0.86f, 0.72f);

        /// <summary>A deterministic 0..1 value for board <paramref name="i"/>, so the same wall always looks the same.</summary>
        static float Jitter(uint seed, int i)
        {
            var h = seed * 747796405u + (uint)i * 2891336453u;
            h = (h >> (int)((h >> 28) + 4u) ^ h) * 277803737u;
            return (((h >> 22) ^ h) & 1023u) / 1023f;
        }

        static MeshData Tinted(Rgb c, float factor = 1f) => Tint(new MeshData(), c, factor);

        static MeshData Tint(MeshData m, Rgb c, float factor = 1f) => m.SetTint(Clamp(c.R * factor), Clamp(c.G * factor), Clamp(c.B * factor));

        static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>
        /// A box of boards. Walls (tall, or thinner than 15 cm) get upright boards across their long side with a darker skirting and a top
        /// rail; flat things (table tops, floors, roofs) get boards along the long side. About 25 cm per board, a 1 cm bevel each.
        /// </summary>
        public static MeshData Planked(float w, float h, float d, Rgb c, uint seed = 1u)
        {
            var m = new MeshData();
            var y0 = -h * 0.5f;
            var wall = h >= 1f || Math.Min(w, d) < 0.15f;
            if (wall)
            {
                var alongX = w >= d;
                var length = alongX ? w : d;
                var n = Math.Max(1, (int)Math.Round(length / 0.25f));
                var step = length / n;
                for (var i = 0; i < n; i++)
                {
                    var pos = -length * 0.5f + (i + 0.5f) * step;
                    var shade = 0.82f + 0.18f * Jitter(seed, i);
                    Tint(m, c, 0.94f + 0.1f * Jitter(seed, i + 91));
                    if (alongX)
                    {
                        SolidShapes.ChamferBox(m, pos, y0, 0f, step - 0.012f, h, d, 0.012f, shade);
                    }
                    else
                    {
                        SolidShapes.ChamferBox(m, 0f, y0, pos, w, h, step - 0.012f, 0.012f, shade);
                    }
                }

                if (h >= 1f)
                {
                    // Skirting and top rail stand a little proud of the boards.
                    Tint(m, c, 0.6f);
                    SolidShapes.ChamferBox(m, 0f, y0, 0f, w + 0.04f, 0.14f, d + 0.04f, 0.015f, 0.85f);
                    Tint(m, c, 0.75f);
                    SolidShapes.ChamferBox(m, 0f, y0 + h - 0.08f, 0f, w + 0.04f, 0.08f, d + 0.04f, 0.015f, 0.9f);
                }
            }
            else
            {
                var alongX = w >= d;
                var across = alongX ? d : w;
                var n = Math.Max(1, (int)Math.Round(across / 0.25f));
                var step = across / n;
                for (var i = 0; i < n; i++)
                {
                    var pos = -across * 0.5f + (i + 0.5f) * step;
                    var f = 0.94f + 0.1f * Jitter(seed, i + 91);
                    Tint(m, c, f);
                    var shade = 0.84f + 0.16f * Jitter(seed, i);
                    if (alongX)
                    {
                        SolidShapes.ChamferBox(m, 0f, y0, pos, w, h, step - 0.012f, 0.012f, shade);
                    }
                    else
                    {
                        SolidShapes.ChamferBox(m, pos, y0, 0f, step - 0.012f, h, d, 0.012f, shade);
                    }
                }
            }

            return m;
        }

        /// <summary>A kerb stone of the ring: chamfered, with a lighter painted top.</summary>
        public static MeshData Curb(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c);
            SolidShapes.ChamferBox(m, 0f, -h * 0.5f, 0f, w, h, d - 0.02f, Math.Min(0.07f, w * 0.25f), 0.92f);
            return m;
        }

        /// <summary>A tent pole of height <paramref name="h"/>: iron foot plate, red and cream bands, gold rings, a cap.</summary>
        public static MeshData Pole(float h, float radius)
        {
            var m = new MeshData();
            var y0 = -h * 0.5f;
            var gold = Rgb.Gold;
            var bands = Math.Max(2, (int)Math.Round(h / 1.2f));
            var band = (h - 0.5f) / bands;
            for (var i = 0; i < bands; i++)
            {
                var c = i % 2 == 0 ? k_Red : k_Cream;
                Tint(m, c);
                SolidShapes.Cylinder(m, 0f, y0 + 0.4f + i * band, 0f, radius, band, 12, 0.95f);
            }

            Tint(m, Rgb.Steel);
            SolidShapes.Cylinder(m, 0f, y0, 0f, radius * 2.2f, 0.12f, 12, 0.85f);
            SolidShapes.Cylinder(m, 0f, y0 + 0.12f, 0f, radius * 1.5f, 0.28f, 12, 0.9f);
            m.SetTint(gold.R, gold.G, gold.B);
            SolidShapes.Cylinder(m, 0f, y0 + 0.38f, 0f, radius * 1.25f, 0.06f, 12, 1f);
            SolidShapes.Cylinder(m, 0f, y0 + h - 0.5f, 0f, radius * 1.25f, 0.06f, 12, 1f);
            SolidShapes.Cylinder(m, 0f, y0 + h - 0.24f, 0f, radius * 1.6f, 0.1f, 12, 1f);
            SolidShapes.Cone(m, 0f, y0 + h - 0.14f, 0f, radius * 1.6f, 0.14f, 12, 1f);
            return m;
        }

        /// <summary>A pennant (ripples along its length, both sides) 0.5 m tall at the pole end and pointing along +z.</summary>
        public static MeshData Pennant(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c);
            const int segments = 4;
            for (var k = 0; k < segments; k++)
            {
                float t0 = k / (float)segments, t1 = (k + 1) / (float)segments;
                float z0 = -d * 0.5f + t0 * d, z1 = -d * 0.5f + t1 * d;
                float hh0 = h * 0.5f * (1f - t0), hh1 = h * 0.5f * (1f - t1);
                float x0 = 0.07f * (float)Math.Sin(t0 * 6.0), x1 = 0.07f * (float)Math.Sin(t1 * 6.0);
                var shade = 0.85f + 0.15f * (k % 2);
                var a = new Pt(x0, -hh0, z0);
                var b = new Pt(x0, hh0, z0);
                var cc = new Pt(x1, hh1, z1);
                var e = new Pt(x1, -hh1, z1);
                SolidShapes.Face(m, new Pt(-5f, 0f, 0f), false, shade, a, b, cc, e);
                SolidShapes.Face(m, new Pt(5f, 0f, 0f), false, shade * 0.9f, a, b, cc, e);
            }

            Tint(m, Rgb.Gold);
            SolidShapes.Block(m, 0f, -h * 0.5f, -d * 0.5f - 0.02f, w + 0.03f, h, 0.05f, 1f);
            return m;
        }

        /// <summary>A stand of the audience: a dark body, two seat planks with a gap, and riser slats on the ring side (local -x).</summary>
        public static MeshData Bench(float w, float h, float d, Rgb c)
        {
            var m = new MeshData();
            var y0 = -h * 0.5f;
            Tint(m, c, 0.45f);
            SolidShapes.Block(m, 0f, y0, 0f, w - 0.1f, h - 0.06f, d - 0.06f, 0.8f);
            var seatH = 0.06f;
            var plank = (w - 0.06f) * 0.5f;
            for (var i = 0; i < 2; i++)
            {
                var f = 0.94f + 0.1f * Jitter(7u, i);
                Tint(m, c, f);
                SolidShapes.ChamferBox(m, -w * 0.5f + 0.03f + plank * 0.5f + i * (plank + 0.02f) - (i == 1 ? 0.01f : 0f), y0 + h - seatH, 0f, plank - 0.01f, seatH, d, 0.012f, 0.95f);
            }

            var slats = Math.Max(1, (int)Math.Round((h - 0.06f) / 0.2f));
            var slat = (h - 0.06f) / slats;
            for (var i = 0; i < slats; i++)
            {
                var f = 0.85f + 0.2f * Jitter(11u, i);
                Tint(m, c, f);
                SolidShapes.ChamferBox(m, -w * 0.5f + 0.025f, y0 + i * slat, 0f, 0.05f, slat - 0.012f, d - 0.02f, 0.012f, 0.9f);
            }

            return m;
        }

        /// <summary>The start pedestal: a stepped foot, a tapered column and a plate on top.</summary>
        public static MeshData Pedestal(float diameter, float h, Rgb c)
        {
            var m = Tinted(c);
            var r = diameter * 0.5f;
            var y0 = -h * 0.5f;
            SolidShapes.Cylinder(m, 0f, y0, 0f, r * 1.0f, h * 0.1f, 14, 0.85f);
            SolidShapes.Cylinder(m, 0f, y0 + h * 0.1f, 0f, r * 0.72f, h * 0.78f, 14, 0.95f);
            Tint(m, c, 1.15f);
            SolidShapes.Cylinder(m, 0f, y0 + h * 0.88f, 0f, r * 0.95f, h * 0.12f, 14, 1f);
            return m;
        }

        /// <summary>The big red start button: a dark ring and a stepped dome.</summary>
        public static MeshData Button(float diameter, float h, Rgb c)
        {
            var m = new MeshData().SetTint(0.15f, 0.12f, 0.12f);
            var r = diameter * 0.5f;
            var y0 = -h * 0.5f;
            SolidShapes.Cylinder(m, 0f, y0, 0f, r, h * 0.35f, 16, 0.9f);
            Tint(m, c);
            SolidShapes.Cylinder(m, 0f, y0 + h * 0.35f, 0f, r * 0.85f, h * 0.35f, 16, 1f);
            SolidShapes.Cylinder(m, 0f, y0 + h * 0.7f, 0f, r * 0.62f, h * 0.2f, 16, 1f);
            SolidShapes.Cone(m, 0f, y0 + h * 0.9f, 0f, r * 0.4f, h * 0.1f, 16, 1f);
            return m;
        }

        /// <summary>A rug with a border, an inner field and a pattern line, 3 cm thick.</summary>
        public static MeshData Rug(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c, 0.7f);
            var y0 = -h * 0.5f;
            SolidShapes.ChamferBox(m, 0f, y0, 0f, w, h, d, 0.012f, 0.9f);
            Tint(m, c, 1.05f);
            SolidShapes.ChamferBox(m, 0f, y0 + h, 0f, w - 0.18f, 0.008f, d - 0.18f, 0.004f, 1f);
            Tint(m, Rgb.Gold);
            SolidShapes.ChamferBox(m, 0f, y0 + h, 0f, w - 0.4f, 0.014f, d - 0.4f, 0.004f, 0.95f);
            Tint(m, c, 0.9f);
            SolidShapes.ChamferBox(m, 0f, y0 + h, 0f, w - 0.46f, 0.02f, d - 0.46f, 0.004f, 1f);
            return m;
        }

        /// <summary>A mirror frame: four moulded bars, corner knobs and a crest. The middle is open (the glass is its own part).</summary>
        public static MeshData MirrorFrame(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c);
            var y0 = -h * 0.5f;
            const float bar = 0.1f;
            SolidShapes.ChamferBox(m, -w * 0.5f + bar * 0.5f, y0, 0f, bar, h, d, 0.015f, 0.95f);
            SolidShapes.ChamferBox(m, w * 0.5f - bar * 0.5f, y0, 0f, bar, h, d, 0.015f, 0.95f);
            SolidShapes.ChamferBox(m, 0f, y0, 0f, w - bar * 2f, bar, d, 0.015f, 0.95f);
            SolidShapes.ChamferBox(m, 0f, y0 + h - bar, 0f, w - bar * 2f, bar, d, 0.015f, 0.95f);
            Tint(m, Rgb.Gold);
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var top in new[] { 0f, 1f })
                {
                    SolidShapes.ChamferBox(m, sx * (w * 0.5f - bar * 0.5f), y0 + top * (h - 0.14f), 0f, 0.14f, 0.14f, d + 0.02f, 0.03f, 1f);
                }
            }

            SolidShapes.ChamferBox(m, 0f, y0 + h, 0f, 0.5f, 0.12f, d, 0.03f, 1f);
            SolidShapes.ChamferBox(m, 0f, y0 + h + 0.12f, 0f, 0.26f, 0.1f, d, 0.03f, 1f);
            return m;
        }

        /// <summary>A pack of cigarettes: a box with a red band, a gold lid line and a dark base.</summary>
        public static MeshData Pack(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c);
            var y0 = -h * 0.5f;
            SolidShapes.ChamferBox(m, 0f, y0, 0f, w, h, d, 0.008f, 0.95f);
            Tint(m, k_Red);
            SolidShapes.ChamferBox(m, 0f, y0 + h * 0.35f, 0f, w + 0.004f, h * 0.3f, d + 0.004f, 0.004f, 1f);
            Tint(m, Rgb.Gold);
            SolidShapes.ChamferBox(m, 0f, y0 + h * 0.82f, 0f, w + 0.004f, h * 0.04f, d + 0.004f, 0.002f, 1f);
            return m;
        }

        /// <summary>A rack or low shelf: two planked rails on four legs (the ladder rack).</summary>
        public static MeshData Rack(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c);
            var y0 = -h * 0.5f;
            var legW = Math.Min(0.07f, Math.Min(w, d) * 0.3f);
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    SolidShapes.ChamferBox(m, sx * (w * 0.5f - legW * 0.5f), y0, sz * (d * 0.5f - legW * 0.5f), legW, h, legW, 0.01f, 0.85f);
                }
            }

            Tint(m, c, 1.1f);
            SolidShapes.ChamferBox(m, 0f, y0 + h - 0.06f, 0f, w, 0.06f, d, 0.01f, 0.95f);
            return m;
        }

        /// <summary>A table: planked top with an apron, four turned-down legs and a lower shelf.</summary>
        public static MeshData Table(float w, float h, float d, Rgb c)
        {
            var m = new MeshData();
            var y0 = -h * 0.5f;
            var leg = 0.07f;
            Tint(m, c, 0.8f);
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    SolidShapes.ChamferBox(m, sx * (w * 0.5f - leg * 0.6f), y0, sz * (d * 0.5f - leg * 0.6f), leg, h - 0.1f, leg, 0.012f, 0.85f);
                }
            }

            SolidShapes.ChamferBox(m, 0f, y0 + h * 0.3f, 0f, w - 0.08f, 0.04f, d - 0.08f, 0.01f, 0.85f);
            var top = Planked(w, 0.07f, d, c, 3u);
            top.Translate(0f, y0 + h - 0.035f, 0f);
            m.Append(top);
            Tint(m, c, 0.65f);
            SolidShapes.ChamferBox(m, 0f, y0 + h - 0.16f, 0f, w - 0.1f, 0.09f, d - 0.1f, 0.01f, 0.8f);
            return m;
        }

        /// <summary>An open shelf unit: corner posts, evenly spaced boards and a few jars' worth of room. Open on every side, so it suits any wall.</summary>
        public static MeshData Shelf(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c, 0.8f);
            var y0 = -h * 0.5f;
            var post = Math.Min(0.07f, Math.Min(w, d) * 0.3f);
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    SolidShapes.ChamferBox(m, sx * (w * 0.5f - post * 0.5f), y0, sz * (d * 0.5f - post * 0.5f), post, h, post, 0.012f, 0.85f);
                }
            }

            var boards = Math.Max(3, (int)Math.Round(h / 0.38f));
            for (var i = 0; i < boards; i++)
            {
                Tint(m, c, 0.92f + 0.12f * Jitter(21u, i));
                SolidShapes.ChamferBox(m, 0f, y0 + i * (h - 0.05f) / (boards - 1), 0f, w, 0.05f, d, 0.01f, 0.95f);
            }

            return m;
        }

        /// <summary>A planter or seed tray: planked sides, a rim and dark soil just below the top.</summary>
        public static MeshData Planter(float w, float h, float d, Rgb c)
        {
            var m = Planked(w, h, d, c, 9u);
            m.SetTint(0.26f, 0.18f, 0.12f);
            SolidShapes.ChamferBox(m, 0f, -h * 0.5f + h - 0.06f, 0f, w - 0.08f, 0.07f, d - 0.08f, 0.02f, 0.8f);
            Tint(m, c, 0.7f);
            SolidShapes.ChamferBox(m, 0f, -h * 0.5f + h - 0.04f, 0f, w + 0.03f, 0.04f, 0.05f, 0.01f, 0.9f);
            return m;
        }

        /// <summary>A drying rack: two end posts, a top rail and a lower rail with hooks along the long side.</summary>
        public static MeshData DryingFrame(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c, 0.85f);
            var y0 = -h * 0.5f;
            var alongX = w >= d;
            var length = alongX ? w : d;
            var post = 0.08f;
            foreach (var s in new[] { -1f, 1f })
            {
                var o = s * (length * 0.5f - post * 0.5f);
                if (alongX)
                {
                    SolidShapes.ChamferBox(m, o, y0, 0f, post, h, Math.Min(d, 0.3f), 0.012f, 0.9f);
                }
                else
                {
                    SolidShapes.ChamferBox(m, 0f, y0, o, Math.Min(w, 0.3f), h, post, 0.012f, 0.9f);
                }
            }

            foreach (var y in new[] { y0 + h - 0.06f, y0 + h * 0.55f })
            {
                if (alongX)
                {
                    SolidShapes.ChamferBox(m, 0f, y, 0f, length, 0.06f, 0.06f, 0.01f, 0.95f);
                }
                else
                {
                    SolidShapes.ChamferBox(m, 0f, y, 0f, 0.06f, 0.06f, length, 0.01f, 0.95f);
                }
            }

            Tint(m, Rgb.Steel);
            for (var i = 0; i < 6; i++)
            {
                var o = -length * 0.5f + (i + 0.5f) * length / 6f;
                if (alongX)
                {
                    SolidShapes.Block(m, o, y0 + h - 0.26f, 0f, 0.02f, 0.2f, 0.02f, 0.9f);
                }
                else
                {
                    SolidShapes.Block(m, 0f, y0 + h - 0.26f, o, 0.02f, 0.2f, 0.02f, 0.9f);
                }
            }

            return m;
        }

        /// <summary>The rolling machine: a steel body on a base, a hopper, two roller drums and a crank wheel on each end.</summary>
        public static MeshData Machine(float w, float h, float d, Rgb c)
        {
            var m = Tinted(c, 0.55f);
            var y0 = -h * 0.5f;
            SolidShapes.ChamferBox(m, 0f, y0, 0f, w, h * 0.3f, d, 0.03f, 0.85f);
            Tint(m, c);
            SolidShapes.ChamferBox(m, 0f, y0 + h * 0.3f, 0f, w * 0.85f, h * 0.4f, d * 0.85f, 0.04f, 0.95f);
            Tint(m, Rgb.Steel);
            var alongX = w >= d;
            var r = Math.Min(w, d) * 0.12f;
            foreach (var s in new[] { -1f, 1f })
            {
                var o = s * r * 1.2f;
                if (alongX)
                {
                    SolidShapes.Block(m, 0f, y0 + h * 0.7f, o, w * 0.7f, r * 1.6f, r * 1.6f, 0.9f);
                }
                else
                {
                    SolidShapes.Block(m, o, y0 + h * 0.7f, 0f, r * 1.6f, r * 1.6f, d * 0.7f, 0.9f);
                }
            }

            Tint(m, c, 1.2f);
            SolidShapes.Pyramid(m, 0f, y0 + h * 0.7f + r * 1.6f, 0f, w * 0.5f, d * 0.5f, h * 0.2f, 0.9f);
            Tint(m, Rgb.Gold);
            var wheel = Math.Min(w, d) * 0.28f;
            foreach (var s in new[] { -1f, 1f })
            {
                if (alongX)
                {
                    SolidShapes.Block(m, s * (w * 0.5f + 0.02f), y0 + h * 0.5f - wheel, 0f, 0.04f, wheel * 2f, 0.05f, 1f);
                }
                else
                {
                    SolidShapes.Block(m, 0f, y0 + h * 0.5f - wheel, s * (d * 0.5f + 0.02f), 0.05f, wheel * 2f, 0.04f, 1f);
                }
            }

            return m;
        }

        /// <summary>A hatch or crate: planked, with two iron straps and a latch.</summary>
        public static MeshData Hatch(float w, float h, float d, Rgb c)
        {
            var m = Planked(w, h, d, c, 13u);
            Tint(m, Rgb.Steel, 0.9f);
            foreach (var f in new[] { 0.25f, 0.75f })
            {
                SolidShapes.ChamferBox(m, 0f, -h * 0.5f + h * f - 0.05f, 0f, w + 0.03f, 0.1f, d + 0.03f, 0.01f, 0.85f);
            }

            Tint(m, Rgb.Gold);
            SolidShapes.ChamferBox(m, 0f, -h * 0.5f + h * 0.5f, 0f, Math.Min(w, 0.2f), 0.12f, d + 0.05f, 0.02f, 1f);
            return m;
        }
    }
}
