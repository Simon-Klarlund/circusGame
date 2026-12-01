namespace CircusGame.Police
{
    /// <summary>What came of talking to a cellmate (#55). Sent as a byte; new values go at the end.</summary>
    public enum CellmateResult
    {
        /// <summary>The old-timer taught a legendary ability.</summary>
        AbilityGranted = 0,

        /// <summary>The old-timer already taught something during this stay.</summary>
        AbilityAlreadyGiven = 1,

        /// <summary>The tattoo artist inked a new face tattoo.</summary>
        TattooGiven = 2,

        /// <summary>The tattoo artist already inked one during this stay.</summary>
        TattooAlreadyGiven = 3,

        /// <summary>The cellmate had nothing to give (for example the ability pool was empty, or the swap offer was busy).</summary>
        NothingToGive = 4,
    }
}
