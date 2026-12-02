using System;

namespace CircusGame.Character
{
    /// <summary>
    /// The mouth as a strip of <see cref="Columns"/> columns, each with an upper and a lower lip point. Vertices 0..Columns-1 are the
    /// upper lip left to right, Columns..2*Columns-1 the lower lip. Runtime writes the points into a fixed mesh every frame.
    /// </summary>
    public static class MouthShape
    {
        public const int Columns = 9;
        public const int VertexCount = Columns * 2;
        const float k_ClosedGap = 0.004f;

        /// <summary>The triangles of the strip, facing +Z. Fixed, so it is built once.</summary>
        public static readonly int[] Triangles = BuildTriangles();

        static int[] BuildTriangles()
        {
            var triangles = new int[(Columns - 1) * 6];
            for (var c = 0; c < Columns - 1; c++)
            {
                int u0 = c, u1 = c + 1, l0 = Columns + c, l1 = Columns + c + 1;
                var i = c * 6;
                triangles[i] = u0;
                triangles[i + 1] = l0;
                triangles[i + 2] = u1;
                triangles[i + 3] = u1;
                triangles[i + 4] = l0;
                triangles[i + 5] = l1;
            }

            return triangles;
        }

        /// <summary>
        /// One column of the mouth. <paramref name="halfWidth"/> and <paramref name="centreY"/> are in metres; a smile lifts the corners,
        /// opening lifts the upper lip a little and drops the lower one, most in the middle.
        /// </summary>
        public static void Column(int column, float halfWidth, float centreY, float smile, float open, out float x, out float yUpper, out float yLower)
        {
            var u = column / (float)(Columns - 1) * 2f - 1f;
            var middle = 1f - u * u;
            x = u * halfWidth;
            var curve = smile * 0.02f * u * u;
            var lift = open * 0.006f * middle;
            var gap = k_ClosedGap + open * 0.05f * (float)Math.Pow(middle, 0.6);
            yUpper = centreY + curve + lift;
            yLower = centreY + curve - gap;
        }
    }
}
