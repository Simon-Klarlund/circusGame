using System;

namespace CircusGame.Show
{
    /// <summary>One smoke ring as the server sees it: when, from where, which way and how high the performer stood.</summary>
    public readonly struct SmokeRingShot
    {
        public readonly double Time;
        public readonly float OriginX, OriginY, OriginZ;
        public readonly float DirX, DirY, DirZ;
        public readonly float FeetY;

        /// <summary>The direction is normalised here; a zero direction becomes straight ahead (+Z).</summary>
        public SmokeRingShot(double time, float ox, float oy, float oz, float dx, float dy, float dz, float feetY)
        {
            Time = time;
            OriginX = ox;
            OriginY = oy;
            OriginZ = oz;
            FeetY = feetY;
            var length = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (length < 0.0001f)
            {
                DirX = 0f;
                DirY = 0f;
                DirZ = 1f;
            }
            else
            {
                DirX = dx / length;
                DirY = dy / length;
                DirZ = dz / length;
            }
        }
    }
}
