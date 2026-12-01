namespace CircusGame.Night
{
    /// <summary>
    /// Every number of growing and drying tobacco (#37, spec sections 4.1 and 4.2, decision M3-3: short timers so the
    /// whole loop fits in one night). All [guess, tune after playtest].
    /// </summary>
    public static class GrowTuning
    {
        public const int PlantBoxCount = 4;
        public const int DryingHooks = 6;

        /// <summary>Seconds a watered plant needs from seed to harvest (about 6 minutes).</summary>
        public const float GrowSeconds = 360f;

        /// <summary>How fast a plant that was never watered grows, compared to a watered one.</summary>
        public const float UnwateredSpeed = 0.5f;

        /// <summary>Water within this many grown seconds of planting counts as "on time".</summary>
        public const float WaterWindowSeconds = 60f;

        /// <summary>Bundles of fresh leaves one harvest gives.</summary>
        public const int BundlesPerHarvest = 3;

        /// <summary>Quality of a leaf by care: never watered, watered late, watered on time.</summary>
        public const int QualityNeglected = 40;
        public const int QualityLateWater = 55;
        public const int QualityOnTimeWater = 80;

        /// <summary>Seconds a bundle needs on a hook to dry (about 3 minutes).</summary>
        public const float DrySeconds = 180f;

        /// <summary>Seconds after drying is done before the bundle turns brittle.</summary>
        public const float CrispAfterSeconds = 180f;

        /// <summary>Quality lost when a bundle hung too long (spec: still usable, but lower).</summary>
        public const int CrispQualityPenalty = 20;
    }
}
