namespace CircusGame.Show
{
    /// <summary>Which <see cref="TrickFamily"/> each trick belongs to, and which tricks an audience never tires of (#105).</summary>
    public static class TrickFamilies
    {
        public static TrickFamily Of(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.Pose:
                case TrickType.JumpFromLadder:
                case TrickType.Flip:
                case TrickType.Landing:
                    return TrickFamily.Ladder;
                case TrickType.SmokeRing:
                case TrickType.RingThroughRing:
                case TrickType.DoubleRing:
                case TrickType.SmokeFromTop:
                case TrickType.StefanHop:
                case TrickType.SmokeDive:
                    return TrickFamily.Smoke;
                case TrickType.TrampolineBounce:
                case TrickType.RingDive:
                case TrickType.SwingLeap:
                case TrickType.RopeClimb:
                case TrickType.Cannonball:
                case TrickType.SwingThroughRing:
                case TrickType.ClimbAndDive:
                case TrickType.BounceStreak:
                    return TrickFamily.Stage;
                default:
                    return TrickFamily.Routine;
            }
        }

        /// <summary>
        /// The steps every show has to do (putting the ladder up, holding it, the bow) never bore a town and never
        /// count as new (TA-2), so the act itself isn't punished for being the act.
        /// </summary>
        public static bool IsFixedStep(TrickType trick) =>
            trick == TrickType.LadderPlaced || trick == TrickType.HoldSteady || trick == TrickType.Bow ||
            ShowTuning.IsContinuous(trick);

        /// <summary>Name of a family, lower case, for player-facing lines.</summary>
        public static string Name(TrickFamily family)
        {
            switch (family)
            {
                case TrickFamily.Ladder: return "ladder jumps";
                case TrickFamily.Smoke: return "smoke tricks";
                case TrickFamily.Stage: return "stage tricks";
                default: return "beard and bowing";
            }
        }
    }
}
