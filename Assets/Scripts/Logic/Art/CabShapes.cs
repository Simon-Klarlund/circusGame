using System;
using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.World;

namespace CircusGame.Art
{
    /// <summary>One straight stitch line, in the (u, v) of a frame.</summary>
    public readonly struct QuiltSegment
    {
        public readonly float U0, V0, U1, V1;

        public QuiltSegment(float u0, float v0, float u1, float v1)
        {
            U0 = u0;
            V0 = v0;
            U1 = u1;
            V1 = v1;
        }
    }

    /// <summary>
    /// Shape helpers for the inside of the truck cab (#452) on top of <see cref="SolidShapes"/>: frames that read the right way round in
    /// Unity, a round-section ring (steering wheel, horn ring), diamond quilting and worn patches. Engine-free.
    /// </summary>
    /// <remarks>
    /// Handedness: Unity is left-handed, so for a viewer looking at a face from outside, the viewer's right is <c>Out x Up</c>. The frames
    /// here follow that, so lettering made with <see cref="Decals.Text"/> reads left to right for the person in the cab. (The older frames in
    /// <see cref="Frames"/> use the right-handed rule; <see cref="Decals"/> and the caravan lettering detect that through
    /// <see cref="WallFrame.IsMirrored"/> and read correctly on both.)
    /// </remarks>
    public static class CabShapes
    {
        /// <summary>
        /// A plate seen from the driver's seat, leaning back <paramref name="tiltDegrees"/> from upright (0 = a vertical face looking back at
        /// the driver, 90 = a face looking straight up). u runs along +x, v up the plate, w towards the driver.
        /// </summary>
        public static WallFrame Tilted(Pt centre, float tiltDegrees)
        {
            var t = tiltDegrees * (float)Math.PI / 180f;
            float c = (float)Math.Cos(t), s = (float)Math.Sin(t);
            return new WallFrame(centre, new Pt(1f, 0f, 0f), new Pt(0f, c, s), new Pt(0f, s, -c));
        }

        /// <summary>The upright face at <paramref name="z"/> that looks back at the driver (the dashboard front). u runs along +x.</summary>
        public static WallFrame DashFace(float z) => Tilted(new Pt(0f, 0f, z), 0f);

        /// <summary>
        /// The inside of a cab door on <paramref name="side"/> (-1 left, 1 right) at |x| = <paramref name="x"/>, looking into the cab.
        /// u runs along <c>-side * z</c> (so towards the cab's front on the left door and towards the back on the right door seen by someone inside).
        /// </summary>
        public static WallFrame DoorInside(int side, float x) => new WallFrame(new Pt(side * x, 0f, 0f), new Pt(0f, 0f, -side), new Pt(0f, 1f, 0f), new Pt(-side, 0f, 0f));

        /// <summary>
        /// A ring with a round (<paramref name="sides"/>-sided) section lying flat round the y axis at <paramref name="centre"/>:
        /// <c>segments x sides x 2</c> triangles. A steering wheel rim or a horn ring.
        /// </summary>
        public static void Torus(MeshData m, Pt centre, float radius, float tube, int segments, int sides, float shade)
        {
            Pt P(int i, int k)
            {
                var a = i * 2f * (float)Math.PI / segments;
                var b = k * 2f * (float)Math.PI / sides;
                var r = radius + tube * (float)Math.Cos(b);
                return new Pt(centre.X + (float)Math.Cos(a) * r, centre.Y + tube * (float)Math.Sin(b), centre.Z + (float)Math.Sin(a) * r);
            }

            for (var i = 0; i < segments; i++)
            {
                var j = i + 1;
                var mid = (i + 0.5f) * 2f * (float)Math.PI / segments;
                var inside = new Pt(centre.X + (float)Math.Cos(mid) * radius, centre.Y, centre.Z + (float)Math.Sin(mid) * radius);
                for (var k = 0; k < sides; k++)
                {
                    var n = k + 1;
                    var lit = 0.82f + 0.18f * ((float)Math.Sin((k + 0.5f) * 2f * (float)Math.PI / sides) * 0.5f + 0.5f);
                    SolidShapes.Face(m, inside, true, Math.Min(1f, shade * lit), P(i, k), P(j, k), P(j, n), P(i, n));
                }
            }
        }

        /// <summary>
        /// The stitch lines of a quilted panel: diagonals both ways, <paramref name="pitch"/> apart (measured along u), clipped to the
        /// rectangle, so the pillows between them are diamonds.
        /// </summary>
        public static List<QuiltSegment> QuiltLines(float u0, float u1, float v0, float v1, float pitch)
        {
            var lines = new List<QuiltSegment>();
            if (pitch <= 0f || u1 <= u0 || v1 <= v0)
            {
                return lines;
            }

            // v - u = c, rising to the right.
            for (var c = (float)Math.Ceiling((v0 - u1) / pitch) * pitch; c <= v1 - u0; c += pitch)
            {
                float a = Math.Max(u0, v0 - c), b = Math.Min(u1, v1 - c);
                if (b - a > 0.001f)
                {
                    lines.Add(new QuiltSegment(a, a + c, b, b + c));
                }
            }

            // v + u = c, falling to the right.
            for (var c = (float)Math.Ceiling((v0 + u0) / pitch) * pitch; c <= v1 + u1; c += pitch)
            {
                float a = Math.Max(u0, c - v1), b = Math.Min(u1, c - v0);
                if (b - a > 0.001f)
                {
                    lines.Add(new QuiltSegment(a, c - a, b, c - b));
                }
            }

            return lines;
        }

        /// <summary>Draws <see cref="QuiltLines"/> as thin flat strips <paramref name="thick"/> wide, <paramref name="w"/> out of the frame. Returns the strip count.</summary>
        public static int Stitches(MeshData m, WallFrame f, float u0, float u1, float v0, float v1, float pitch, float w, float thick, float shade)
        {
            var lines = QuiltLines(u0, u1, v0, v1, pitch);
            foreach (var s in lines)
            {
                float du = s.U1 - s.U0, dv = s.V1 - s.V0;
                var len = (float)Math.Sqrt(du * du + dv * dv);
                float nu = -dv / len * thick * 0.5f, nv = du / len * thick * 0.5f;
                SolidShapes.Face(m, f.At((s.U0 + s.U1) * 0.5f, (s.V0 + s.V1) * 0.5f, w + 1f), false, shade,
                    f.At(s.U0 - nu, s.V0 - nv, w), f.At(s.U1 - nu, s.V1 - nv, w), f.At(s.U1 + nu, s.V1 + nv, w), f.At(s.U0 + nu, s.V0 + nv, w));
            }

            return lines.Count;
        }

        /// <summary>
        /// Worn spots on a panel: <paramref name="count"/> flat hexagon blobs (an <paramref name="outer"/> one with a smaller <paramref name="inner"/>
        /// one on it, so bare metal shows a rust rim) inside the rectangle, 4 triangles each, always the same for a <paramref name="seed"/>.
        /// The tint is set by this call (and left on <paramref name="inner"/>).
        /// </summary>
        public static void Patches(MeshData m, WallFrame f, float u0, float u1, float v0, float v1, int count, float size, float w, Rgb outer, Rgb inner, uint seed)
        {
            var random = seed * 2654435761u + 12345u;
            float Next()
            {
                random = random * 1664525u + 1013904223u;
                return (random >> 8) / 16777216f;
            }

            for (var n = 0; n < count; n++)
            {
                var a = size * (0.55f + 0.45f * Next());
                var b = a * (0.45f + 0.4f * Next());
                var turn = Next() * (float)Math.PI;
                var cu = u0 + a + (u1 - u0 - 2f * a) * Next();
                var cv = v0 + a + (v1 - v0 - 2f * a) * Next();
                Blob(m.SetTint(outer.R, outer.G, outer.B), f, cu, cv, a, b, turn, w, 0.95f);
                Blob(m.SetTint(inner.R, inner.G, inner.B), f, cu, cv, a * 0.62f, b * 0.5f, turn, w + 0.002f, 0.88f);
            }
        }

        static void Blob(MeshData m, WallFrame f, float cu, float cv, float a, float b, float turn, float w, float shade)
        {
            float ct = (float)Math.Cos(turn), st = (float)Math.Sin(turn);
            var poly = new Pt[6];
            for (var k = 0; k < 6; k++)
            {
                var t = k * (float)Math.PI / 3f;
                float x = (float)Math.Cos(t) * a, y = (float)Math.Sin(t) * b;
                poly[k] = f.At(cu + x * ct - y * st, cv + x * st + y * ct, w);
            }

            SolidShapes.Face(m, f.At(cu, cv, w + 1f), false, shade, poly);
        }
    }
}
