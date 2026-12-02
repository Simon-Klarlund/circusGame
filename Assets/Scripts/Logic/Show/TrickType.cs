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

        // Cigarette tricks (#43, CT-1 to CT-6): bonuses on top of a plain smoke ring, see CigaretteTrickTuning.
        RingThroughRing,
        DoubleRing,
        SmokeFromTop,
        StefanHop,

        // Stage combos (SB-11 to SB-13): bonuses on top of the stage tricks they chain, see StageComboTuning.
        Cannonball,
        SwingThroughRing,
        ClimbAndDive,
        BounceStreak,

        // PT-10: jumping through your own smoke ring, see CigaretteTrickTracker.TryDive.
        SmokeDive,
    }
}
