namespace CircusGame.Show
{
    /// <summary>The beats of Stefan's act "Beard and Ladder" (docs/milestone-2.md, section 4).</summary>
    public enum BeatType : byte
    {
        PlaceLadder,
        /// <summary>Stefan holds the ladder while the performers climb to the top (PT-10; was "hold the ladder").</summary>
        ClimbLadder,
        /// <summary>No longer in the act (PT-10): Stefan stays at the foot of the ladder. Kept so the values stay the same.</summary>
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
