namespace CircusGame.Night
{
    /// <summary>What came out of one roll at the rolling table.</summary>
    public enum RollOutcome
    {
        /// <summary>The host refused: no blend, no paper, or full hands.</summary>
        Rejected,
        Cancelled,
        Torn,
        Overfilled,

        /// <summary>Rolled, but under 30 quality: it falls apart in your hand. Funny, and gone.</summary>
        FellApart,
        Normal,
        TopQuality,
    }
}
