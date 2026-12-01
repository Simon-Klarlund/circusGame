using System;

namespace CircusGame.Show
{
    /// <summary>
    /// One recorded pose for the replay (#20): a position, a rotation as a quaternion, the head's pitch (only known for
    /// the local player, since other players' pitch is not synced) and whether the thing was visible. Engine-free, so
    /// the blend between two samples is tested without Unity.
    /// </summary>
    public readonly struct ReplayPose
    {
        /// <summary>Two samples further apart than this were a teleport: the replay jumps instead of sliding.</summary>
        public const float SnapDistance = 4f;

        public ReplayPose(float x, float y, float z, float qx, float qy, float qz, float qw, float pitch = 0f, bool visible = true)
        {
            X = x;
            Y = y;
            Z = z;
            Qx = qx;
            Qy = qy;
            Qz = qz;
            Qw = qw;
            Pitch = pitch;
            Visible = visible;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float Qx { get; }
        public float Qy { get; }
        public float Qz { get; }
        public float Qw { get; }
        public float Pitch { get; }
        public bool Visible { get; }

        public static ReplayPose Hidden => new ReplayPose(0f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, false);

        /// <summary>A pose turned <paramref name="yawDegrees"/> around the up axis (Unity's left-handed Y rotation).</summary>
        public static ReplayPose FromYaw(float x, float y, float z, float yawDegrees, float pitch = 0f)
        {
            var half = yawDegrees * (Math.PI / 180.0) * 0.5;
            return new ReplayPose(x, y, z, 0f, (float)Math.Sin(half), 0f, (float)Math.Cos(half), pitch);
        }

        /// <summary>
        /// The pose a fraction <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>: position
        /// and pitch in a straight line, rotation by normalized lerp along the short way. A teleport or a change of
        /// visibility switches at the halfway point instead.
        /// </summary>
        public static ReplayPose Blend(ReplayPose a, ReplayPose b, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var dz = b.Z - a.Z;
            if (a.Visible != b.Visible || dx * dx + dy * dy + dz * dz > SnapDistance * SnapDistance)
            {
                return t < 0.5f ? a : b;
            }

            var dot = a.Qx * b.Qx + a.Qy * b.Qy + a.Qz * b.Qz + a.Qw * b.Qw;
            var sign = dot < 0f ? -1f : 1f;
            var qx = a.Qx + (b.Qx * sign - a.Qx) * t;
            var qy = a.Qy + (b.Qy * sign - a.Qy) * t;
            var qz = a.Qz + (b.Qz * sign - a.Qz) * t;
            var qw = a.Qw + (b.Qw * sign - a.Qw) * t;
            var length = (float)Math.Sqrt(qx * qx + qy * qy + qz * qz + qw * qw);
            if (length < 1e-6f)
            {
                qx = 0f;
                qy = 0f;
                qz = 0f;
                qw = 1f;
                length = 1f;
            }

            return new ReplayPose(a.X + dx * t, a.Y + dy * t, a.Z + dz * t, qx / length, qy / length, qz / length, qw / length,
                a.Pitch + (b.Pitch - a.Pitch) * t, a.Visible);
        }
    }
}
