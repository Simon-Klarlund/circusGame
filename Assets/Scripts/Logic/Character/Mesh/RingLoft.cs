using System;
using System.Collections.Generic;

namespace CircusGame.Character
{
    /// <summary>
    /// One elliptical cross-section of a loft: height <see cref="Y"/> along the loft's axis, centre offset (<see cref="Cx"/>,
    /// <see cref="Cz"/>), half-sizes <see cref="Rx"/> and <see cref="Rz"/> (front is +Z) and a vertex shade. Radii of 0 make a pole.
    /// </summary>
    public readonly struct LoftRing
    {
        public readonly float Y, Rx, Rz, Cx, Cz, Shade;

        public LoftRing(float y, float rx, float rz, float cx = 0f, float cz = 0f, float shade = 0.9f)
        {
            Y = y;
            Rx = rx;
            Rz = rz;
            Cx = cx;
            Cz = cz;
            Shade = shade;
        }

        public LoftRing WithShade(float shade) => new LoftRing(Y, Rx, Rz, Cx, Cz, shade);
    }

    /// <summary>
    /// Builds a low-poly smooth body part by lofting rings along Y, like a lathe with elliptical sections. Few segments
    /// keep it low-poly (the planes stay readable) and shared vertices give soft shading. The result is closed.
    /// </summary>
    public static class RingLoft
    {
        public static MeshData Build(IReadOnlyList<LoftRing> rings, int segments, bool capFirst = false, bool capLast = false)
        {
            if (rings.Count < 2 || segments < 3)
            {
                throw new ArgumentException("A loft needs 2 rings and 3 segments.");
            }

            var mesh = new MeshData();
            var index = new int[rings.Count][];
            for (var r = 0; r < rings.Count; r++)
            {
                var ring = rings[r];
                index[r] = new int[segments];
                var pole = ring.Rx <= 0f && ring.Rz <= 0f;
                for (var s = 0; s < segments; s++)
                {
                    if (pole && s > 0)
                    {
                        index[r][s] = index[r][0];
                        continue;
                    }

                    var angle = s * 2.0 * Math.PI / segments;
                    index[r][s] = mesh.AddVertex(
                        ring.Cx + ring.Rx * (float)Math.Cos(angle), ring.Y, ring.Cz + ring.Rz * (float)Math.Sin(angle), ring.Shade);
                }
            }

            var ascending = rings[rings.Count - 1].Y > rings[0].Y;
            for (var r = 0; r + 1 < rings.Count; r++)
            {
                for (var s = 0; s < segments; s++)
                {
                    int n = (s + 1) % segments;
                    int p00 = index[r][s], p01 = index[r][n], p10 = index[r + 1][s], p11 = index[r + 1][n];
                    if (ascending)
                    {
                        mesh.AddTriangle(p00, p10, p01);
                        mesh.AddTriangle(p01, p10, p11);
                    }
                    else
                    {
                        mesh.AddTriangle(p00, p01, p10);
                        mesh.AddTriangle(p01, p11, p10);
                    }
                }
            }

            if (capFirst)
            {
                Cap(mesh, rings[0], index[0], segments, ascending);
            }

            if (capLast)
            {
                Cap(mesh, rings[rings.Count - 1], index[rings.Count - 1], segments, !ascending);
            }

            mesh.RecalculateNormals();
            return mesh;
        }

        static void Cap(MeshData mesh, LoftRing ring, int[] ids, int segments, bool facesDown)
        {
            var centre = mesh.AddVertex(ring.Cx, ring.Y, ring.Cz, ring.Shade * 0.9f);
            for (var s = 0; s < segments; s++)
            {
                int a = ids[s], b = ids[(s + 1) % segments];
                if (facesDown)
                {
                    mesh.AddTriangle(centre, a, b);
                }
                else
                {
                    mesh.AddTriangle(centre, b, a);
                }
            }
        }
    }
}
