using System;
using CircusGame.Character;
using CircusGame.World;

namespace CircusGame.Art
{
    /// <summary>The simple shapes a fictional brand logo is made of (#450). Every one is flat polygons, drawn in the current tint.</summary>
    public enum LogoShape
    {
        Diamond,
        Star,
        Mountains,
        Wave,
        Ring,
        Bear,
        Sprout,
        ArrowUp,
    }

    /// <summary>
    /// Flat lettering and logos as quads standing a hair off a surface (#450): text from <see cref="BlockFont"/> with the pixels of a row
    /// merged into one quad, logo shapes from a few polygons. They are plain geometry in the current <see cref="MeshData.SetTint"/> colour,
    /// so a logo needs no texture. u runs right, v up and w out of the surface in the <see cref="WallFrame"/>; every face looks outwards.
    /// </summary>
    public static class Decals
    {
        /// <summary>One flat rectangle on the frame, looking outwards.</summary>
        public static void Quad(MeshData m, WallFrame f, float u0, float u1, float v0, float v1, float w, float shade) =>
            SolidShapes.Face(m, f.At((u0 + u1) * 0.5f, (v0 + v1) * 0.5f, w + 1f), false, shade, f.At(u0, v0, w), f.At(u1, v0, w), f.At(u1, v1, w), f.At(u0, v1, w));

        /// <summary>
        /// Writes <paramref name="text"/> centred on (u, v), <paramref name="px"/> metres per font pixel, at height <paramref name="w"/>.
        /// Returns the number of quads, so a test can keep lettering within its budget.
        /// </summary>
        public static int Text(MeshData m, WallFrame f, string text, float u, float v, float px, float w, float shade)
        {
            var quads = 0;
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            if (f.IsMirrored)
            {
                f = f.Readable;
                u = -u;
            }

            var left = u - BlockFont.WidthInPixels(text) * px * 0.5f;
            for (var i = 0; i < text.Length; i++)
            {
                var folded = BlockFont.Fold(text[i], out var mark);
                var rows = BlockFont.Glyph(folded);
                var cell = left + i * (BlockFont.GlyphWidth + 1) * px;
                for (var r = 0; r < BlockFont.GlyphHeight; r++)
                {
                    var rowTop = v + (3 - r) * px;
                    var c = 0;
                    while (c < BlockFont.GlyphWidth)
                    {
                        if (rows[r][c] != '#')
                        {
                            c++;
                            continue;
                        }

                        var start = c;
                        while (c < BlockFont.GlyphWidth && rows[r][c] == '#')
                        {
                            c++;
                        }

                        Quad(m, f, cell + start * px, cell + c * px, rowTop - px, rowTop, w, shade);
                        quads++;
                    }
                }

                if (mark != 0)
                {
                    var markTop = mark > 0 ? v + 4f * px : v - 2f * px;
                    Quad(m, f, cell + px, cell + 2f * px, markTop - px, markTop, w, shade);
                    quads++;
                }
            }

            return quads;
        }

        /// <summary>
        /// Writes <paramref name="text"/> round an upright cylinder (a can, a jar) centred on (cx, cz) with the given radius, middle at height
        /// <paramref name="y"/>, facing the direction <paramref name="facing"/> (radians, 0 = +x, counter-clockwise from above). Each font pixel is
        /// <paramref name="px"/> metres wide and high. Returns the quad count.
        /// </summary>
        public static int TextAround(MeshData m, float cx, float y, float cz, float radius, float facing, string text, float px, float lift, float shade)
        {
            var quads = 0;
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            var step = px / radius;
            var total = BlockFont.WidthInPixels(text);
            var r = radius + lift;
            for (var i = 0; i < text.Length; i++)
            {
                var folded = BlockFont.Fold(text[i], out var mark);
                var rows = BlockFont.Glyph(folded);
                for (var row = 0; row < BlockFont.GlyphHeight; row++)
                {
                    for (var c = 0; c < BlockFont.GlyphWidth; c++)
                    {
                        if (rows[row][c] == '#')
                        {
                            Cell(m, cx, cz, r, facing, (i * (BlockFont.GlyphWidth + 1) + c) - total * 0.5f, step, y + (3 - row) * px, px, shade);
                            quads++;
                        }
                    }
                }

                if (mark != 0)
                {
                    Cell(m, cx, cz, r, facing, (i * (BlockFont.GlyphWidth + 1) + 1) - total * 0.5f, step, mark > 0 ? y + 4f * px : y - 2f * px, px, shade);
                    quads++;
                }
            }

            return quads;
        }

        // One pixel on a cylinder: the viewer's right is the direction of rising angle (Out x Up in Unity), so column k sits at facing + k * step.
        static void Cell(MeshData m, float cx, float cz, float r, float facing, float column, float step, float top, float px, float shade)
        {
            var a0 = facing + column * step;
            var a1 = facing + (column + 1f) * step;
            Pt P(float a, float y) => new Pt(cx + (float)Math.Cos(a) * r, y, cz + (float)Math.Sin(a) * r);
            SolidShapes.Face(m, new Pt(cx, top - px * 0.5f, cz), true, shade, P(a0, top - px), P(a1, top - px), P(a1, top), P(a0, top));
        }

        /// <summary>A brand logo centred on (u, v), about <paramref name="size"/> metres across, at height <paramref name="w"/>.</summary>
        public static void Logo(MeshData m, WallFrame f, LogoShape shape, float u, float v, float size, float w, float shade)
        {
            if (f.IsMirrored)
            {
                f = f.Readable;
                u = -u;
            }

            void Poly(params float[] uv)
            {
                var pts = new Pt[uv.Length / 2];
                for (var i = 0; i < pts.Length; i++)
                {
                    pts[i] = f.At(u + uv[i * 2] * size, v + uv[i * 2 + 1] * size, w);
                }

                SolidShapes.Face(m, f.At(u, v, w + 1f), false, shade, pts);
            }

            void Blob(float cu, float cv, float radius, int sides)
            {
                var uv = new float[sides * 2];
                for (var i = 0; i < sides; i++)
                {
                    var a = i * 2f * (float)Math.PI / sides;
                    uv[i * 2] = cu + (float)Math.Cos(a) * radius;
                    uv[i * 2 + 1] = cv + (float)Math.Sin(a) * radius;
                }

                Poly(uv);
            }

            switch (shape)
            {
                case LogoShape.Diamond:
                    Poly(0f, -0.5f, 0.4f, 0f, 0f, 0.5f, -0.4f, 0f);
                    break;
                case LogoShape.Star:
                    Poly(0f, -0.5f, 0.14f, 0f, 0f, 0.5f, -0.14f, 0f);
                    Poly(-0.5f, 0f, 0f, -0.14f, 0.5f, 0f, 0f, 0.14f);
                    break;
                case LogoShape.Mountains:
                    Poly(-0.5f, -0.35f, 0.3f, -0.35f, -0.1f, 0.4f);
                    Poly(0f, -0.35f, 0.5f, -0.35f, 0.25f, 0.05f);
                    break;
                case LogoShape.Wave:
                    for (var s = 0; s < 3; s++)
                    {
                        var y = (1 - s) * 0.3f;
                        for (var k = 0; k < 4; k++)
                        {
                            var x0 = -0.5f + k * 0.25f;
                            var x1 = x0 + 0.25f;
                            var y0 = y + (k % 2 == 0 ? -0.06f : 0.06f);
                            var y1 = y + (k % 2 == 0 ? 0.06f : -0.06f);
                            Poly(x0, y0 - 0.06f, x1, y1 - 0.06f, x1, y1 + 0.06f, x0, y0 + 0.06f);
                        }
                    }

                    break;
                case LogoShape.Ring:
                    for (var i = 0; i < 8; i++)
                    {
                        var a0 = i * (float)Math.PI / 4f;
                        var a1 = (i + 1) * (float)Math.PI / 4f;
                        Poly((float)Math.Cos(a0) * 0.5f, (float)Math.Sin(a0) * 0.5f, (float)Math.Cos(a1) * 0.5f, (float)Math.Sin(a1) * 0.5f,
                            (float)Math.Cos(a1) * 0.3f, (float)Math.Sin(a1) * 0.3f, (float)Math.Cos(a0) * 0.3f, (float)Math.Sin(a0) * 0.3f);
                    }

                    break;
                case LogoShape.Bear:
                    Blob(0f, -0.08f, 0.34f, 8);
                    Blob(-0.28f, 0.28f, 0.14f, 6);
                    Blob(0.28f, 0.28f, 0.14f, 6);
                    break;
                case LogoShape.Sprout:
                    Poly(-0.05f, -0.5f, 0.05f, -0.5f, 0.05f, 0.05f, -0.05f, 0.05f);
                    Poly(-0.02f, 0f, -0.24f, 0.08f, -0.48f, 0.26f, -0.2f, 0.4f);
                    Poly(0.02f, 0f, 0.24f, 0.08f, 0.48f, 0.26f, 0.2f, 0.4f);
                    break;
                case LogoShape.ArrowUp:
                    Poly(-0.38f, 0.05f, 0.38f, 0.05f, 0f, 0.5f);
                    Poly(-0.13f, -0.5f, 0.13f, -0.5f, 0.13f, 0.05f, -0.13f, 0.05f);
                    break;
            }
        }
    }
}
