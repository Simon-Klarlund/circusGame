namespace CircusGame.EasterEggs
{
    /// <summary>Every number of the easter-egg houses in one place, so they can be retuned [guess].</summary>
    public static class EasterEggTuning
    {
        /// <summary>How close (flat, metres) a player must be to a house's door to knock.</summary>
        public const float KnockRadius = 3f;

        /// <summary>Extra metres the host allows on top of <see cref="KnockRadius"/>, because the client's position lags a little.</summary>
        public const float ServerKnockSlack = 1.5f;

        /// <summary>How close (flat, metres) a player must stand to the hidden plate to press it.</summary>
        public const float PlateRadius = 0.9f;

        /// <summary>Seconds someone must stand on the plate before the hatch clicks open.</summary>
        public const float PlateSecondsToOpen = 2.5f;

        /// <summary>The progress drains this many times faster than it fills when nobody stands on the plate.</summary>
        public const float PlateDrainFactor = 2f;

        /// <summary>Lowest pack quality the fortune teller accepts: the show's "top quality" line (0 to 100).</summary>
        public const int MinPackQuality = CircusGame.Night.RollQuality.TopQualityFrom;

        /// <summary>Seconds a house's answer stays on screen.</summary>
        public const float MessageSeconds = 5f;
    }
}
