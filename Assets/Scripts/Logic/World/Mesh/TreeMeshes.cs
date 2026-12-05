using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>
    /// Faceted low-poly trees for the groves and avenues (#479): a leafy tree (trunk, two branches, five leaf clumps) and a pine (trunk,
    /// four jagged tiers). Unit sized like the old lathe trees: radius about 1, base at y = 0, top at y = 1, so the existing
    /// per-tree scale still applies. Every face has its own vertices, so it lights flat. The leaves have a white tint (the material colour
    /// is the leaf colour) and the trunk a brown one.
    /// </summary>
    public static class TreeMeshes
    {
        /// <summary>Most triangles one tree may have; a grove has thousands of them.</summary>
        public const int MaxTriangles = 170;

        public const float RoundWidthFactor = 0.6f;
        public const float PineWidthFactor = 0.3f;

        const float k_TrunkR = 0.55f, k_TrunkG = 0.38f, k_TrunkB = 0.24f;

        /// <summary>
        /// A round leafy tree: a trunk, two short branches and five overlapping leaf clumps. Its crown is wider than a pine's, so the level scales it
        /// sideways by <see cref="RoundWidthFactor"/> of its height (a pine by <see cref="PineWidthFactor"/>); squeezed like a pine it read as a dark crystal (#528).
        /// </summary>
        public static MeshData Round()
        {
            var mesh = new MeshData();
            mesh.SetTint(k_TrunkR, k_TrunkG, k_TrunkB);
            Prism(mesh, 0f, 0f, 0f, 0.09f, 0f, 0.5f, 0f, 0.06f, 5, 0.7f); // up along y: (0, 0, 0.5) laid the trunk flat on the ground
            Prism(mesh, 0f, 0.36f, 0f, 0.035f, 0.28f, 0.52f, 0.05f, 0.025f, 4, 0.7f);
            Prism(mesh, 0f, 0.4f, 0f, 0.035f, -0.24f, 0.55f, -0.12f, 0.025f, 4, 0.7f);

            mesh.SetTint(1f, 1f, 1f);
            Clump(mesh, 0f, 0.62f, 0f, 0.42f, 0.6f, 0.9f, 1);
            Clump(mesh, 0.42f, 0.52f, 0.08f, 0.34f, 0.55f, 0.85f, 2);
            Clump(mesh, -0.38f, 0.55f, -0.16f, 0.36f, 0.55f, 0.85f, 3);
            Clump(mesh, 0.06f, 0.56f, 0.4f, 0.32f, 0.55f, 0.88f, 4);
            Clump(mesh, -0.12f, 0.74f, 0.14f, 0.3f, 0.6f, 1f, 5);
            return mesh;
        }

        /// <summary>A pine: a trunk and four stacked cones, each with a jagged, drooping lower rim.</summary>
        public static MeshData Pine()
        {
            var mesh = new MeshData();
            mesh.SetTint(k_TrunkR, k_TrunkG, k_TrunkB);
            Prism(mesh, 0f, 0f, 0f, 0.07f, 0f, 0.3f, 0f, 0.05f, 5, 0.7f);

            mesh.SetTint(1f, 1f, 1f);
            Tier(mesh, 0.16f, 0.52f, 1f, 0.70f, 0.3f);
            Tier(mesh, 0.36f, 0.72f, 0.78f, 0.78f, 1.1f);
            Tier(mesh, 0.55f, 0.88f, 0.56f, 0.86f, 2.0f);
            Tier(mesh, 0.72f, 1f, 0.34f, 0.95f, 2.7f);
            return mesh;
        }

        // A tapered prism from (x0, y0, z0) radius r0 to (x1, y1, z1) radius r1, with an end cap.
        static void Prism(MeshData mesh, float x0, float y0, float z0, float r0, float x1, float y1, float z1, float r1, int sides, float shade)
        {
            for (var i = 0; i < sides; i++)
            {
                double a = Math.PI * 2 * i / sides, b = Math.PI * 2 * (i + 1) / sides;
                float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a), cb = (float)Math.Cos(b), sb = (float)Math.Sin(b);
                var p0 = new[] { x0 + ca * r0, y0, z0 + sa * r0 };
                var p1 = new[] { x0 + cb * r0, y0, z0 + sb * r0 };
                var p2 = new[] { x1 + cb * r1, y1, z1 + sb * r1 };
                var p3 = new[] { x1 + ca * r1, y1, z1 + sa * r1 };
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, cz = (z0 + z1) * 0.5f;
                var side = shade * (0.85f + 0.15f * ca);
                Face(mesh, p0, p1, p2, cx, cy, cz, side);
                Face(mesh, p0, p2, p3, cx, cy, cz, side);
                Face(mesh, new[] { x1, y1, z1 }, p3, p2, x1, y1 - 1f, z1, shade);
            }
        }

        // A faceted blob: 6 around and 3 bands, slightly lumpy, lighter on top. Seed keeps every clump's lumps different but fixed.
        static void Clump(MeshData mesh, float cx, float cy, float cz, float radius, float lowShade, float highShade, int seed)
        {
            const int around = 6;
            var rings = new[] { -1f, -0.35f, 0.45f, 1f };
            var points = new float[rings.Length, around][];
            for (var r = 0; r < rings.Length; r++)
            {
                var y = rings[r];
                var ringRadius = (float)Math.Sqrt(Math.Max(0f, 1f - y * y));
                for (var i = 0; i < around; i++)
                {
                    var angle = Math.PI * 2 * (i + (r % 2) * 0.5) / around + seed;
                    var lump = 1f + 0.12f * (float)Math.Sin(seed * 12.9898 + r * 78.233 + i * 37.719);
                    points[r, i] = new[]
                    {
                        cx + (float)Math.Cos(angle) * ringRadius * radius * lump,
                        cy + y * radius * 0.85f,
                        cz + (float)Math.Sin(angle) * ringRadius * radius * lump,
                    };
                }
            }

            for (var r = 0; r < rings.Length - 1; r++)
            {
                var shade = lowShade + (highShade - lowShade) * (r + 0.5f) / (rings.Length - 1);
                for (var i = 0; i < around; i++)
                {
                    var j = (i + 1) % around;
                    var a = points[r, i];
                    var b = points[r, j];
                    var c = points[r + 1, i];
                    var d = points[r + 1, j];
                    if (r == 0)
                    {
                        // The bottom ring is a pole, so a and b are the same point.
                        Face(mesh, a, c, d, cx, cy, cz, shade);
                    }
                    else if (r == rings.Length - 2)
                    {
                        Face(mesh, a, b, c, cx, cy, cz, shade);
                    }
                    else
                    {
                        Face(mesh, a, b, d, cx, cy, cz, shade);
                        Face(mesh, a, d, c, cx, cy, cz, shade);
                    }
                }
            }
        }

        // One pine tier: a cone from a drooping, zigzag rim at y0 up to a tip at y1, closed underneath.
        static void Tier(MeshData mesh, float y0, float y1, float radius, float shade, float twist)
        {
            const int around = 8;
            var tip = new[] { 0f, y1, 0f };
            var centre = new[] { 0f, y0 + 0.04f, 0f };
            for (var i = 0; i < around; i++)
            {
                double a = Math.PI * 2 * i / around + twist, b = Math.PI * 2 * (i + 1) / around + twist;
                var ra = radius * (i % 2 == 0 ? 1f : 0.82f);
                var rb = radius * ((i + 1) % 2 == 0 ? 1f : 0.82f);
                var ya = y0 - (i % 2 == 0 ? 0.03f : 0f);
                var yb = y0 - ((i + 1) % 2 == 0 ? 0.03f : 0f);
                var p = new[] { (float)Math.Cos(a) * ra, ya, (float)Math.Sin(a) * ra };
                var q = new[] { (float)Math.Cos(b) * rb, yb, (float)Math.Sin(b) * rb };
                var side = shade * (0.88f + 0.12f * (float)Math.Cos(a));
                Face(mesh, p, q, tip, 0f, (y0 + y1) * 0.5f, 0f, side);
                Face(mesh, q, p, centre, 0f, y0 + 1f, 0f, shade * 0.7f);
            }
        }

        // Adds one flat triangle facing away from (rx, ry, rz).
        static void Face(MeshData mesh, float[] a, float[] b, float[] c, float rx, float ry, float rz, float shade)
        {
            float ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2];
            float vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2];
            float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
            float mx = (a[0] + b[0] + c[0]) / 3f - rx, my = (a[1] + b[1] + c[1]) / 3f - ry, mz = (a[2] + b[2] + c[2]) / 3f - rz;
            if (nx * mx + ny * my + nz * mz < 0f)
            {
                var swap = b;
                b = c;
                c = swap;
            }

            var i0 = mesh.AddVertex(a[0], a[1], a[2], shade);
            var i1 = mesh.AddVertex(b[0], b[1], b[2], shade);
            var i2 = mesh.AddVertex(c[0], c[1], c[2], shade);
            mesh.AddTriangle(i0, i1, i2);
        }
    }
}
