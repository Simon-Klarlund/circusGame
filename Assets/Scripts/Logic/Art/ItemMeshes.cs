using System;
using CircusGame.Character;
using CircusGame.Night;
using CircusGame.World;
using static CircusGame.Art.Frames;

namespace CircusGame.Art
{
    /// <summary>
    /// Small low-poly meshes for the things players carry and set down (#450), a few hundred triangles each, with vertex colours and
    /// hand-painted shade: a cigarette with filter, band and ember, a flip-top pack with foil and the blend's brand, a banded cigar, a seed
    /// packet, a tobacco leaf, a jar with a label, a blending bowl, a beer can and a stencilled crate. Linear items lie along z and a
    /// pack or packet faces -z (towards the player who holds it); jars, bowls and cans stand on y. Sizes are real metres, middle at the origin.
    /// </summary>
    public static class ItemMeshes
    {
        static readonly Rgb k_Paper = new Rgb(0.95f, 0.94f, 0.90f);
        static readonly Rgb k_Filter = new Rgb(0.86f, 0.64f, 0.32f);
        static readonly Rgb k_Ember = new Rgb(0.95f, 0.38f, 0.10f);
        static readonly Rgb k_Foil = new Rgb(0.82f, 0.84f, 0.86f);
        static readonly Rgb k_Wood = new Rgb(0.52f, 0.38f, 0.24f);
        static readonly Rgb k_DarkWood = new Rgb(0.34f, 0.24f, 0.15f);
        static readonly Rgb k_Tobacco = new Rgb(0.40f, 0.27f, 0.14f);

        static MeshData Tint(MeshData m, Rgb c) => m.SetTint(c.R, c.G, c.B);

        static MeshData Done(MeshData m)
        {
            m.RecalculateNormals();
            return m;
        }

        /// <summary>A cigarette 16 cm long, burning end at -z; the band at the filter is the blend brand's colour.</summary>
        public static MeshData Cigarette(Additive additive)
        {
            var m = new MeshData();
            var brand = Brands.ForAdditive(additive);
            const float r = 0.0045f;
            PartShapes.Drum(Tint(m, k_Paper), PartShapes.AlongZ, 0f, 0f, -0.078f, 0.045f, r, r, 8, 1f, false, false);
            PartShapes.Drum(Tint(m, k_Ember), PartShapes.AlongZ, 0f, 0f, -0.0805f, -0.077f, r * 0.95f, r, 8, 1f, true, false);
            PartShapes.Drum(Tint(m, k_Filter), PartShapes.AlongZ, 0f, 0f, 0.045f, 0.08f, r * 1.02f, r * 1.02f, 8, 1f, false, true);
            PartShapes.Drum(Tint(m, brand.Primary), PartShapes.AlongZ, 0f, 0f, 0.0425f, 0.0495f, r * 1.15f, r * 1.15f, 8, 1f, false, false);
            return Done(m);
        }

        /// <summary>
        /// A flip-top pack, 10 x 14 x 4 cm standing on y, front towards -z: body in the brand's colour, a lid with a seam of foil and a
        /// tear tape, the brand's logo and its name in one or two lines.
        /// </summary>
        public static MeshData Pack(Additive additive)
        {
            var m = new MeshData();
            var brand = Brands.ForAdditive(additive);
            SolidShapes.ChamferBox(Tint(m, brand.Primary), 0f, -0.07f, 0f, 0.1f, 0.1f, 0.04f, 0.006f, 0.95f);
            SolidShapes.ChamferBox(Tint(m, brand.Primary.Scaled(0.9f)), 0f, 0.03f, 0f, 0.1f, 0.04f, 0.04f, 0.006f, 1f);
            SolidShapes.Box(Tint(m, k_Foil), WallFrame.World, -0.0455f, 0.0455f, 0.028f, 0.034f, -0.0203f, 0.0203f, 1f, true, false);
            SolidShapes.Box(Tint(m, brand.Accent), WallFrame.World, -0.0455f, 0.0455f, 0.046f, 0.05f, -0.0204f, 0.0204f, 1f, true, false);

            var front = BackAt(-0.02f);
            Decals.Logo(Tint(m, brand.Accent), front, brand.Logo, 0f, 0f, 0.028f, 0.0006f, 1f);
            Tint(m, brand.Secondary);
            var lines = brand.Lines;
            for (var i = 0; i < lines.Length; i++)
            {
                var v = lines.Length == 1 ? -0.04f : -0.032f - i * 0.02f;
                Decals.Text(m, front, lines[i], 0f, v, 0.0023f, 0.0006f, 1f);
            }

            return Done(m);
        }

        /// <summary>A cigar 20 cm long on z with a dark tip at +z, a red band with gold rings, 10 sides.</summary>
        public static MeshData Cigar()
        {
            var m = new MeshData();
            PartShapes.Drum(Tint(m, new Rgb(0.36f, 0.22f, 0.11f)), PartShapes.AlongZ, 0f, 0f, -0.1f, 0.085f, 0.016f, 0.0125f, 10, 1f, true, false);
            PartShapes.Drum(Tint(m, new Rgb(0.26f, 0.15f, 0.07f)), PartShapes.AlongZ, 0f, 0f, 0.085f, 0.1f, 0.0125f, 0.011f, 10, 1f, false, true);
            PartShapes.Drum(Tint(m, Rgb.Red), PartShapes.AlongZ, 0f, 0f, -0.045f, -0.015f, 0.0172f, 0.0172f, 10, 1f, false, false);
            PartShapes.Drum(Tint(m, Rgb.Gold), PartShapes.AlongZ, 0f, 0f, -0.045f, -0.04f, 0.0176f, 0.0176f, 10, 1f, false, false);
            PartShapes.Drum(Tint(m, Rgb.Gold), PartShapes.AlongZ, 0f, 0f, -0.02f, -0.015f, 0.0176f, 0.0176f, 10, 1f, false, false);
            return Done(m);
        }


        /// <summary>
        /// The rolling-paper booklet (#468), 10 x 6 cm lying flat with its spine at -x: a pad of papers with its edge lines, a front and back
        /// cover in the brand's blue, a spine, a loose gummed sheet pulled out at +x, and the logo and "Foiță Dunărea" on the cover.
        /// </summary>
        public static MeshData RollingPapers()
        {
            var m = new MeshData();
            var brand = Brands.RollingPapers;
            SolidShapes.ChamferBox(Tint(m, k_Paper), 0f, -0.009f, 0f, 0.098f, 0.014f, 0.058f, 0.002f, 0.95f);
            for (var i = 0; i < 4; i++)
            {
                SolidShapes.Box(Tint(m, k_Paper.Scaled(0.88f)), WallFrame.World, -0.049f, 0.049f, -0.0075f + i * 0.0032f, -0.0066f + i * 0.0032f, 0.0292f, 0.0302f, 0.9f, true, true);
            }

            SolidShapes.ChamferBox(Tint(m, brand.Primary), 0f, 0.005f, 0f, 0.1f, 0.004f, 0.06f, 0.0012f, 1f);
            SolidShapes.ChamferBox(Tint(m, brand.Primary.Scaled(0.8f)), 0f, -0.0125f, 0f, 0.1f, 0.0035f, 0.06f, 0.0012f, 0.85f);
            SolidShapes.ChamferBox(Tint(m, Rgb.Red), -0.0505f, -0.0125f, 0f, 0.003f, 0.0215f, 0.06f, 0.001f, 0.9f);
            // The top sheet slid out to the right, a gummed strip on it.
            SolidShapes.ChamferBox(Tint(m, k_Paper), 0.06f, 0.0042f, -0.004f, 0.045f, 0.0012f, 0.05f, 0.0004f, 1f);
            SolidShapes.Box(Tint(m, Rgb.Gold.Scaled(0.9f)), WallFrame.World, 0.068f, 0.082f, 0.0054f, 0.0057f, -0.027f, 0.021f, 1f, true, false);

            var top = PartShapes.AlongY;
            Decals.Logo(Tint(m, brand.Accent), top, brand.Logo, 0f, 0.013f, 0.022f, 0.0092f, 1f);
            Tint(m, brand.Secondary);
            for (var i = 0; i < brand.Lines.Length; i++)
            {
                Decals.Text(m, top, brand.Lines[i], 0f, -0.002f - i * 0.011f, 0.0019f, 0.0092f, 1f);
            }

            return Done(m);
        }

        /// <summary>A pinch of dried tobacco, about 9 cm wide: crumpled flakes heaped into a mound with a few stems, in <paramref name="colour"/>.</summary>
        public static MeshData DriedClump(Rgb colour)
        {
            var m = new MeshData();
            Mound(m, colour, 0f, 0.09f, 0.03f, 16, 0.02f, 0.03f);
            var stem = new Rgb(0.45f, 0.36f, 0.18f);
            Tint(m, stem);
            for (var i = 0; i < 4; i++)
            {
                var a = i * 1.7f + 0.4f;
                var r = 0.03f + 0.01f * (i % 2);
                SolidShapes.Beam(m, new Pt((float)Math.Cos(a) * r, 0.014f, (float)Math.Sin(a) * r),
                    new Pt((float)Math.Cos(a + 0.5f) * (r + 0.03f), 0.022f + 0.006f * i, (float)Math.Sin(a + 0.5f) * (r + 0.03f)), 0.004f, 0.9f);
            }

            return Done(m);
        }

        /// <summary>A drawstring pouch for a blend, 11 cm tall: a bulging cloth body cinched at the neck with a cord, a frilled mouth, two cord ends and tobacco heaped in the top.</summary>
        public static MeshData Pouch(Rgb cord)
        {
            var m = new MeshData();
            var cloth = new Rgb(0.50f, 0.37f, 0.22f);
            m.Append(RingLoft.Build(new[]
            {
                new LoftRing(-0.062f, 0f, 0f, 0f, 0f, 0.7f),
                new LoftRing(-0.056f, 0.032f, 0.024f, 0f, 0f, 0.75f),
                new LoftRing(-0.035f, 0.054f, 0.038f, 0f, 0f, 0.9f),
                new LoftRing(-0.005f, 0.06f, 0.042f, 0f, 0f, 1f),
                new LoftRing(0.025f, 0.05f, 0.036f, 0f, 0f, 0.95f),
                new LoftRing(0.045f, 0.03f, 0.022f, 0f, 0f, 0.85f),
                new LoftRing(0.052f, 0.026f, 0.02f, 0f, 0f, 0.8f),
                new LoftRing(0.064f, 0.04f, 0.03f, 0f, 0f, 0.95f),
                new LoftRing(0.07f, 0.042f, 0.032f, 0f, 0f, 0.9f),
            }, 14, false, true).TintAll(cloth.R, cloth.G, cloth.B));
            m.Append(RingLoft.Build(new[]
            {
                new LoftRing(0.044f, 0.0335f, 0.0255f, 0f, 0f, 0.9f),
                new LoftRing(0.0525f, 0.0335f, 0.0255f, 0f, 0f, 1f),
            }, 12, true, true).TintAll(cord.R, cord.G, cord.B));
            Tint(m, cord);
            SolidShapes.Beam(m, new Pt(0.03f, 0.05f, 0.022f), new Pt(0.05f, 0.012f, 0.04f), 0.005f, 0.95f);
            SolidShapes.Beam(m, new Pt(0.024f, 0.049f, 0.026f), new Pt(0.016f, 0.01f, 0.046f), 0.005f, 0.9f);
            Mound(m, new Rgb(0.45f, 0.30f, 0.16f), 0.07f, 0.055f, 0.022f, 7, 0.014f, 0.018f);
            return Done(m);
        }

        // Flakes heaped in a dome of radius `radius`, its base at `baseY`, `peak` high; deterministic.
        static void Mound(MeshData m, Rgb colour, float baseY, float width, float peak, int count, float minFlake, float maxFlake)
        {
            var dark = new Rgb(0.25f, 0.16f, 0.08f);
            var radius = width * 0.5f;
            for (var i = 0; i < count; i++)
            {
                var d = (float)Math.Sqrt((i + 0.5f) / count) * radius * 0.85f;
                var a = i * 2.39996f; // golden angle spreads them evenly
                float x = (float)Math.Cos(a) * d, z = (float)Math.Sin(a) * d;
                var y = baseY + peak * (1f - d * d / (radius * radius));
                var size = minFlake + (maxFlake - minFlake) * ((i * 7) % 5) / 4f;
                Flake(m, colour.Lerp(dark, 0.4f * ((i * 3) % 5) / 4f), x, y, z, size, a * 1.7f, size * 0.55f);
            }
        }

        // One crumpled flake: an uneven 6-gon with a raised middle and a lowered one under it (24 triangles), turned by yaw.
        static void Flake(MeshData m, Rgb colour, float cx, float cy, float cz, float size, float yaw, float rise)
        {
            Tint(m, colour);
            float cs = (float)Math.Cos(yaw), sn = (float)Math.Sin(yaw);
            var rim = new Pt[6];
            for (var k = 0; k < 6; k++)
            {
                var a = k * (float)Math.PI / 3f;
                var r = size * (0.7f + 0.3f * (((k * 5) % 3) / 2f));
                float lx = (float)Math.Cos(a) * r, lz = (float)Math.Sin(a) * r * 0.7f;
                rim[k] = new Pt(cx + lx * cs - lz * sn, cy + (k % 2 == 0 ? 0f : rise * 0.2f), cz + lx * sn + lz * cs);
            }

            var top = new Pt(cx, cy + rise, cz);
            var bottom = new Pt(cx, cy - rise * 0.4f, cz);
            var inside = new Pt(cx, cy + rise * 0.15f, cz);
            for (var k = 0; k < 6; k++)
            {
                var n = (k + 1) % 6;
                SolidShapes.Face(m, inside, true, 0.95f + 0.05f * (k % 2), top, rim[k], rim[n]);
                SolidShapes.Face(m, inside, true, 0.6f, bottom, rim[n], rim[k]);
            }
        }

        /// <summary>A seed packet 7 x 10 x 1.2 cm, front towards -z: a cream label with a sprout and the word for seeds.</summary>
        public static MeshData SeedPacket()
        {
            var m = new MeshData();
            SolidShapes.ChamferBox(Tint(m, new Rgb(0.78f, 0.70f, 0.40f)), 0f, -0.05f, 0f, 0.07f, 0.1f, 0.012f, 0.004f, 0.95f);
            SolidShapes.Box(Tint(m, k_DarkWood), WallFrame.World, -0.034f, 0.034f, 0.044f, 0.05f, -0.0062f, 0.0062f, 0.9f, true, false);
            var front = BackAt(-0.006f);
            SolidShapes.Box(Tint(m, k_Paper), front, -0.028f, 0.028f, -0.04f, 0.038f, 0f, 0.0008f, 1f, false, false);
            Decals.Logo(Tint(m, new Rgb(0.30f, 0.62f, 0.22f)), front, LogoShape.Sprout, 0f, 0.014f, 0.03f, 0.0012f, 1f);
            Decals.Text(Tint(m, k_DarkWood), front, Brands.SeedText, 0f, -0.02f, 0.0018f, 0.0012f, 1f);
            return Done(m);
        }

        /// <summary>A folded tobacco leaf 18 cm long on z (tip at +z) in the colour <paramref name="colour"/>: 8 triangles.</summary>
        public static MeshData Leaf(Rgb colour)
        {
            var m = new MeshData();
            Tint(m, colour);
            var tipBack = new Pt(0f, 0f, -0.09f);
            var tipFront = new Pt(0f, 0f, 0.09f);
            var left = new Pt(-0.035f, 0f, -0.03f);
            var right = new Pt(0.035f, 0f, -0.03f);
            var spine = new Pt(0f, 0.008f, 0f);
            var up = new Pt(0f, 1f, 0f);
            var down = new Pt(0f, -1f, 0f);
            SolidShapes.Face(m, up, false, 1f, tipBack, left, spine);
            SolidShapes.Face(m, up, false, 0.9f, spine, left, tipFront);
            SolidShapes.Face(m, up, false, 1.05f, tipBack, spine, right);
            SolidShapes.Face(m, up, false, 0.95f, spine, tipFront, right);
            SolidShapes.Face(m, down, false, 0.6f, tipBack, left, spine);
            SolidShapes.Face(m, down, false, 0.6f, spine, left, tipFront);
            SolidShapes.Face(m, down, false, 0.6f, tipBack, spine, right);
            SolidShapes.Face(m, down, false, 0.6f, spine, tipFront, right);
            return Done(m);
        }

        /// <summary>
        /// A jar of an additive, 28 cm tall on y with its middle at the origin: coloured contents, a rounded shoulder, a metal lid and a
        /// cream label with a logo and <paramref name="label"/> on the +z and -z sides.
        /// </summary>
        public static MeshData Jar(Rgb contents, string label, LogoShape logo)
        {
            var m = new MeshData();
            const float r = 0.14f;
            PartShapes.Drum(Tint(m, contents), PartShapes.AlongY, 0f, 0f, -0.14f, 0.09f, r, r, 12, 1f, true, false);
            PartShapes.Drum(Tint(m, new Rgb(0.74f, 0.82f, 0.82f)), PartShapes.AlongY, 0f, 0f, 0.09f, 0.125f, r, r * 0.68f, 12, 1f, false, false);
            PartShapes.Drum(Tint(m, new Rgb(0.74f, 0.82f, 0.82f)), PartShapes.AlongY, 0f, 0f, 0.125f, 0.14f, r * 0.68f, r * 0.68f, 12, 1f, false, false);
            PartShapes.Drum(Tint(m, Rgb.Steel), PartShapes.AlongY, 0f, 0f, 0.13f, 0.16f, r * 0.74f, r * 0.72f, 12, 1f, false, true);
            PartShapes.Drum(Tint(m, Rgb.Chrome), PartShapes.AlongY, 0f, 0f, 0.14f, 0.146f, r * 0.77f, r * 0.77f, 12, 1f, false, false);
            PartShapes.Drum(Tint(m, k_Paper), PartShapes.AlongY, 0f, 0f, -0.09f, 0.03f, r * 1.015f, r * 1.015f, 12, 1f, false, false);
            foreach (var facing in new[] { (float)Math.PI * 0.5f, -(float)Math.PI * 0.5f })
            {
                Tint(m, k_DarkWood);
                Decals.TextAround(m, 0f, -0.045f, 0f, r * 1.015f, facing, label, 0.0075f, 0.002f, 1f);
                var plane = facing > 0f ? FrontAt(r * 1.015f) : BackAt(-r * 1.015f);
                Decals.Logo(Tint(m, Rgb.Red), plane, logo, 0f, 0.005f, 0.04f, 0.0008f, 1f);
            }

            return Done(m);
        }

        /// <summary>
        /// The blending bowl, 60 cm wide and 20 cm high on y, open at the top: a clay wall, a lit rim, an inner wall and a mound of tobacco.
        /// </summary>
        public static MeshData Bowl()
        {
            var m = new MeshData();
            const int sides = 12;
            PartShapes.Drum(Tint(m, new Rgb(0.56f, 0.46f, 0.36f)), PartShapes.AlongY, 0f, 0f, -0.1f, 0.1f, 0.2f, 0.3f, sides, 1f, true, false);
            var rim = new Pt[sides];
            var wallTop = new Pt[sides];
            var wallBottom = new Pt[sides];
            var floor = new Pt[sides];
            for (var i = 0; i < sides; i++)
            {
                var a = i * 2f * (float)Math.PI / sides;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                rim[i] = new Pt(c * 0.3f, 0.1f, s * 0.3f);
                wallTop[i] = new Pt(c * 0.285f, 0.1f, s * 0.285f);
                wallBottom[i] = new Pt(c * 0.19f, -0.07f, s * 0.19f);
                floor[i] = wallBottom[i];
            }

            var above = new Pt(0f, 1f, 0f);
            var axis = new Pt(0f, 0.02f, 0f);
            Tint(m, new Rgb(0.72f, 0.62f, 0.50f));
            for (var i = 0; i < sides; i++)
            {
                var j = (i + 1) % sides;
                SolidShapes.Face(m, above, false, 1.1f, rim[i], rim[j], wallTop[j], wallTop[i]);
            }

            Tint(m, new Rgb(0.42f, 0.33f, 0.25f));
            for (var i = 0; i < sides; i++)
            {
                var j = (i + 1) % sides;
                SolidShapes.Face(m, axis, false, 0.8f, wallTop[i], wallTop[j], wallBottom[j], wallBottom[i]);
            }

            SolidShapes.Face(m, above, false, 0.7f, floor);
            PartShapes.Drum(Tint(m, k_Tobacco), PartShapes.AlongY, 0f, 0f, -0.07f, 0.07f, 0.19f, 0.08f, 8, 1f, false, true);
            return Done(m);
        }

        /// <summary>A 12 cl beer can of the Ursul Brun brand, 12 cm tall on y: ribbed rims, a pull tab, the bear and the name round the front (-z).</summary>
        public static MeshData BeerCan()
        {
            var m = new MeshData();
            var brand = Brands.UrsulBrun;
            const float r = 0.033f;
            PartShapes.Drum(Tint(m, Rgb.Chrome), PartShapes.AlongY, 0f, 0f, -0.06f, -0.052f, r * 0.8f, r, 12, 1f, true, false);
            PartShapes.Drum(Tint(m, brand.Primary), PartShapes.AlongY, 0f, 0f, -0.052f, 0.04f, r, r, 12, 1f, false, false);
            PartShapes.Drum(Tint(m, Rgb.Chrome), PartShapes.AlongY, 0f, 0f, 0.04f, 0.052f, r, r * 0.88f, 12, 1f, false, false);
            PartShapes.Drum(Tint(m, Rgb.Chrome), PartShapes.AlongY, 0f, 0f, 0.052f, 0.058f, r * 0.88f, r * 0.82f, 12, 1f, false, true);
            SolidShapes.Box(Tint(m, k_Foil), WallFrame.World, -0.009f, 0.009f, 0.058f, 0.0605f, -0.004f, 0.012f, 1f, true, false);
            var facing = -(float)Math.PI * 0.5f;
            Tint(m, brand.Secondary);
            Decals.TextAround(m, 0f, 0f, 0f, r, facing, brand.Lines[0], 0.0024f, 0.0004f, 1f);
            Decals.TextAround(m, 0f, -0.02f, 0f, r, facing, brand.Lines[1], 0.0024f, 0.0004f, 1f);
            Decals.Logo(Tint(m, brand.Accent), BackAt(-r), brand.Logo, 0f, 0.026f, 0.026f, 0.0008f, 1f);
            return Done(m);
        }

        /// <summary>A 60 x 40 x 60 cm wooden crate with three slats a side, corner posts, a lid, and a stencil and arrow on the -z and +z sides.</summary>
        public static MeshData Crate(string stencil)
        {
            var m = new MeshData();
            SolidShapes.Box(Tint(m, k_DarkWood), WallFrame.World, -0.28f, 0.28f, -0.19f, 0.19f, -0.28f, 0.28f, 0.8f, true, true);
            SolidShapes.ChamferBox(Tint(m, k_Wood), 0f, 0.18f, 0f, 0.62f, 0.03f, 0.62f, 0.01f, 1f);
            foreach (var sx in new[] { -1, 1 })
            {
                foreach (var sz in new[] { -1, 1 })
                {
                    SolidShapes.Box(Tint(m, k_Wood), WallFrame.World, sx * 0.27f, sx * 0.305f, -0.2f, 0.19f, sz * 0.27f, sz * 0.305f, 0.95f, true, true);
                }
            }

            var slats = new[] { new[] { -0.2f, -0.08f }, new[] { -0.07f, 0.05f }, new[] { 0.06f, 0.18f } };
            Tint(m, k_Wood);
            foreach (var slat in slats)
            {
                SolidShapes.Box(m, SideAt(-1, 0.3f), -0.25f, 0.25f, slat[0], slat[1], 0f, 0.015f, 0.9f, false, false);
                SolidShapes.Box(m, SideAt(1, 0.3f), -0.25f, 0.25f, slat[0], slat[1], 0f, 0.015f, 0.9f, false, false);
                SolidShapes.Box(m, FrontAt(0.3f), -0.25f, 0.25f, slat[0], slat[1], 0f, 0.015f, 1f, false, false);
                SolidShapes.Box(m, BackAt(-0.3f), -0.25f, 0.25f, slat[0], slat[1], 0f, 0.015f, 1f, false, false);
            }

            foreach (var frame in new[] { FrontAt(0.315f), BackAt(-0.315f) })
            {
                Decals.Text(Tint(m, Rgb.Cream), frame, stencil, 0f, -0.04f, 0.02f, 0.004f, 1f);
                Decals.Logo(Tint(m, Rgb.Cream), frame, LogoShape.ArrowUp, 0f, 0.115f, 0.09f, 0.004f, 1f);
            }

            return Done(m);
        }
    }
}
