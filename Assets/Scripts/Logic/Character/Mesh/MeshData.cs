using System;
using System.Collections.Generic;

namespace CircusGame.Character
{
    /// <summary>
    /// Engine-free triangle mesh (positions, normals, grey vertex shade, triangles) that the character meshes are built from.
    /// Runtime turns one into a Unity <c>Mesh</c> once per shape key. Winding is counter-clockwise seen from outside, so a closed
    /// mesh has a positive <see cref="SignedVolume"/>. Normals are area-weighted averages over shared vertices (soft shading).
    /// </summary>
    public sealed class MeshData
    {
        readonly List<float> m_Positions = new List<float>();
        readonly List<float> m_Shades = new List<float>();
        readonly List<float> m_Tints = new List<float>();
        float m_TintR = 1f, m_TintG = 1f, m_TintB = 1f;
        readonly List<int> m_Triangles = new List<int>();
        float[] m_Normals = new float[0];

        public int VertexCount => m_Positions.Count / 3;
        public int TriangleCount => m_Triangles.Count / 3;

        /// <summary>x, y, z per vertex.</summary>
        public float[] Positions => m_Positions.ToArray();

        /// <summary>Unit normals, x, y, z per vertex.</summary>
        public float[] Normals => (float[])m_Normals.Clone();

        /// <summary>One brightness per vertex, 0 (dark crease) to 1 (highlight), used as a grey vertex colour.</summary>
        public float[] Shades => m_Shades.ToArray();

        public int[] Triangles => m_Triangles.ToArray();

        /// <summary>r, g, b per vertex (0 to 1), the colour the vertex was added with; white unless <see cref="SetTint"/> was used. Multiplied with the shade.</summary>
        public float[] Tints => m_Tints.ToArray();

        /// <summary>Sets the colour of every vertex added from now on (vehicles and items paint logos and trim this way).</summary>
        public MeshData SetTint(float r, float g, float b)
        {
            m_TintR = r;
            m_TintG = g;
            m_TintB = b;
            return this;
        }

        /// <summary>Recolours every vertex already added (for a loft built by <see cref="RingLoft"/>, which has no tint of its own).</summary>
        public MeshData TintAll(float r, float g, float b)
        {
            for (var i = 0; i < VertexCount; i++)
            {
                m_Tints[i * 3] = r;
                m_Tints[i * 3 + 1] = g;
                m_Tints[i * 3 + 2] = b;
            }

            return this;
        }

        public float TintR(int i) => m_Tints[i * 3];
        public float TintG(int i) => m_Tints[i * 3 + 1];
        public float TintB(int i) => m_Tints[i * 3 + 2];

        public int AddVertex(float x, float y, float z, float shade = 0.9f)
        {
            m_Positions.Add(x);
            m_Positions.Add(y);
            m_Positions.Add(z);
            m_Shades.Add(shade);
            m_Tints.Add(m_TintR);
            m_Tints.Add(m_TintG);
            m_Tints.Add(m_TintB);
            return VertexCount - 1;
        }

        /// <summary>Adds a triangle; one with a repeated vertex (a pole) is skipped.</summary>
        public void AddTriangle(int a, int b, int c)
        {
            if (a == b || b == c || a == c)
            {
                return;
            }

            m_Triangles.Add(a);
            m_Triangles.Add(b);
            m_Triangles.Add(c);
        }

        public float X(int i) => m_Positions[i * 3];
        public float Y(int i) => m_Positions[i * 3 + 1];
        public float Z(int i) => m_Positions[i * 3 + 2];
        public float Shade(int i) => m_Shades[i];

        /// <summary>Multiplies the shade of vertices for which <paramref name="shadeAt"/> (x, y, z) returns a value, e.g. a crease.</summary>
        public MeshData ScaleShade(Func<float, float, float, float> shadeAt)
        {
            for (var i = 0; i < VertexCount; i++)
            {
                m_Shades[i] = Math.Max(0f, Math.Min(1f, m_Shades[i] * shadeAt(X(i), Y(i), Z(i))));
            }

            return this;
        }

        /// <summary>Moves every vertex by the offset <paramref name="offset"/> (x, y, z) returns, e.g. a sagging roof ridge.</summary>
        public MeshData Warp(Func<float, float, float, (float dx, float dy, float dz)> offset)
        {
            for (var i = 0; i < VertexCount; i++)
            {
                var (dx, dy, dz) = offset(X(i), Y(i), Z(i));
                m_Positions[i * 3] += dx;
                m_Positions[i * 3 + 1] += dy;
                m_Positions[i * 3 + 2] += dz;
            }

            RecalculateNormals();
            return this;
        }

        public MeshData Translate(float x, float y, float z)
        {
            for (var i = 0; i < VertexCount; i++)
            {
                m_Positions[i * 3] += x;
                m_Positions[i * 3 + 1] += y;
                m_Positions[i * 3 + 2] += z;
            }

            return this;
        }

        public MeshData Scale(float x, float y, float z)
        {
            for (var i = 0; i < VertexCount; i++)
            {
                m_Positions[i * 3] *= x;
                m_Positions[i * 3 + 1] *= y;
                m_Positions[i * 3 + 2] *= z;
            }

            if (x * y * z < 0f)
            {
                FlipWinding();
            }

            RecalculateNormals();
            return this;
        }

        public MeshData RotateX(float degrees)
        {
            var (s, c) = SinCos(degrees);
            for (var i = 0; i < VertexCount; i++)
            {
                var y = m_Positions[i * 3 + 1];
                var z = m_Positions[i * 3 + 2];
                m_Positions[i * 3 + 1] = y * c - z * s;
                m_Positions[i * 3 + 2] = y * s + z * c;
            }

            RecalculateNormals();
            return this;
        }

        public MeshData RotateY(float degrees)
        {
            var (s, c) = SinCos(degrees);
            for (var i = 0; i < VertexCount; i++)
            {
                var x = m_Positions[i * 3];
                var z = m_Positions[i * 3 + 2];
                m_Positions[i * 3] = x * c + z * s;
                m_Positions[i * 3 + 2] = -x * s + z * c;
            }

            RecalculateNormals();
            return this;
        }

        public MeshData RotateZ(float degrees)
        {
            var (s, c) = SinCos(degrees);
            for (var i = 0; i < VertexCount; i++)
            {
                var x = m_Positions[i * 3];
                var y = m_Positions[i * 3 + 1];
                m_Positions[i * 3] = x * c - y * s;
                m_Positions[i * 3 + 1] = x * s + y * c;
            }

            RecalculateNormals();
            return this;
        }

        /// <summary>Copies another mesh into this one (its vertices stay separate, so seams keep their own normals).</summary>
        public MeshData Append(MeshData other)
        {
            var offset = VertexCount;
            m_Positions.AddRange(other.m_Positions);
            m_Shades.AddRange(other.m_Shades);
            m_Tints.AddRange(other.m_Tints);
            foreach (var index in other.m_Triangles)
            {
                m_Triangles.Add(index + offset);
            }

            RecalculateNormals();
            return this;
        }

        public MeshData Clone() => new MeshData().Append(this);

        /// <summary>A copy flipped across x (left hand to right hand), with the winding reversed to stay outward.</summary>
        public MeshData Mirrored() => Clone().Scale(-1f, 1f, 1f);

        void FlipWinding()
        {
            for (var i = 0; i < m_Triangles.Count; i += 3)
            {
                var tmp = m_Triangles[i + 1];
                m_Triangles[i + 1] = m_Triangles[i + 2];
                m_Triangles[i + 2] = tmp;
            }
        }

        public void RecalculateNormals()
        {
            var normals = new float[m_Positions.Count];
            for (var t = 0; t < m_Triangles.Count; t += 3)
            {
                int a = m_Triangles[t], b = m_Triangles[t + 1], c = m_Triangles[t + 2];
                float ux = X(b) - X(a), uy = Y(b) - Y(a), uz = Z(b) - Z(a);
                float vx = X(c) - X(a), vy = Y(c) - Y(a), vz = Z(c) - Z(a);
                // The cross product's length is twice the triangle area, which weights the average by area.
                float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                foreach (var v in new[] { a, b, c })
                {
                    normals[v * 3] += nx;
                    normals[v * 3 + 1] += ny;
                    normals[v * 3 + 2] += nz;
                }
            }

            for (var i = 0; i < VertexCount; i++)
            {
                float x = normals[i * 3], y = normals[i * 3 + 1], z = normals[i * 3 + 2];
                var length = (float)Math.Sqrt(x * x + y * y + z * z);
                if (length < 1e-9f)
                {
                    normals[i * 3 + 1] = 1f;
                    continue;
                }

                normals[i * 3] = x / length;
                normals[i * 3 + 1] = y / length;
                normals[i * 3 + 2] = z / length;
            }

            m_Normals = normals;
        }

        /// <summary>Volume enclosed by the triangles; positive when the winding faces outward.</summary>
        public float SignedVolume()
        {
            double volume = 0;
            for (var t = 0; t < m_Triangles.Count; t += 3)
            {
                int a = m_Triangles[t], b = m_Triangles[t + 1], c = m_Triangles[t + 2];
                volume += X(a) * (Y(b) * Z(c) - Z(b) * Y(c)) - Y(a) * (X(b) * Z(c) - Z(b) * X(c)) + Z(a) * (X(b) * Y(c) - Y(b) * X(c));
            }

            return (float)(volume / 6.0);
        }

        /// <summary>
        /// Number of edges that are not shared by exactly one triangle going each way. 0 means the surface is closed and
        /// consistently wound (no holes, no flipped faces).
        /// </summary>
        public int OpenEdgeCount()
        {
            var edges = new Dictionary<long, int>();
            for (var t = 0; t < m_Triangles.Count; t += 3)
            {
                for (var k = 0; k < 3; k++)
                {
                    long a = m_Triangles[t + k], b = m_Triangles[t + (k + 1) % 3];
                    var key = a * 1_000_000L + b;
                    edges.TryGetValue(key, out var count);
                    edges[key] = count + 1;
                }
            }

            var open = 0;
            foreach (var pair in edges)
            {
                long a = pair.Key / 1_000_000L, b = pair.Key % 1_000_000L;
                if (pair.Value != 1 || !edges.TryGetValue(b * 1_000_000L + a, out var back) || back != 1)
                {
                    open++;
                }
            }

            return open;
        }

        static (float sin, float cos) SinCos(float degrees)
        {
            var radians = degrees * (float)Math.PI / 180f;
            return ((float)Math.Sin(radians), (float)Math.Cos(radians));
        }
    }
}
