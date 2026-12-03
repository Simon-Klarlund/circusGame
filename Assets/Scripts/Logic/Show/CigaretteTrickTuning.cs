namespace CircusGame.Show
{
    /// <summary>
    /// Every number for the cigarette tricks (CT-1 to CT-6, issue #43): a bonus on top of the plain smoke ring. All
    /// values are guesses meant to be tuned after playtests.
    /// </summary>
    public static class CigaretteTrickTuning
    {
        /// <summary>A second ring must be blown within this many seconds of the first to count as a double ring.</summary>
        public const float DoubleRingWindowSeconds = 2.4f;

        /// <summary>Feet at least this high count as blowing from the top of the ladder (the ladder's top is 2.4 m).</summary>
        public const float TopRingMinFeetY = 2.2f;

        /// <summary>A ring only counts through a stage ring at most this far from the mouth.</summary>
        public const float StageRingMaxDistance = 14f;

        /// <summary>Extra radius on every hoop, so a smoke ring blown by hand does not have to be perfect.</summary>
        public const float HoopMargin = 0.15f;

        /// <summary>Hoops seen edge-on (the ring's direction against the hoop's normal) do not count.</summary>
        public const float MinFacing = 0.25f;

        /// <summary>Stefan's hop hoop: radius, height of its centre and the distances she hops from.</summary>
        public const float StefanHoopRadius = 0.6f;
        public const float StefanHoopHeight = 0.9f;
        public const float StefanHopMinDistance = 2f;
        public const float StefanHopMaxDistance = 9f;

        /// <summary>The same performer can only get Stefan to hop this often.</summary>
        public const float StefanHopCooldownSeconds = 8f;

        /// <summary>
        /// Smoke dive (PT-10): the body (feet to head) must come this close to your own ring's plane and centre. The
        /// ring must be at least the minimum age, so standing in it as you blow does not count.
        /// </summary>
        public const float DivePlaneDistance = 0.5f;
        public const float DiveMargin = 0.45f;
        public const float DiveMinRingAge = 0.35f;
        public const float DiveMinFeetY = 0.5f;
        public const float BodyHeight = 1.8f;

        public static bool IsCigaretteTrick(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.RingThroughRing:
                case TrickType.DoubleRing:
                case TrickType.SmokeFromTop:
                case TrickType.StefanHop:
                case TrickType.SmokeDive:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Base points, same scale as <see cref="ShowTuning.BasePoints"/>. The plain ring is 12.</summary>
        public static float BasePoints(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.RingThroughRing: return 10f;
                case TrickType.DoubleRing: return 9f;
                case TrickType.SmokeFromTop: return 7f;
                case TrickType.StefanHop: return 11f;
                case TrickType.SmokeDive: return 14f;
                default: return 0f;
            }
        }
    }
}
