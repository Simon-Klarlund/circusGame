using System;
using CircusGame.Character;
using CircusGame.World;

namespace CircusGame.Art
{
    /// <summary>
    /// Round building blocks for vehicles and items (#450) on top of <see cref="SolidShapes"/>: drums (wheels, lamps, cans) along any axis,
    /// tyres with a tread, and the flared lip over a wheel arch. Flat shaded like the rest of the solids, every face looks outwards.
    /// </summary>
    public static class PartShapes
    {
        /// <summary>A frame whose out axis is world +x: u is z and v is y.</summary>
        public static readonly WallFrame AlongX = new WallFrame(new Pt(0f, 0f, 0f), new Pt(0f, 0f, 1f), new Pt(0f, 1f, 0f), new Pt(1f, 0f, 0f));

        /// <summary>A frame whose out axis is world +y: u is x and v is z.</summary>
        public static readonly WallFrame AlongY = new WallFrame(new Pt(0f, 0f, 0f), new Pt(1f, 0f, 0f), new Pt(0f, 0f, 1f), new Pt(0f, 1f, 0f));

        /// <summary>A frame whose out axis is world +z: u is x and v is y.</summary>
        public static readonly WallFrame AlongZ = WallFrame.World;

        /// <summary>
        /// A drum (or cone frustum) round the axis through (u, v) in the frame, from height <paramref name="w0"/> with radius
        /// <paramref name="r0"/> to <paramref name="w1"/> with <paramref name="r1"/>: <c>2 x segments</c> side triangles and <c>segments - 2</c> per cap.
        /// </summary>
        public static void Drum(MeshData m, WallFrame f, float u, float v, float w0, float w1, float r0, float r1, int segments, float shade,
            bool cap0 = true, bool cap1 = true)
        {
            var inside = f.At(u, v, (w0 + w1) * 0.5f);
            var lo = new Pt[segments];
            var hi = new Pt[segments];
            for (var i = 0; i < segments; i++)
            {
                var a = i * 2f * (float)Math.PI / segments;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                lo[i] = f.At(u + c * r0, v + s * r0, w0);
                hi[i] = f.At(u + c * r1, v + s * r1, w1);
            }

            for (var i = 0; i < segments; i++)
            {
                var j = (i + 1) % segments;
                var mid = (i + 0.5f) * 2f * (float)Math.PI / segments;
                SolidShapes.Face(m, inside, true, shade * (0.78f + 0.22f * ((float)Math.Sin(mid) * 0.5f + 0.5f)), lo[i], lo[j], hi[j], hi[i]);
            }

            if (cap1)
            {
                SolidShapes.Face(m, inside, true, Math.Min(1f, shade + 0.1f), hi);
            }

            if (cap0)
            {
                SolidShapes.Face(m, inside, true, shade * 0.7f, lo);
            }
        }

        /// <summary>
        /// A tyre standing on its side with its axle along x at (cx, cy, cz): a flat sidewall each side and a tread whose blocks alternate
        /// between full radius and 5 % less (<paramref name="segments"/> must be even), the gaps darker. Triangles:
        /// <c>6 x segments + 4 x segments + 2 x (segments - 2)</c>.
        /// </summary>
        public static void Tyre(MeshData m, float cx, float cy, float cz, float radius, float width, int segments, float shade)
        {
            var half = width * 0.5f;
            var inside = new Pt(cx, cy, cz);
            Pt At(float angle, float r, float dx) => AlongX.At(cz + (float)Math.Cos(angle) * r, cy + (float)Math.Sin(angle) * r, cx + dx);
            float Angle(int i) => i * 2f * (float)Math.PI / segments;
            float TreadRadius(int i) => i % 2 == 0 ? radius : radius * 0.95f;
            var wall = radius * 0.8f;
            for (var i = 0; i < segments; i++)
            {
                var j = i + 1;
                float a = Angle(i), b = Angle(j);
                var t = TreadRadius(i);
                var tread = i % 2 == 0 ? 1f : 0.72f;
                var lit = 0.82f + 0.18f * (float)Math.Sin((a + b) * 0.5f);
                SolidShapes.Face(m, inside, true, shade * tread * lit, At(a, t, -half * 0.62f), At(b, t, -half * 0.62f), At(b, t, half * 0.62f), At(a, t, half * 0.62f));
                SolidShapes.Face(m, inside, true, shade * 0.9f * lit, At(a, wall, -half), At(b, wall, -half), At(b, t, -half * 0.62f), At(a, t, -half * 0.62f));
                SolidShapes.Face(m, inside, true, shade * 0.9f * lit, At(a, wall, half), At(b, wall, half), At(b, t, half * 0.62f), At(a, t, half * 0.62f));

                // Where a raised block meets a gap, close the step: one quad across the tread and a triangle on each shoulder.
                var raisedMid = i % 2 == 0 ? (a + b) * 0.5f : b + (b - a) * 0.5f;
                var block = At(raisedMid, radius * 0.9f, 0f);
                float hi = radius, lo = radius * 0.95f;
                SolidShapes.Face(m, block, true, shade * 0.7f, At(b, lo, -half * 0.62f), At(b, hi, -half * 0.62f), At(b, hi, half * 0.62f), At(b, lo, half * 0.62f));
                SolidShapes.Face(m, block, true, shade * 0.7f, At(b, wall, -half), At(b, hi, -half * 0.62f), At(b, lo, -half * 0.62f));
                SolidShapes.Face(m, block, true, shade * 0.7f, At(b, wall, half), At(b, lo, half * 0.62f), At(b, hi, half * 0.62f));
            }

            var left = new Pt[segments];
            var right = new Pt[segments];
            for (var i = 0; i < segments; i++)
            {
                left[i] = At(Angle(i), wall, -half);
                right[i] = At(Angle(i), wall, half);
            }

            SolidShapes.Face(m, inside, true, shade * 0.85f, left);
            SolidShapes.Face(m, inside, true, shade * 0.85f, right);
        }

        /// <summary>
        /// The flared lip over a wheel arch on the side <paramref name="side"/> (-1 or 1): a strip <paramref name="lipWidth"/> wide that stands
        /// <paramref name="lipOut"/> out from the body face at |x| = <paramref name="x0"/> and follows the top half circle of
        /// <paramref name="radius"/> round the wheel centre (cy, cz). 6 triangles per segment.
        /// </summary>
        public static void ArchLip(MeshData m, int side, float x0, float cy, float cz, float radius, float lipOut, float lipWidth, int segments, float shade)
        {
            float xa = side * x0, xb = side * (x0 + lipOut);
            for (var i = 0; i < segments; i++)
            {
                float a0 = i * (float)Math.PI / segments, a1 = (i + 1) * (float)Math.PI / segments;
                Pt P(float x, float a, float r) => new Pt(x, cy + (float)Math.Sin(a) * r, cz + (float)Math.Cos(a) * r);
                float ri = radius, ro = radius + lipWidth;
                var inside = new Pt((xa + xb) * 0.5f, cy + (float)Math.Sin((a0 + a1) * 0.5f) * (ri + ro) * 0.5f, cz + (float)Math.Cos((a0 + a1) * 0.5f) * (ri + ro) * 0.5f);
                var lit = 0.9f + 0.1f * (float)Math.Sin((a0 + a1) * 0.5f);
                SolidShapes.Face(m, inside, true, shade * lit * 1.05f, P(xa, a0, ro), P(xb, a0, ro), P(xb, a1, ro), P(xa, a1, ro));
                SolidShapes.Face(m, inside, true, shade * lit, P(xb, a0, ri), P(xb, a1, ri), P(xb, a1, ro), P(xb, a0, ro));
                SolidShapes.Face(m, inside, true, shade * lit * 0.6f, P(xa, a0, ri), P(xa, a1, ri), P(xb, a1, ri), P(xb, a0, ri));
            }
        }
    }
}
