using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>The flat ground quads of a street strip: positions on the ground plane (x, z), texture coordinates and upward-facing triangles.</summary>
    public sealed class StripGeometry
    {
        public List<float> X { get; } = new List<float>();
        public List<float> Z { get; } = new List<float>();
        public List<float> U { get; } = new List<float>();
        public List<float> V { get; } = new List<float>();
        public List<int> Triangles { get; } = new List<int>();
        public int VertexCount => X.Count;
    }

    /// <summary>
    /// Builds a flat strip along a curved or diagonal street (#461) for the level to turn into a mesh: the surface of an arc, or a kerb along
    /// its edge. The strip follows the centre line in steps of about 3 m, so a ring is a smooth curve. Triangles face up (Unity winding).
    /// </summary>
    public static class StreetStrip
    {
        public const float StepMetres = 3f;

        /// <summary>
        /// A strip of the street from <paramref name="offset"/> - <paramref name="halfWidth"/> to <paramref name="offset"/> + <paramref name="halfWidth"/> across it
        /// (positive = left of the travel direction). Texture u runs along the street and v across it, both in tiles of <paramref name="metresPerTile"/>.
        /// A step whose middle point <paramref name="skip"/> (x, z) answers true is left out (a kerb stops at a crossing, #531).
        /// </summary>
        public static StripGeometry Build(StreetSegment street, float offset, float halfWidth, float metresPerTile, Func<float, float, bool> skip = null)
        {
            var geometry = new StripGeometry();
            var length = street.Length;
            var steps = Math.Max(1, (int)Math.Ceiling(length / StepMetres));
            var tile = Math.Max(0.01f, metresPerTile);
            for (var i = 0; i <= steps; i++)
            {
                var distance = length * i / steps;
                var p = street.At(distance);
                var leftX = -p.TangentZ;
                var leftZ = p.TangentX;
                var u = distance / tile;

                // Vertex 2i is the right edge, 2i + 1 the left edge.
                geometry.X.Add(p.X + leftX * (offset - halfWidth));
                geometry.Z.Add(p.Z + leftZ * (offset - halfWidth));
                geometry.U.Add(u);
                geometry.V.Add((offset - halfWidth) / tile);
                geometry.X.Add(p.X + leftX * (offset + halfWidth));
                geometry.Z.Add(p.Z + leftZ * (offset + halfWidth));
                geometry.U.Add(u);
                geometry.V.Add((offset + halfWidth) / tile);
            }

            for (var i = 0; i < steps; i++)
            {
                var rightNow = 2 * i;
                var leftNow = 2 * i + 1;
                var rightNext = 2 * i + 2;
                var leftNext = 2 * i + 3;
                if (skip != null && skip((geometry.X[rightNow] + geometry.X[leftNext]) * 0.5f, (geometry.Z[rightNow] + geometry.Z[leftNext]) * 0.5f))
                {
                    continue;
                }

                geometry.Triangles.Add(rightNow);
                geometry.Triangles.Add(leftNow);
                geometry.Triangles.Add(rightNext);
                geometry.Triangles.Add(leftNow);
                geometry.Triangles.Add(leftNext);
                geometry.Triangles.Add(rightNext);
            }

            return geometry;
        }
    }
}
