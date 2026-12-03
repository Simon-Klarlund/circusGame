using System;

namespace CircusGame.Decor
{
    /// <summary>A turned rectangle on the ground (#502): the footprint of a piece, or an axis-aligned zone. Engine-free overlap tests.</summary>
    public readonly struct DecorFootprint
    {
        public readonly float X;
        public readonly float Z;
        public readonly float HalfWidth;
        public readonly float HalfDepth;
        public readonly float YawDegrees;

        public DecorFootprint(float x, float z, float halfWidth, float halfDepth, float yawDegrees)
        {
            X = x;
            Z = z;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            YawDegrees = yawDegrees;
        }

        // Local x axis (across) and z axis (front) in the ground plane, like a Unity transform turned about Y.
        void Axes(out double ax, out double az, out double bx, out double bz)
        {
            var yaw = YawDegrees * Math.PI / 180.0;
            ax = Math.Cos(yaw);
            az = -Math.Sin(yaw);
            bx = Math.Sin(yaw);
            bz = Math.Cos(yaw);
        }

        /// <summary>The farthest distance of the rectangle's corners from the axis (cx, cz) along the direction (dx, dz).</summary>
        double Radius(double dx, double dz)
        {
            Axes(out var ax, out var az, out var bx, out var bz);
            return HalfWidth * Math.Abs(ax * dx + az * dz) + HalfDepth * Math.Abs(bx * dx + bz * dz);
        }

        /// <summary>True when the two rectangles share any ground (touching edges do not count).</summary>
        public bool Overlaps(DecorFootprint other, float gap = 0f)
        {
            Axes(out var ax, out var az, out var bx, out var bz);
            other.Axes(out var cx, out var cz, out var dx, out var dz);
            var tx = other.X - X;
            var tz = other.Z - Z;
            var axes = new[] { new[] { ax, az }, new[] { bx, bz }, new[] { cx, cz }, new[] { dx, dz } };
            foreach (var axis in axes)
            {
                var distance = Math.Abs(tx * axis[0] + tz * axis[1]);
                if (distance >= Radius(axis[0], axis[1]) + other.Radius(axis[0], axis[1]) + gap - 1e-6)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>True when the rectangle touches the disc (<paramref name="cx"/>, <paramref name="cz"/>, <paramref name="radius"/>).</summary>
        public bool OverlapsCircle(float cx, float cz, float radius)
        {
            Axes(out var ax, out var az, out var bx, out var bz);
            var tx = cx - X;
            var tz = cz - Z;
            var u = Math.Max(-HalfWidth, Math.Min(HalfWidth, tx * ax + tz * az));
            var w = Math.Max(-HalfDepth, Math.Min(HalfDepth, tx * bx + tz * bz));
            var nx = X + u * ax + w * bx;
            var nz = Z + u * az + w * bz;
            var dx = cx - nx;
            var dz = cz - nz;
            return dx * dx + dz * dz < (double)radius * radius - 1e-9;
        }

        /// <summary>True when the whole rectangle is inside the square of half side <paramref name="half"/> round the origin.</summary>
        public bool InsideSquare(float half)
        {
            var reachX = Radius(1.0, 0.0);
            var reachZ = Radius(0.0, 1.0);
            return Math.Abs(X) + reachX <= half + 1e-6 && Math.Abs(Z) + reachZ <= half + 1e-6;
        }

        /// <summary>True when the point lies inside the rectangle grown by <paramref name="margin"/>.</summary>
        public bool Contains(float x, float z, float margin = 0f)
        {
            Axes(out var ax, out var az, out var bx, out var bz);
            var tx = x - X;
            var tz = z - Z;
            return Math.Abs(tx * ax + tz * az) <= HalfWidth + margin && Math.Abs(tx * bx + tz * bz) <= HalfDepth + margin;
        }
    }
}
