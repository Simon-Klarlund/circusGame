namespace CircusGame.Stage
{
    /// <summary>How big the buildable stage is and how many parts it may hold. The numbers are guesses.</summary>
    public sealed class StageLimits
    {
        /// <summary>16 × 16 m floor, 12 m high, 250 parts.</summary>
        public static readonly StageLimits Default = new StageLimits(32, 48, 250);

        /// <summary>
        /// The stage inside the show ring (SB-10): 6 × 6 m so the corners stay inside the 4.5 m ring curb, 9 m high
        /// so it stays under the big top, 80 parts.
        /// </summary>
        public static readonly StageLimits Ring = new StageLimits(12, 36, 80);

        /// <summary>Half the floor width in grid units; the floor runs from -HalfWidth to +HalfWidth in X and Z.</summary>
        public int HalfWidthUnits { get; }

        public int MaxHeightUnits { get; }

        public int MaxParts { get; }

        public StageLimits(int halfWidthUnits, int maxHeightUnits, int maxParts)
        {
            HalfWidthUnits = halfWidthUnits;
            MaxHeightUnits = maxHeightUnits;
            MaxParts = maxParts;
        }

        public float HalfWidthMeters => HalfWidthUnits * StageGrid.MetersPerUnit;
    }
}
