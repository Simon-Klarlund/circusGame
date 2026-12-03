using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>How a window is crowned (#449).</summary>
    public enum WindowCap
    {
        /// <summary>A flat lintel.</summary>
        Plain,

        /// <summary>A cornice and a triangular pediment.</summary>
        Pediment,

        /// <summary>A flat arch band over the window.</summary>
        Segmental,
    }

    /// <summary>
    /// The relief of the neoclassical look (#449): window surrounds with reveal, casement frame, mullions, sill and pediment,
    /// arched shopfront openings, pilasters, balconies with railings, dormers, a corner turret with an onion dome. Everything is
    /// written in a <see cref="WallFrame"/> (u across, v up, w out of the wall), so it mounts on any wall. Open at the back (the
    /// wall hides it), flat shaded like <see cref="SolidShapes"/>. Engine-free and counted by <c>BuildingMeshTests</c>.
    /// </summary>
    public static class FacadeDetail
    {
        public const float Glass = 0.14f;

        /// <summary>
        /// A window of the given opening size: surround standing 0.11 m proud (so the glass reads as set back), casement frame, a
        /// vertical mullion and a transom, glass, sill and the <paramref name="cap"/>. About 70 triangles, 100 with a pediment.
        /// </summary>
        public static void Window(MeshData m, WallFrame f, float u, float v, float width, float height, WindowCap cap, bool shutters = false)
        {
            float hw = width * 0.5f, hh = height * 0.5f;
            SolidShapes.RingFrame(m, f, u, v, width + 0.34f, height + 0.34f, width + 0.04f, height + 0.04f, 0.11f, 0.95f);
            SolidShapes.RingFrame(m, f, u, v, width + 0.04f, height + 0.04f, width - 0.1f, height - 0.1f, 0.045f, 0.85f);
            SolidShapes.Pane(m, f, u, v, width - 0.1f, height - 0.1f, 0.012f, Glass);
            SolidShapes.Box(m, f, u - 0.025f, u + 0.025f, v - hh, v + hh, 0f, 0.07f, 0.85f, false, false);
            var transom = v + hh * 0.35f;
            SolidShapes.Box(m, f, u - hw, u + hw, transom - 0.025f, transom + 0.025f, 0f, 0.07f, 0.85f, false, false);
            SolidShapes.Box(m, f, u - hw - 0.18f, u + hw + 0.18f, v - hh - 0.2f, v - hh - 0.04f, 0f, 0.24f, 0.9f, false, true);
            var top = v + hh + 0.17f;
            switch (cap)
            {
                case WindowCap.Pediment:
                    Pediment(m, f, u, hw + 0.3f, top, hw * 0.55f, 0.22f);
                    break;
                case WindowCap.Segmental:
                    ArchBand(m, f, u, top - 0.45f, hw + 0.2f, hw + 0.4f, 0.45f, (float)Math.PI - 0.45f, 5, 0.16f, 1f);
                    break;
                default:
                    SolidShapes.Box(m, f, u - hw - 0.25f, u + hw + 0.25f, top, top + 0.2f, 0f, 0.2f, 1f, false, true);
                    break;
            }

            if (shutters)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var edge = u + side * (hw + 0.2f);
                    var inner = u + side * (hw + 0.2f + 0.45f);
                    SolidShapes.Box(m, f, Math.Min(edge, inner), Math.Max(edge, inner), v - hh, v + hh, 0f, 0.05f, 0.7f, false, false);
                    for (var k = 0; k < 4; k++)
                    {
                        var y = v - hh + 0.2f + k * (height - 0.4f) / 3f;
                        SolidShapes.Box(m, f, Math.Min(edge, inner) + 0.04f, Math.Max(edge, inner) - 0.04f, y - 0.025f, y + 0.025f, 0.05f, 0.08f, 0.5f, false, false);
                    }
                }
            }
        }

        /// <summary>A triangular pediment on a base cornice, <paramref name="halfWidth"/> either side of u, standing on v0.</summary>
        public static void Pediment(MeshData m, WallFrame f, float u, float halfWidth, float v0, float rise, float depth)
        {
            SolidShapes.Box(m, f, u - halfWidth, u + halfWidth, v0, v0 + 0.12f, 0f, depth + 0.04f, 1f, false, true);
            var y0 = v0 + 0.12f;
            var inside = f.At(u, y0 + 0.05f, depth * 0.4f);
            Pt L(float w) => f.At(u - halfWidth, y0, w);
            Pt R(float w) => f.At(u + halfWidth, y0, w);
            Pt A(float w) => f.At(u, y0 + rise, w);
            SolidShapes.Face(m, inside, true, 0.97f, L(depth), R(depth), A(depth));
            SolidShapes.Face(m, inside, true, 1.1f, L(depth), A(depth), A(0f), L(0f));
            SolidShapes.Face(m, inside, true, 0.95f, R(depth), A(depth), A(0f), R(0f));
        }

        /// <summary>
        /// A curved band (an arch ring) from angle <paramref name="a0"/> to <paramref name="a1"/> (radians, 0 = right, pi/2 = up) round
        /// (u, vc), between the radii <paramref name="r0"/> and <paramref name="r1"/>, standing <paramref name="depth"/> proud: 6 triangles a segment.
        /// </summary>
        public static void ArchBand(MeshData m, WallFrame f, float u, float vc, float r0, float r1, float a0, float a1, int segments, float depth, float shade)
        {
            var centre = f.At(u, vc, depth * 0.5f);
            Pt P(float r, float angle, float w) => f.At(u + r * (float)Math.Cos(angle), vc + r * (float)Math.Sin(angle), w);
            for (var i = 0; i < segments; i++)
            {
                float t0 = a0 + (a1 - a0) * i / segments, t1 = a0 + (a1 - a0) * (i + 1) / segments;
                SolidShapes.Face(m, centre, true, shade, P(r0, t0, depth), P(r1, t0, depth), P(r1, t1, depth), P(r0, t1, depth));
                SolidShapes.Face(m, centre, true, shade * 0.9f, P(r1, t0, 0f), P(r1, t1, 0f), P(r1, t1, depth), P(r1, t0, depth));
                SolidShapes.Face(m, centre, false, shade * 0.6f, P(r0, t0, 0f), P(r0, t1, 0f), P(r0, t1, depth), P(r0, t0, depth));
            }
        }

        /// <summary>
        /// A shopfront or arcade opening with a round head: arch ring with a keystone, jambs, glass, a mullion, a transom at the springing
        /// and a threshold. About 105 triangles.
        /// </summary>
        public static void ArchedWindow(MeshData m, WallFrame f, float u, float v0, float width, float height)
        {
            var r = width * 0.5f;
            var spring = v0 + height - r;
            ArchBand(m, f, u, spring, r, r + 0.22f, 0f, (float)Math.PI, 8, 0.1f, 0.95f);
            SolidShapes.Box(m, f, u - r - 0.22f, u - r, v0, spring, 0f, 0.1f, 0.95f, false, false);
            SolidShapes.Box(m, f, u + r, u + r + 0.22f, v0, spring, 0f, 0.1f, 0.95f, false, false);
            var outline = new Pt[9];
            outline[0] = f.At(u - r, v0, 0.02f);
            outline[1] = f.At(u + r, v0, 0.02f);
            for (var k = 0; k <= 6; k++)
            {
                var a = k * (float)Math.PI / 6f;
                outline[2 + k] = f.At(u + r * (float)Math.Cos(a), spring + r * (float)Math.Sin(a), 0.02f);
            }

            SolidShapes.Face(m, f.At(u, v0 + 0.1f, -3f), true, Glass, outline);
            SolidShapes.Box(m, f, u - 0.03f, u + 0.03f, v0, spring + r, 0f, 0.07f, 0.85f, false, false);
            SolidShapes.Box(m, f, u - r, u + r, spring - 0.03f, spring + 0.03f, 0f, 0.07f, 0.85f, false, false);
            SolidShapes.Box(m, f, u - 0.18f, u + 0.18f, spring + r + 0.18f, spring + r + 0.55f, 0f, 0.17f, 1f, false, false);
            SolidShapes.Box(m, f, u - r - 0.2f, u + r + 0.2f, v0, v0 + 0.1f, 0f, 0.2f, 0.85f, false, false);
        }

        /// <summary>A flat pilaster with base, capital and abacus between v0 and v1: about 40 triangles.</summary>
        public static void Pilaster(MeshData m, WallFrame f, float u, float v0, float v1, float halfWidth)
        {
            SolidShapes.Box(m, f, u - halfWidth, u + halfWidth, v0 + 0.3f, v1 - 0.3f, 0f, 0.14f, 0.97f, false, false);
            SolidShapes.Box(m, f, u - halfWidth - 0.06f, u + halfWidth + 0.06f, v0, v0 + 0.3f, 0f, 0.2f, 0.85f, false, true);
            SolidShapes.Box(m, f, u - halfWidth - 0.08f, u + halfWidth + 0.08f, v1 - 0.3f, v1 - 0.12f, 0f, 0.2f, 1f, false, true);
            SolidShapes.Box(m, f, u - halfWidth - 0.14f, u + halfWidth + 0.14f, v1 - 0.12f, v1, 0f, 0.24f, 1f, false, true);
        }

        /// <summary>A rusticated ground-floor pier: stacked blocks, every other one proud.</summary>
        public static void RusticatedPier(MeshData m, WallFrame f, float u, float halfWidth, float v0, float v1)
        {
            var k = 0;
            for (var v = v0; v < v1 - 0.1f; v += 0.55f)
            {
                SolidShapes.Box(m, f, u - halfWidth, u + halfWidth, v, Math.Min(v + 0.5f, v1), 0f, 0.1f + (k % 2) * 0.04f, 0.88f + (k % 2) * 0.08f, false, true);
                k++;
            }
        }

        /// <summary>A balcony with a slab, two brackets, a top rail and balusters: about 100 triangles for a 2 m balcony.</summary>
        public static void Balcony(MeshData m, WallFrame f, float u, float v, float width)
        {
            const float depth = 0.85f;
            var half = width * 0.5f;
            SolidShapes.Box(m, f, u - half, u + half, v, v + 0.12f, 0f, depth, 0.9f, false, true);
            foreach (var side in new[] { -1f, 1f })
            {
                var x = u + side * (half - 0.25f);
                SolidShapes.Beam(m, f.At(x, v - 0.6f, 0.02f), f.At(x, v, depth - 0.05f), 0.1f, 0.8f);
                SolidShapes.Box(m, f, side < 0f ? u - half : u + half - 0.07f, side < 0f ? u - half + 0.07f : u + half, v + 0.12f, v + 1.05f, 0f, depth, 0.9f, false, false);
            }

            SolidShapes.Box(m, f, u - half, u + half, v + 1f, v + 1.08f, depth - 0.1f, depth, 1f, false, true);
            var count = Math.Max(3, (int)(width / 0.2f));
            for (var i = 0; i < count; i++)
            {
                var x = u - half + 0.1f + i * (width - 0.2f) / (count - 1);
                SolidShapes.Box(m, f, x - 0.025f, x + 0.025f, v + 0.12f, v + 1f, depth - 0.07f, depth - 0.03f, 0.88f, false, false);
            }
        }

        /// <summary>
        /// A dormer window on a roof slope: cheeks and front in <paramref name="trim"/> (world axes, centred on x, z, base on baseY, facing +Z),
        /// a small gable roof in <paramref name="roof"/>. About 80 triangles.
        /// </summary>
        public static void Dormer(MeshData trim, MeshData roof, float x, float z, float baseY, float width)
        {
            const float depth = 1.3f;
            const float height = 1.15f;
            SolidShapes.Block(trim, x, baseY, z, width, height, depth, 0.95f, false);
            var front = new WallFrame(new Pt(x, baseY, z + depth * 0.5f), new Pt(1f, 0f, 0f), new Pt(0f, 1f, 0f), new Pt(0f, 0f, 1f));
            Window(trim, front, 0f, 0.58f, 0.5f, 0.65f, WindowCap.Plain);
            var gable = RoofMeshes.Gable(depth + 0.3f, width + 0.2f, 0.5f, 0.12f, 0.08f, 0f, 0f);
            gable.RotateY(90f);
            gable.Translate(x, baseY + height, z);
            roof.Append(gable);
        }

        /// <summary>A round chimney pot on a flue at (cx, cz) standing on y0: about 14 triangles.</summary>
        public static void Pot(MeshData m, float cx, float y0, float cz) => SolidShapes.Cylinder(m, cx, y0, cz, 0.13f, 0.34f, 6, 0.8f);

        /// <summary>
        /// A body of revolution round (cx, cz) standing on y0 from a (radius, height) profile, bottom to top; the last radius may be 0 (a
        /// point). Heights must rise; the bottom is closed. Used for the dome and the roundabout.
        /// </summary>
        public static void Lathe(MeshData m, float cx, float y0, float cz, (float r, float y)[] profile, int segments, float shade)
        {
            var count = profile.Length;
            for (var k = 0; k < count - 1; k++)
            {
                var reference = new Pt(cx, y0 + (profile[k].y + profile[k + 1].y) * 0.5f - 0.2f, cz);
                for (var s = 0; s < segments; s++)
                {
                    float a0 = s * 2f * (float)Math.PI / segments, a1 = (s + 1) * 2f * (float)Math.PI / segments;
                    var light = shade * (0.8f + 0.2f * (float)Math.Cos((a0 + a1) * 0.5f));
                    Pt At(int index, float angle) => new Pt(cx + profile[index].r * (float)Math.Cos(angle), y0 + profile[index].y, cz + profile[index].r * (float)Math.Sin(angle));
                    if (profile[k + 1].r < 0.0005f)
                    {
                        SolidShapes.Face(m, reference, true, light, At(k, a0), At(k, a1), At(k + 1, a0));
                    }
                    else
                    {
                        SolidShapes.Face(m, reference, true, light, At(k, a0), At(k, a1), At(k + 1, a1), At(k + 1, a0));
                    }
                }
            }

            var ring = new Pt[segments];
            for (var s = 0; s < segments; s++)
            {
                var a = s * 2f * (float)Math.PI / segments;
                ring[s] = new Pt(cx + profile[0].r * (float)Math.Cos(a), y0 + profile[0].y, cz + profile[0].r * (float)Math.Sin(a));
            }

            SolidShapes.Face(m, new Pt(cx, y0 + profile[0].y + 0.5f, cz), true, shade * 0.5f, ring);
        }

        /// <summary>The grey metal onion dome of a corner turret, on y0, <paramref name="radius"/> at the base: about 190 triangles.</summary>
        public static void OnionDome(MeshData m, float cx, float y0, float cz, float radius)
        {
            var s = radius / 1.5f;
            var profile = new[]
            {
                (1.5f * s, 0f), (1.78f * s, 0.35f * s), (1.74f * s, 0.75f * s), (1.35f * s, 1.15f * s), (0.75f * s, 1.55f * s),
                (0.28f * s, 1.95f * s), (0.09f * s, 2.35f * s), (0f, 2.75f * s),
            };
            Lathe(m, cx, y0, cz, profile, 12, 0.9f);
        }

        /// <summary>
        /// A round corner turret: a shaft from the ground to <paramref name="top"/> with a cornice ring at <paramref name="ringY"/> and one at
        /// the top, and plain windows at the heights <paramref name="windowCentres"/> on the two facets that face the street.
        /// </summary>
        public static void Turret(MeshData trim, float cx, float cz, float radius, float top, float ringY, float[] windowCentres)
        {
            const int segments = 12;
            SolidShapes.Cylinder(trim, cx, 0f, cz, radius, top, segments, 0.97f);
            SolidShapes.Cylinder(trim, cx, ringY, cz, radius + 0.18f, 0.28f, segments, 1f);
            SolidShapes.Cylinder(trim, cx, top - 0.05f, cz, radius + 0.24f, 0.3f, segments, 1f);
            var facet = radius * (float)Math.Cos(Math.PI / segments);
            for (var i = 0; i < segments; i++)
            {
                var mid = (i + 0.5f) * 2f * (float)Math.PI / segments;
                float ox = (float)Math.Cos(mid), oz = (float)Math.Sin(mid);
                if (oz < 0.85f)
                {
                    continue;
                }

                var frame = new WallFrame(new Pt(cx + ox * facet, 0f, cz + oz * facet), new Pt(oz, 0f, -ox), new Pt(0f, 1f, 0f), new Pt(ox, 0f, oz));
                foreach (var v in windowCentres)
                {
                    Window(trim, frame, 0f, v, 0.4f, 0.9f, WindowCap.Plain);
                }
            }
        }
    }
}
