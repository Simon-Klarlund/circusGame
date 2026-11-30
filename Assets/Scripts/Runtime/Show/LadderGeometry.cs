using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Shape of the grey-box ladder, shared by the server's rules and the local view. The ladder stands with its
    /// base at the position, climbing face towards local −Z, a small standing platform at the top towards +Z, and
    /// sways sideways (around its local Z axis).
    /// </summary>
    public static class LadderGeometry
    {
        public const float Height = 3.6f;
        public const float Width = 0.6f;
        public static readonly Vector3 PlatformCenterLocal = new Vector3(0f, Height - 0.075f, 0.35f);
        public static readonly Vector3 PlatformSize = new Vector3(0.9f, 0.15f, 0.8f);
        public static readonly Vector3 ClimbZoneCenterLocal = new Vector3(0f, 1.85f, -0.45f);
        public static readonly Vector3 ClimbZoneSize = new Vector3(1.0f, 3.7f, 0.8f);

        /// <summary>Above this sway (degrees) the ladder falls over.</summary>
        public const float FallAngle = 22f;

        public static Quaternion Rotation(float yaw, float sway) => Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, sway);

        /// <summary>World position of the middle of the top platform's upper surface.</summary>
        public static Vector3 TopCenter(Vector3 basePosition, float yaw, float sway)
        {
            return basePosition + Rotation(yaw, sway) * new Vector3(0f, Height, PlatformCenterLocal.z);
        }

        public static bool IsOnTop(Vector3 feet, Vector3 basePosition, float yaw, float sway)
        {
            var top = TopCenter(basePosition, yaw, sway);
            var flat = feet - top;
            var height = flat.y;
            flat.y = 0f;
            return flat.magnitude < 0.9f && height > -0.5f && height < 1.0f;
        }

        public static bool IsInClimbZone(Vector3 feet, Vector3 basePosition, float yaw, float sway)
        {
            var local = Quaternion.Inverse(Rotation(yaw, sway)) * (feet + Vector3.up * 0.1f - basePosition) - ClimbZoneCenterLocal;
            return Mathf.Abs(local.x) <= ClimbZoneSize.x * 0.5f && Mathf.Abs(local.y) <= ClimbZoneSize.y * 0.5f &&
                   Mathf.Abs(local.z) <= ClimbZoneSize.z * 0.5f;
        }

        public static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
