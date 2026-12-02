using System;

namespace CircusGame.Hire
{
    /// <summary>
    /// The marked field on the lot where the crew parks the truck before Stefan turns up (AR-7). An oriented rectangle
    /// on the ground: the truck counts as parked when its centre is inside. Engine-free, so it is tested with plain numbers.
    /// </summary>
    public static class ParkingZone
    {
        /// <summary>Half the field's size along the truck's length, in metres.</summary>
        public const float HalfLength = 5f;

        /// <summary>Half the field's size across, in metres.</summary>
        public const float HalfWidth = 3.2f;

        /// <summary>True when the point (x, z) is inside the field at (<paramref name="centerX"/>, <paramref name="centerZ"/>) turned <paramref name="yawDegrees"/>.</summary>
        public static bool Contains(float x, float z, float centerX, float centerZ, float yawDegrees)
        {
            var yaw = yawDegrees * Math.PI / 180.0;
            var dx = x - centerX;
            var dz = z - centerZ;
            // The field's forward axis is (sin yaw, cos yaw), like a Unity transform turned about Y.
            var along = dx * Math.Sin(yaw) + dz * Math.Cos(yaw);
            var across = dx * Math.Cos(yaw) - dz * Math.Sin(yaw);
            return Math.Abs(along) <= HalfLength && Math.Abs(across) <= HalfWidth;
        }
    }
}
