namespace CircusGame.Decor
{
    /// <summary>
    /// Ground that decor must keep clear of (#502): the tent, the booth plaza, the lanes, the back room, the caravan, the truck's
    /// parking field. A zone is a disc or an upright rectangle. A <see cref="IsPath"/> zone is a way people walk, which the entrance gate may straddle.
    /// </summary>
    public readonly struct DecorZone
    {
        public readonly string Name;
        public readonly bool IsCircle;
        public readonly float X;
        public readonly float Z;

        /// <summary>The radius of a disc, or half the width (x) of a rectangle.</summary>
        public readonly float A;

        /// <summary>Half the depth (z) of a rectangle; unused for a disc.</summary>
        public readonly float B;

        public readonly bool IsPath;

        DecorZone(string name, bool isCircle, float x, float z, float a, float b, bool isPath)
        {
            Name = name;
            IsCircle = isCircle;
            X = x;
            Z = z;
            A = a;
            B = b;
            IsPath = isPath;
        }

        public static DecorZone Circle(string name, float x, float z, float radius, bool isPath = false) => new DecorZone(name, true, x, z, radius, 0f, isPath);

        /// <summary>A rectangle from (<paramref name="minX"/>, <paramref name="minZ"/>) to (<paramref name="maxX"/>, <paramref name="maxZ"/>).</summary>
        public static DecorZone Rect(string name, float minX, float minZ, float maxX, float maxZ, bool isPath = false) =>
            new DecorZone(name, false, (minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f, (maxX - minX) * 0.5f, (maxZ - minZ) * 0.5f, isPath);

        /// <summary>True when a piece with this footprint would stand on the zone.</summary>
        public bool Hits(DecorFootprint footprint) =>
            IsCircle ? footprint.OverlapsCircle(X, Z, A) : footprint.Overlaps(new DecorFootprint(X, Z, A, B, 0f));
    }
}
