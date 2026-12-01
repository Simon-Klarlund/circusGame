using System;

namespace CircusGame.Show
{
    /// <summary>
    /// A flat circle in space that a smoke ring can be blown through. Plain floats instead of vectors, so the rules
    /// stay engine-free.
    /// </summary>
    public readonly struct SmokeHoop
    {
        public readonly float CenterX, CenterY, CenterZ;
        public readonly float NormalX, NormalY, NormalZ;
        public readonly float Radius;

        /// <summary>The normal is normalised here; a zero normal becomes straight ahead (+Z).</summary>
        public SmokeHoop(float cx, float cy, float cz, float nx, float ny, float nz, float radius)
        {
            CenterX = cx;
            CenterY = cy;
            CenterZ = cz;
            var length = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (length < 0.0001f)
            {
                NormalX = 0f;
                NormalY = 0f;
                NormalZ = 1f;
            }
            else
            {
                NormalX = nx / length;
                NormalY = ny / length;
                NormalZ = nz / length;
            }

            Radius = radius;
        }
    }
}
