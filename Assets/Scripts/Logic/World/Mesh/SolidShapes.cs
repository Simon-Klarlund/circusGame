using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>A point in metres (engine-free stand-in for a vector).</summary>
    public readonly struct Pt
    {
        public readonly float X, Y, Z;

        public Pt(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Pt operator +(Pt a, Pt b) => new Pt(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Pt operator -(Pt a, Pt b) => new Pt(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Pt operator *(Pt a, float s) => new Pt(a.X * s, a.Y * s, a.Z * s);
    }

    /// <summary>
    /// A flat wall seen from outside: <see cref="At"/> turns (u across to the right, v up, w out of the wall) into a point, so a
    /// window or buttress is written once and mounted on any side of a building.
    /// </summary>
    public readonly struct WallFrame
    {
        public readonly Pt Origin, Right, Up, Out;

        public WallFrame(Pt origin, Pt right, Pt up, Pt outward)
        {
            Origin = origin;
            Right = right;
            Up = up;
            Out = outward;
        }

        public Pt At(float u, float v, float w) => Origin + Right * u + Up * v + Out * w;

        /// <summary>
        /// True when <see cref="Right"/> is not the viewer's right. Unity is left-handed, so a viewer outside a face sees Out x Up on their
        /// right; the wall frames in this file and <c>Frames</c> use the opposite rule, so u runs right to left for the viewer. Their
        /// placements are kept (callers compute u from world positions); lettering and logos call <see cref="Readable"/> instead.
        /// </summary>
        public bool IsMirrored => Right.X * (Out.Y * Up.Z - Out.Z * Up.Y) + Right.Y * (Out.Z * Up.X - Out.X * Up.Z) + Right.Z * (Out.X * Up.Y - Out.Y * Up.X) < 0f;

        /// <summary>This frame with u running along the viewer's right (same origin, up and out). Negate every u you pass when <see cref="IsMirrored"/>.</summary>
        public WallFrame Readable => IsMirrored ? new WallFrame(Origin, Right * -1f, Up, Out) : this;

        /// <summary>Plain world axes, ground at y = 0 (the frame of a free-standing box).</summary>
        public static readonly WallFrame World = new WallFrame(new Pt(0f, 0f, 0f), new Pt(1f, 0f, 0f), new Pt(0f, 1f, 0f), new Pt(0f, 0f, 1f));

        /// <summary>The front (+Z) wall of a building centred on the origin.</summary>
        public static WallFrame FrontWall(float depth) => new WallFrame(new Pt(0f, 0f, depth * 0.5f), new Pt(1f, 0f, 0f), new Pt(0f, 1f, 0f), new Pt(0f, 0f, 1f));

        /// <summary>The back (-Z) wall.</summary>
        public static WallFrame BackWall(float depth) => new WallFrame(new Pt(0f, 0f, -depth * 0.5f), new Pt(-1f, 0f, 0f), new Pt(0f, 1f, 0f), new Pt(0f, 0f, -1f));

        /// <summary>The left (-X) wall; u runs along +Z.</summary>
        public static WallFrame LeftWall(float width) => new WallFrame(new Pt(-width * 0.5f, 0f, 0f), new Pt(0f, 0f, 1f), new Pt(0f, 1f, 0f), new Pt(-1f, 0f, 0f));

        /// <summary>The right (+X) wall; u runs along -Z.</summary>
        public static WallFrame RightWall(float width) => new WallFrame(new Pt(width * 0.5f, 0f, 0f), new Pt(0f, 0f, -1f), new Pt(0f, 1f, 0f), new Pt(1f, 0f, 0f));
    }

    /// <summary>
    /// Flat-shaded building blocks for the stylised environment (#437): chamfered boxes, roofs, frames, awnings. Every face has its
    /// own vertices, so each plane keeps a hard normal and the chamfers catch the light. The vertex shade is the hand-painted look
    /// (<see cref="MeshData.Shades"/>, multiplied into the albedo by the same vertex-shade material the characters use). Winding is
    /// fixed per face from a reference point, so callers never reason about it. Solids are convex.
    /// </summary>
    public static class SolidShapes
    {
        /// <summary>
        /// Adds one convex polygon. With <paramref name="away"/> the face looks away from <paramref name="reference"/> (a point inside
        /// the solid); otherwise it looks towards it (a point out in front of the face).
        /// </summary>
        public static void Face(MeshData m, Pt reference, bool away, float shade, params Pt[] poly)
        {
            var n = poly.Length;
            float cx = 0f, cy = 0f, cz = 0f;
            foreach (var p in poly)
            {
                cx += p.X;
                cy += p.Y;
                cz += p.Z;
            }

            cx /= n;
            cy /= n;
            cz /= n;
            float nx = 0f, ny = 0f, nz = 0f;
            for (var i = 1; i < n - 1; i++)
            {
                var a = poly[i] - poly[0];
                var b = poly[i + 1] - poly[0];
                nx += a.Y * b.Z - a.Z * b.Y;
                ny += a.Z * b.X - a.X * b.Z;
                nz += a.X * b.Y - a.Y * b.X;
            }

            shade = Math.Max(0f, Math.Min(1f, shade));
            var dot = nx * (cx - reference.X) + ny * (cy - reference.Y) + nz * (cz - reference.Z);
            var flip = away ? dot < 0f : dot > 0f;
            var ids = new int[n];
            for (var k = 0; k < n; k++)
            {
                var p = poly[flip ? n - 1 - k : k];
                ids[k] = m.AddVertex(p.X, p.Y, p.Z, shade);
            }

            for (var k = 1; k < n - 1; k++)
            {
                m.AddTriangle(ids[0], ids[k], ids[k + 1]);
            }
        }

        /// <summary>A box in the frame's coordinates (u, v, w ranges); the back (w0) and bottom (v0) can be left out when hidden.</summary>
        public static void Box(MeshData m, WallFrame f, float u0, float u1, float v0, float v1, float w0, float w1, float shade,
            bool back = true, bool bottom = true)
        {
            var c = f.At((u0 + u1) * 0.5f, (v0 + v1) * 0.5f, (w0 + w1) * 0.5f);
            Face(m, c, true, shade, f.At(u0, v0, w1), f.At(u1, v0, w1), f.At(u1, v1, w1), f.At(u0, v1, w1));
            if (back)
            {
                Face(m, c, true, shade, f.At(u0, v0, w0), f.At(u1, v0, w0), f.At(u1, v1, w0), f.At(u0, v1, w0));
            }

            Face(m, c, true, shade, f.At(u0, v0, w0), f.At(u0, v0, w1), f.At(u0, v1, w1), f.At(u0, v1, w0));
            Face(m, c, true, shade, f.At(u1, v0, w0), f.At(u1, v0, w1), f.At(u1, v1, w1), f.At(u1, v1, w0));
            Face(m, c, true, shade * 1.1f, f.At(u0, v1, w0), f.At(u1, v1, w0), f.At(u1, v1, w1), f.At(u0, v1, w1));
            if (bottom)
            {
                Face(m, c, true, shade * 0.6f, f.At(u0, v0, w0), f.At(u1, v0, w0), f.At(u1, v0, w1), f.At(u0, v0, w1));
            }
        }

        /// <summary>Box centred on (<paramref name="cx"/>, <paramref name="cz"/>) standing on <paramref name="y0"/>, in world axes.</summary>
        public static void Block(MeshData m, float cx, float y0, float cz, float w, float h, float d, float shade, bool bottom = true) =>
            Box(m, WallFrame.World, cx - w * 0.5f, cx + w * 0.5f, y0, y0 + h, cz - d * 0.5f, cz + d * 0.5f, shade, true, bottom);

        /// <summary>
        /// A box whose vertical edges and top edges are cut by <paramref name="bevel"/>: 8 wall faces, 8 sloped faces, a top and a
        /// bottom, 44 triangles. The chamfers are the highlight.
        /// </summary>
        public static void ChamferBox(MeshData m, float cx, float y0, float cz, float w, float h, float d, float bevel, float shade)
        {
            var b = Math.Min(bevel, Math.Min(Math.Min(w, d) / 4.2f, h / 2.2f));
            float hw = w * 0.5f, hd = d * 0.5f;
            var yTop = y0 + h;
            var yEdge = yTop - b;
            var inside = new Pt(cx, y0 + h * 0.5f, cz);
            var low = Octagon(cx, y0, cz, hw, hd, b);
            var mid = Octagon(cx, yEdge, cz, hw, hd, b);
            var top = Octagon(cx, yTop, cz, hw - b, hd - b, b);
            for (var i = 0; i < 8; i++)
            {
                var j = (i + 1) % 8;
                var corner = i % 2 == 1;
                Face(m, inside, true, corner ? shade * 0.94f : shade, low[i], low[j], mid[j], mid[i]);
                Face(m, inside, true, Math.Min(1f, shade + 0.14f), mid[i], mid[j], top[j], top[i]);
            }

            Face(m, inside, true, Math.Min(1f, shade + 0.14f), top);
            Face(m, inside, true, shade * 0.6f, low);
        }

        // Front-left first, then along the front to the right, down the right side, back along the back and up the left side.
        static Pt[] Octagon(float cx, float y, float cz, float hw, float hd, float c) => new[]
        {
            new Pt(cx - hw + c, y, cz + hd), new Pt(cx + hw - c, y, cz + hd), new Pt(cx + hw, y, cz + hd - c), new Pt(cx + hw, y, cz - hd + c),
            new Pt(cx + hw - c, y, cz - hd), new Pt(cx - hw + c, y, cz - hd), new Pt(cx - hw, y, cz - hd + c), new Pt(cx - hw, y, cz + hd - c),
        };

        /// <summary>A rectangular frame round an opening, standing <paramref name="depth"/> proud of the wall: 16 triangles.</summary>
        public static void RingFrame(MeshData m, WallFrame f, float u, float v, float outerW, float outerH, float innerW, float innerH,
            float depth, float shade)
        {
            float ho = outerW * 0.5f, vo = outerH * 0.5f, hi = innerW * 0.5f, vi = innerH * 0.5f;
            var c = f.At(u, v, depth * 0.5f);
            Pt P(float du, float dv, float w) => f.At(u + du, v + dv, w);
            Face(m, c, true, shade, P(-ho, -vo, depth), P(ho, -vo, depth), P(hi, -vi, depth), P(-hi, -vi, depth));
            Face(m, c, true, shade * 1.1f, P(-ho, vo, depth), P(ho, vo, depth), P(hi, vi, depth), P(-hi, vi, depth));
            Face(m, c, true, shade, P(-ho, -vo, depth), P(-hi, -vi, depth), P(-hi, vi, depth), P(-ho, vo, depth));
            Face(m, c, true, shade, P(ho, -vo, depth), P(hi, -vi, depth), P(hi, vi, depth), P(ho, vo, depth));
            Face(m, c, true, shade * 0.8f, P(-ho, -vo, 0f), P(ho, -vo, 0f), P(ho, -vo, depth), P(-ho, -vo, depth));
            Face(m, c, true, shade * 1.1f, P(-ho, vo, 0f), P(ho, vo, 0f), P(ho, vo, depth), P(-ho, vo, depth));
            Face(m, c, true, shade * 0.9f, P(-ho, -vo, 0f), P(-ho, vo, 0f), P(-ho, vo, depth), P(-ho, -vo, depth));
            Face(m, c, true, shade * 0.9f, P(ho, -vo, 0f), P(ho, vo, 0f), P(ho, vo, depth), P(ho, -vo, depth));
        }

        /// <summary>A flat rectangle <paramref name="w"/> out from the wall, facing outwards (glass, a door leaf).</summary>
        public static void Pane(MeshData m, WallFrame f, float u, float v, float width, float height, float w, float shade)
        {
            float hu = width * 0.5f, hv = height * 0.5f;
            Face(m, f.At(u, v, -3f), true, shade, f.At(u - hu, v - hv, w), f.At(u + hu, v - hv, w), f.At(u + hu, v + hv, w), f.At(u - hu, v + hv, w));
        }

        /// <summary>A pointed-arch pane standing on (u, v0): straight sides up to 65 % of the height, then a point.</summary>
        public static void ArchPane(MeshData m, WallFrame f, float u, float v0, float width, float height, float w, float shade)
        {
            var hu = width * 0.5f;
            var shoulder = v0 + height * 0.65f;
            Face(m, f.At(u, v0, -3f), true, shade, f.At(u - hu, v0, w), f.At(u + hu, v0, w), f.At(u + hu, shoulder, w), f.At(u, v0 + height, w),
                f.At(u - hu, shoulder, w));
        }

        /// <summary>A round plate (clock face, rose window) <paramref name="depth"/> proud of the wall: <c>segments</c> - 2 + 2 x <c>segments</c> triangles.</summary>
        public static void Disc(MeshData m, WallFrame f, float u, float v, float radius, float depth, int segments, float shade)
        {
            var c = f.At(u, v, depth * 0.5f);
            var rim0 = new Pt[segments];
            var rim1 = new Pt[segments];
            for (var i = 0; i < segments; i++)
            {
                var a = i * 2f * (float)Math.PI / segments;
                float du = (float)Math.Cos(a) * radius, dv = (float)Math.Sin(a) * radius;
                rim0[i] = f.At(u + du, v + dv, 0f);
                rim1[i] = f.At(u + du, v + dv, depth);
            }

            Face(m, c, true, shade, rim1);
            for (var i = 0; i < segments; i++)
            {
                var j = (i + 1) % segments;
                Face(m, c, true, shade * 0.8f, rim0[i], rim0[j], rim1[j], rim1[i]);
            }
        }

        /// <summary>A four-sided pyramid standing on y0 (with a base), apex above the centre: 6 triangles.</summary>
        public static void Pyramid(MeshData m, float cx, float y0, float cz, float w, float d, float rise, float shade)
        {
            float hw = w * 0.5f, hd = d * 0.5f;
            var apex = new Pt(cx, y0 + rise, cz);
            var a = new Pt(cx - hw, y0, cz + hd);
            var b = new Pt(cx + hw, y0, cz + hd);
            var c = new Pt(cx + hw, y0, cz - hd);
            var e = new Pt(cx - hw, y0, cz - hd);
            var inside = new Pt(cx, y0 + rise * 0.2f, cz);
            Face(m, inside, true, shade, a, b, apex);
            Face(m, inside, true, shade * 0.9f, b, c, apex);
            Face(m, inside, true, shade * 0.8f, c, e, apex);
            Face(m, inside, true, shade * 0.9f, e, a, apex);
            Face(m, inside, true, shade * 0.5f, a, b, c, e);
        }

        /// <summary>A round column (a silo, a chimney shaft) standing on y0: <c>segments</c> side faces, a top and a bottom.</summary>
        public static void Cylinder(MeshData m, float cx, float y0, float cz, float radius, float height, int segments, float shade)
        {
            var inside = new Pt(cx, y0 + height * 0.5f, cz);
            var lo = new Pt[segments];
            var hi = new Pt[segments];
            for (var i = 0; i < segments; i++)
            {
                var a = i * 2f * (float)Math.PI / segments;
                float x = cx + (float)Math.Cos(a) * radius, z = cz + (float)Math.Sin(a) * radius;
                lo[i] = new Pt(x, y0, z);
                hi[i] = new Pt(x, y0 + height, z);
            }

            for (var i = 0; i < segments; i++)
            {
                var j = (i + 1) % segments;
                var mid = (i + 0.5f) * 2f * (float)Math.PI / segments;
                Face(m, inside, true, shade * (0.82f + 0.18f * (float)Math.Cos(mid)), lo[i], lo[j], hi[j], hi[i]);
            }

            Face(m, inside, true, Math.Min(1f, shade + 0.12f), hi);
            Face(m, inside, true, shade * 0.6f, lo);
        }

        /// <summary>A round cone standing on y0 with a base: <c>2 x segments - 2</c> triangles plus <c>segments</c>.</summary>
        public static void Cone(MeshData m, float cx, float y0, float cz, float radius, float rise, int segments, float shade)
        {
            var inside = new Pt(cx, y0 + rise * 0.2f, cz);
            var apex = new Pt(cx, y0 + rise, cz);
            var lo = new Pt[segments];
            for (var i = 0; i < segments; i++)
            {
                var a = i * 2f * (float)Math.PI / segments;
                lo[i] = new Pt(cx + (float)Math.Cos(a) * radius, y0, cz + (float)Math.Sin(a) * radius);
            }

            for (var i = 0; i < segments; i++)
            {
                var mid = (i + 0.5f) * 2f * (float)Math.PI / segments;
                Face(m, inside, true, shade * (0.8f + 0.2f * (float)Math.Cos(mid)), lo[i], lo[(i + 1) % segments], apex);
            }

            Face(m, inside, true, shade * 0.5f, lo);
        }

        /// <summary>A slanted bar of square section between two points (a crane boom, a cable, a hanger). A closed convex solid.</summary>
        public static void Beam(MeshData m, Pt a, Pt b, float thickness, float shade)
        {
            var d = b - a;
            var len = (float)Math.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z);
            if (len < 0.0001f)
            {
                return;
            }

            d = d * (1f / len);
            // Any vector not parallel to the beam gives the two side axes.
            var helper = Math.Abs(d.Y) > 0.9f ? new Pt(1f, 0f, 0f) : new Pt(0f, 1f, 0f);
            var u = Cross(d, helper);
            var ul = (float)Math.Sqrt(u.X * u.X + u.Y * u.Y + u.Z * u.Z);
            u = u * (thickness * 0.5f / ul);
            var v = Cross(d, u);
            var vl = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
            v = v * (thickness * 0.5f / vl);
            var c = (a + b) * 0.5f;
            Pt A(float su, float sv) => a + u * su + v * sv;
            Pt B(float su, float sv) => b + u * su + v * sv;
            Face(m, c, true, shade, A(-1, -1), A(1, -1), A(1, 1), A(-1, 1));
            Face(m, c, true, shade, B(-1, -1), B(1, -1), B(1, 1), B(-1, 1));
            Face(m, c, true, shade, A(-1, -1), A(1, -1), B(1, -1), B(-1, -1));
            Face(m, c, true, shade * 1.1f, A(-1, 1), A(1, 1), B(1, 1), B(-1, 1));
            Face(m, c, true, shade * 0.9f, A(-1, -1), A(-1, 1), B(-1, 1), B(-1, -1));
            Face(m, c, true, shade * 0.9f, A(1, -1), A(1, 1), B(1, 1), B(1, -1));
        }

        static Pt Cross(Pt p, Pt q) => new Pt(p.Y * q.Z - p.Z * q.Y, p.Z * q.X - p.X * q.Z, p.X * q.Y - p.Y * q.X);

        /// <summary>Flat stripes across a wall, as the cheap corrugated or board look.</summary>
        public static void Stripes(MeshData m, WallFrame f, float u0, float u1, float v0, float v1, float w, float stripe, float shadeA, float shadeB)
        {
            var n = Math.Max(1, (int)Math.Round((u1 - u0) / stripe));
            var step = (u1 - u0) / n;
            for (var i = 0; i < n; i++)
            {
                var a = u0 + i * step;
                Face(m, f.At(a, v0, -3f), true, i % 2 == 0 ? shadeA : shadeB, f.At(a, v0, w), f.At(a + step, v0, w), f.At(a + step, v1, w), f.At(a, v1, w));
            }
        }
    }
}
