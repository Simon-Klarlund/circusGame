using System;
using System.Collections.Generic;

namespace CircusGame.Character
{
    /// <summary>
    /// The engine-free hair and beard meshes (#472), in head coordinates (origin at eye height, the face along +Z). They are thin
    /// closed shells that follow the skull (<see cref="Shell"/>) instead of one stretched sphere: a scalp with a hairline and a back
    /// of the head, long hair falling over the shoulders, curls, a bun, a ponytail, a mohawk, and the full bearded-lady beard
    /// (cheeks, jaw and chin, hanging down the chest). Runtime caches each once.
    /// </summary>
    public static class HairMeshes
    {
        /// <summary>One cross-section of a shell: height, ellipse (centre z offset, half sizes) and the angles it covers (0 = front, 90 = the head's +X side).</summary>
        public readonly struct Row
        {
            public readonly float Y, Rx, Rz, Cz, From, To;

            public Row(float y, float rx, float rz, float cz, float from, float to)
            {
                Y = y;
                Rx = rx;
                Rz = rz;
                Cz = cz;
                From = from;
                To = to;
            }
        }

        const int k_Columns = 28;

        /// <summary>
        /// A thin closed patch over rows of ellipses, going down (rows) and round (columns, from <see cref="Row.From"/> to
        /// <see cref="Row.To"/> degrees). The inner skin is <paramref name="thickness"/> smaller, the rim joins the two, so the
        /// result has no open edges. Rows with radius 0 make a point (a crown).
        /// </summary>
        public static MeshData Shell(IReadOnlyList<Row> rows, float thickness, int columns = k_Columns, int refine = 2)
        {
            var grid = Refine(rows, refine);
            var mesh = new MeshData();
            int n = grid.Count, m = columns + 1;
            var outer = new int[n, m];
            var inner = new int[n, m];
            for (var i = 0; i < n; i++)
            {
                var shade = 0.95f - 0.25f * i / (n - 1);
                for (var j = 0; j < m; j++)
                {
                    var angle = (grid[i].From + (grid[i].To - grid[i].From) * j / columns) * Math.PI / 180.0;
                    float s = (float)Math.Sin(angle), c = (float)Math.Cos(angle);
                    outer[i, j] = mesh.AddVertex(grid[i].Rx * s, grid[i].Y, grid[i].Cz + grid[i].Rz * c, shade);
                    var rx = Math.Max(0f, grid[i].Rx - thickness);
                    var rz = Math.Max(0f, grid[i].Rz - thickness);
                    inner[i, j] = mesh.AddVertex(rx * s, grid[i].Y, grid[i].Cz + rz * c, shade * 0.8f);
                }
            }

            for (var i = 0; i + 1 < n; i++)
            {
                for (var j = 0; j + 1 < m; j++)
                {
                    // Rows go down and columns go towards +X (at the front), so (a, c, b) faces out; the inner skin is the reverse.
                    mesh.AddTriangle(outer[i, j], outer[i + 1, j], outer[i, j + 1]);
                    mesh.AddTriangle(outer[i, j + 1], outer[i + 1, j], outer[i + 1, j + 1]);
                    mesh.AddTriangle(inner[i, j], inner[i, j + 1], inner[i + 1, j]);
                    mesh.AddTriangle(inner[i, j + 1], inner[i + 1, j + 1], inner[i + 1, j]);
                }
            }

            // The rim: for every outer border edge a -> b, the quad (b, a, inner a, inner b).
            for (var i = 0; i + 1 < n; i++)
            {
                Rim(mesh, outer, inner, i, 0, i + 1, 0);
                Rim(mesh, outer, inner, i + 1, m - 1, i, m - 1);
            }

            for (var j = 0; j + 1 < m; j++)
            {
                Rim(mesh, outer, inner, n - 1, j, n - 1, j + 1);
                Rim(mesh, outer, inner, 0, j + 1, 0, j);
            }

            mesh.RecalculateNormals();
            return mesh;
        }

        static void Rim(MeshData mesh, int[,] outer, int[,] inner, int ai, int aj, int bi, int bj)
        {
            int a = outer[ai, aj], b = outer[bi, bj], ia = inner[ai, aj], ib = inner[bi, bj];
            mesh.AddTriangle(b, a, ia);
            mesh.AddTriangle(b, ia, ib);
        }

        static List<Row> Refine(IReadOnlyList<Row> rows, int refine)
        {
            var result = new List<Row>();
            for (var i = 0; i + 1 < rows.Count; i++)
            {
                for (var k = 0; k < refine; k++)
                {
                    var t = k / (float)refine;
                    result.Add(Lerp(rows[i], rows[i + 1], t));
                }
            }

            result.Add(rows[rows.Count - 1]);
            return result;
        }

        static Row Lerp(Row a, Row b, float t) => new Row(
            a.Y + (b.Y - a.Y) * t, a.Rx + (b.Rx - a.Rx) * t, a.Rz + (b.Rz - a.Rz) * t, a.Cz + (b.Cz - a.Cz) * t,
            a.From + (b.From - a.From) * t, a.To + (b.To - a.To) * t);

        // ---------------------------------------------------------------- beard

        /// <summary>
        /// The full bearded-lady beard (head coordinates, below the mouth): sideburns and cheeks, jaw and chin, and a tuft hanging down
        /// the chest. The mouth stays free (the moustache is a separate mesh), nothing wraps the back of the neck.
        /// </summary>
        public static MeshData FullBeard(bool lowDetail = false)
        {
            int columns = lowDetail ? 14 : k_Columns, refine = lowDetail ? 1 : 2;
            var chin = Shell(new[]
            {
                new Row(-0.095f, 0.142f, 0.150f, 0.010f, -100f, 100f),
                new Row(-0.125f, 0.130f, 0.150f, 0.030f, -100f, 100f),
                new Row(-0.170f, 0.100f, 0.145f, 0.045f, -92f, 92f),
                new Row(-0.230f, 0.080f, 0.125f, 0.055f, -82f, 82f),
                new Row(-0.300f, 0.062f, 0.095f, 0.075f, -72f, 72f),
                new Row(-0.360f, 0.038f, 0.065f, 0.090f, -62f, 62f),
                new Row(-0.400f, 0.006f, 0.022f, 0.100f, -45f, 45f),
            }, 0.03f, columns, refine);
            var cheek = Shell(new[]
            {
                new Row(-0.010f, 0.152f, 0.150f, -0.005f, 52f, 100f),
                new Row(-0.045f, 0.152f, 0.150f, 0f, 52f, 100f),
                new Row(-0.095f, 0.146f, 0.152f, 0.010f, 52f, 100f),
            }, 0.03f, lowDetail ? 6 : 12, refine);
            return chin.Append(cheek).Append(cheek.Mirrored());
        }

        // ---------------------------------------------------------------- hair

        static Row[] Scalp(float[] gaps, float lift)
        {
            // Crown to ear level; gaps are the half-angle of bare face at the front on each row (the hairline and fringe).
            var y = new[] { 0.190f, 0.180f, 0.165f, 0.140f, 0.090f, 0.030f, -0.030f };
            var rx = new[] { 0f, 0.045f, 0.085f, 0.130f, 0.162f, 0.165f, 0.160f };
            var rz = new[] { 0f, 0.050f, 0.090f, 0.130f, 0.160f, 0.163f, 0.155f };
            var cz = new[] { -0.012f, -0.012f, -0.014f, -0.015f, -0.004f, 0f, 0.005f };
            var rows = new Row[y.Length];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new Row(y[i], rx[i] + (i == 0 ? 0f : lift), rz[i] + (i == 0 ? 0f : lift), cz[i], gaps[i], 360f - gaps[i]);
            }

            return rows;
        }

        static readonly float[] k_ShortGaps = { 4f, 4f, 6f, 16f, 54f, 100f, 108f };
        static readonly float[] k_SlickedGaps = { 4f, 4f, 6f, 12f, 44f, 98f, 106f };
        static readonly float[] k_FringeGaps = { 4f, 4f, 6f, 6f, 30f, 98f, 108f };

        /// <summary>The hair mesh of a style in head coordinates, or null for bald. <paramref name="hatOn"/> keeps it flat under a hat.</summary>
        public static MeshData Hair(HairStyle style, bool hatOn = false, bool lowDetail = false)
        {
            int c = lowDetail ? 14 : k_Columns, r = lowDetail ? 1 : 2;
            switch (style)
            {
                case HairStyle.Short:
                    return Shell(Scalp(k_ShortGaps, 0.012f), 0.022f, c, r);
                case HairStyle.Slicked:
                    return WithExtra(Shell(Scalp(k_SlickedGaps, 0.008f), 0.016f, c, r), hatOn,
                        PrimitiveMeshes.Sphere(12, 6).Scale(0.15f, 0.06f, 0.1f).RotateZ(12f).Translate(-0.045f, 0.17f, 0.065f));
                case HairStyle.Long:
                    return Shell(LongRows(), 0.026f, lowDetail ? 16 : 30, r);
                case HairStyle.Curly:
                    return hatOn ? Shell(Scalp(k_ShortGaps, 0.012f), 0.022f, c, r) : Curly(lowDetail);
                case HairStyle.TopKnot:
                    return WithExtra(Shell(Scalp(k_ShortGaps, 0.012f), 0.022f, c, r), hatOn,
                        PrimitiveMeshes.Sphere(14, 8).Scale(0.1f, 0.09f, 0.1f).Translate(0f, 0.215f, -0.045f));
                case HairStyle.Ponytail:
                    return Shell(Scalp(k_FringeGaps, 0.012f), 0.022f, c, r)
                        .Append(PrimitiveMeshes.Sphere(10, 6).Scale(0.065f, 0.065f, 0.065f).Translate(0f, 0.075f, -0.155f))
                        .Append(Tail().RotateX(-8f).Translate(0f, 0.075f, -0.16f));
                case HairStyle.Mohawk:
                    return hatOn ? null : Mohawk();
                default:
                    return null;
            }
        }

        static MeshData WithExtra(MeshData scalp, bool hatOn, MeshData extra) => hatOn ? scalp : scalp.Append(extra);

        static Row[] LongRows()
        {
            var top = Scalp(k_FringeGaps, 0.012f);
            var rows = new List<Row>(top);
            // Behind the ears and over the shoulders (the sides of the face and the throat stay bare).
            rows.Add(new Row(-0.090f, 0.150f, 0.140f, -0.020f, 125f, 235f));
            rows.Add(new Row(-0.180f, 0.150f, 0.120f, -0.050f, 135f, 225f));
            rows.Add(new Row(-0.280f, 0.140f, 0.100f, -0.090f, 140f, 220f));
            rows.Add(new Row(-0.340f, 0.100f, 0.070f, -0.100f, 150f, 210f));
            return rows.ToArray();
        }

        static MeshData Curly(bool lowDetail)
        {
            var hair = Shell(Scalp(k_ShortGaps, 0.012f), 0.022f, lowDetail ? 14 : k_Columns, lowDetail ? 1 : 2);
            // (height, distance from the head's axis, curls, from angle, to angle): a cloud over the top, back and sides, leaving the face free.
            var levels = new[]
            {
                (y: 0.170f, r: 0.000f, n: 1, a0: 0f, a1: 0f),
                (y: 0.150f, r: 0.075f, n: 5, a0: 0f, a1: 288f),
                (y: 0.115f, r: 0.130f, n: 8, a0: 45f, a1: 315f),
                (y: 0.060f, r: 0.160f, n: 9, a0: 80f, a1: 280f),
                (y: 0.000f, r: 0.160f, n: 8, a0: 100f, a1: 260f),
                (y: -0.050f, r: 0.140f, n: 6, a0: 125f, a1: 235f),
            };
            var k = 0;
            foreach (var level in levels)
            {
                for (var i = 0; i < level.n; i++)
                {
                    var angle = (level.n == 1 ? 0f : level.a0 + (level.a1 - level.a0) * i / (level.n - 1)) * (float)Math.PI / 180f;
                    var size = 0.075f + 0.012f * (k % 3);
                    hair.Append((lowDetail ? PrimitiveMeshes.Sphere(6, 4) : PrimitiveMeshes.Sphere(8, 6)).Scale(size, size, size)
                        .Translate(level.r * (float)Math.Sin(angle), level.y, -0.01f + level.r * (float)Math.Cos(angle)));
                    k++;
                }
            }

            return hair;
        }

        static MeshData Tail() => RingLoft.Build(new[]
        {
            new LoftRing(0.02f, 0.03f, 0.03f, 0f, 0f, 0.85f),
            new LoftRing(-0.03f, 0.045f, 0.045f, 0f, -0.01f, 0.95f),
            new LoftRing(-0.12f, 0.052f, 0.046f, 0f, -0.03f, 1.0f),
            new LoftRing(-0.22f, 0.04f, 0.036f, 0f, -0.05f, 0.9f),
            new LoftRing(-0.30f, 0.012f, 0.012f, 0f, -0.06f, 0.8f),
            new LoftRing(-0.33f, 0f, 0f, 0f, -0.065f, 0.75f),
        }, 12, true, false);

        static MeshData Mohawk()
        {
            var hair = new MeshData();
            const int spikes = 9;
            for (var i = 0; i < spikes; i++)
            {
                var t = i / (float)(spikes - 1);
                var degrees = 65f - 140f * t; // front to back over the crown
                var radians = degrees * (float)Math.PI / 180f;
                var length = 0.8f + 0.7f * (float)Math.Sin(Math.PI * t);
                var spike = RingLoft.Build(new[]
                {
                    new LoftRing(-0.02f, 0.022f, 0.032f, 0f, 0f, 0.75f),
                    new LoftRing(0.04f, 0.018f, 0.026f, 0f, 0f, 0.9f),
                    new LoftRing(0.08f, 0.010f, 0.015f, 0f, 0f, 1.0f),
                    new LoftRing(0.11f, 0f, 0f, 0f, 0f, 1.0f),
                }, 8, true, false).Scale(1f, length, 1f).RotateX(degrees)
                    .Translate(0f, 0.02f + 0.15f * (float)Math.Cos(radians), -0.012f + 0.12f * (float)Math.Sin(radians));
                hair.Append(spike);
            }

            return hair;
        }
    }
}
