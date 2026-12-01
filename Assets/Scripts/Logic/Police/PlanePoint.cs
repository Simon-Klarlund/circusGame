using System;

namespace CircusGame.Police
{
    /// <summary>A point on the ground (x and z in metres), so the police rules need no engine vector.</summary>
    public readonly struct PlanePoint : IEquatable<PlanePoint>
    {
        public PlanePoint(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float X { get; }

        public float Z { get; }

        public float DistanceTo(PlanePoint other)
        {
            var dx = other.X - X;
            var dz = other.Z - Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public bool Equals(PlanePoint other) => X == other.X && Z == other.Z;

        public override bool Equals(object obj) => obj is PlanePoint other && Equals(other);

        public override int GetHashCode() => X.GetHashCode() * 397 ^ Z.GetHashCode();

        public override string ToString() => $"({X:0.##}, {Z:0.##})";
    }
}
