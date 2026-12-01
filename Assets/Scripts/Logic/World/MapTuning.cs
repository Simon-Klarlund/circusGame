namespace CircusGame.World
{
    /// <summary>Numbers for the phone's map page (#85, TM-1, TM-2): which part of the yard it shows and when the police bear is on it.</summary>
    public static class MapTuning
    {
        // The grey-box yard is 60 x 60 m around the origin (GreyboxLevel), and the back room and the drop-off points are inside it.
        public const float MinX = -30f;
        public const float MaxX = 30f;
        public const float MinZ = -30f;
        public const float MaxZ = 30f;

        /// <summary>The bear shows on the map only when at least one player is this close to it, so someone really can see it (TM-2).</summary>
        public const float BearVisibleRange = 20f;
    }
}
