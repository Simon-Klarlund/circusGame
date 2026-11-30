namespace CircusGame.Show
{
    /// <summary>Good things a performer can do. Base points live in <see cref="ShowTuning"/>.</summary>
    public enum TrickType : byte
    {
        LadderPlaced,
        HoldSteady,
        GrabBeard,
        Pose,
        JumpFromLadder,
        Flip,
        Landing,
        SmokeRing,
        Bow,

        // Tricks on parts from the stage builder (docs/stage-builder.md, SB-7). Appended so the byte values above
        // stay the same.
        TrampolineBounce,
        RingDive,
        SwingLeap,
        RopeClimb,
    }
}
