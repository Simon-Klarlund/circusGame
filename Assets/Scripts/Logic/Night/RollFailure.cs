namespace CircusGame.Night
{
    /// <summary>How a roll at the rolling table went wrong, if it did. Stored as a byte on the network.</summary>
    public enum RollFailure : byte
    {
        None = 0,

        /// <summary>Rolled too fast and tore the paper.</summary>
        Torn = 1,

        /// <summary>Too much blend: the paper won't close and it all spills.</summary>
        Overfilled = 2,

        /// <summary>The player walked away or gave up; nothing is used up.</summary>
        Cancelled = 3,
    }
}
