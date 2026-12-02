namespace CircusGame.World
{
    /// <summary>Numbers for the phone's map page (#85, TM-1, TM-2): which part of the yard it shows and when the police bear is on it.</summary>
    public static class MapTuning
    {
        // The whole 1 x 1 km play area (open world), the same bounds as BrailaTownLayout.Area*.
        public const float MinX = BrailaTownLayout.AreaMinX;
        public const float MaxX = BrailaTownLayout.AreaMaxX;
        public const float MinZ = BrailaTownLayout.AreaMinZ;
        public const float MaxZ = BrailaTownLayout.AreaMaxZ;

        /// <summary>The bear shows on the map only when at least one player is this close to it, so someone really can see it (TM-2).</summary>
        public const float BearVisibleRange = 20f;
    }
}
