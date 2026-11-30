namespace CircusGame.Show
{
    /// <summary>Funny failures. The first big one in a show makes the audience laugh (hype up); later ones cost hype.</summary>
    public enum FailType : byte
    {
        LadderFell,
        FellDown,
        LandedBadly,
        Coughed,
        MissedBeard,
        BowedWrong,
        HitByProp,
        LadderNotPlaced,

        /// <summary>A built structure toppled while a performer stood on it (SB-9).</summary>
        StageCollapsed,
    }
}
