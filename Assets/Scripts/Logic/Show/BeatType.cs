namespace CircusGame.Show
{
    /// <summary>The beats of Stefan's act "Beard and Ladder" (docs/milestone-2.md, section 4).</summary>
    public enum BeatType : byte
    {
        PlaceLadder,
        HoldLadder,
        GrabBeard,
        FreeAct,
        SmokeRing,
        Jump,
        Bow,
        /// <summary>The short version without a ladder: Stefan throws the performer up with her beard.</summary>
        BeardLift,
        /// <summary>The stage act (SB-11): only when the ring has a built part that gives a trick.</summary>
        StageAct,
    }
}
