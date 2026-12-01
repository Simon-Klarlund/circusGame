using System;

namespace CircusGame.Show
{
    /// <summary>The geometry of the cigarette tricks (K2, issue #43). Plain C#, no Unity types.</summary>
    public static class CigaretteTrickRules
    {
        /// <summary>
        /// True when a ring blown from the shot's origin along its direction goes through the hoop, between
        /// <paramref name="minDistance"/> and <paramref name="maxDistance"/> metres away. Hoops seen edge-on never count.
        /// </summary>
        public static bool PassesThrough(in SmokeRingShot shot, in SmokeHoop hoop, float minDistance, float maxDistance)
        {
            var facing = shot.DirX * hoop.NormalX + shot.DirY * hoop.NormalY + shot.DirZ * hoop.NormalZ;
            if (Math.Abs(facing) < CigaretteTrickTuning.MinFacing)
            {
                return false;
            }

            var toCenterX = hoop.CenterX - shot.OriginX;
            var toCenterY = hoop.CenterY - shot.OriginY;
            var toCenterZ = hoop.CenterZ - shot.OriginZ;
            var t = (toCenterX * hoop.NormalX + toCenterY * hoop.NormalY + toCenterZ * hoop.NormalZ) / facing;
            if (t < minDistance || t > maxDistance)
            {
                return false;
            }

            var dx = shot.OriginX + shot.DirX * t - hoop.CenterX;
            var dy = shot.OriginY + shot.DirY * t - hoop.CenterY;
            var dz = shot.OriginZ + shot.DirZ * t - hoop.CenterZ;
            var reach = hoop.Radius + CigaretteTrickTuning.HoopMargin;
            return dx * dx + dy * dy + dz * dz <= reach * reach;
        }

        /// <summary>The hoop Stefan jumps through: a circle around her body, turned towards the one who blows.</summary>
        public static SmokeHoop StefanHoop(in SmokeRingShot shot, float stefanX, float stefanY, float stefanZ) =>
            new SmokeHoop(stefanX, stefanY + CigaretteTrickTuning.StefanHoopHeight, stefanZ, shot.DirX, shot.DirY, shot.DirZ,
                CigaretteTrickTuning.StefanHoopRadius);
    }
}
