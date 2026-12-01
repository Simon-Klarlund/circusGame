namespace CircusGame.Show
{
    /// <summary>
    /// Numbers for the stage act and the stage combos (SB-11 to SB-13). All values are guesses meant to be tuned after
    /// playtests. Combos are bonuses on top of the stage tricks they chain, scored through
    /// <see cref="HypeModel.ApplyTrick"/>, so repeating a combo gets boring like any other trick.
    /// </summary>
    public static class StageComboTuning
    {
        /// <summary>How long the stage act beat lasts (SB-11).</summary>
        public const float StageActSeconds = 18f;

        /// <summary>A ring dive this soon after a trampoline bounce is the cannonball.</summary>
        public const double CannonballWindowSeconds = 2.5;

        /// <summary>A ring dive this soon after a leap from the swing is the swing flight.</summary>
        public const double SwingThroughRingWindowSeconds = 2.5;

        /// <summary>A jump from the height this soon after climbing all the way up is the high dive.</summary>
        public const double ClimbAndDiveWindowSeconds = 5.0;

        /// <summary>Bounces closer together than this keep a trampoline streak going.</summary>
        public const double BounceGapSeconds = 2.0;

        /// <summary>This many bounces in a row pays the trampoline streak (once per streak).</summary>
        public const int BounceStreakLength = 4;

        /// <summary>The crowd starts counting out loud from this bounce in a streak (SB-14).</summary>
        public const int ChantFromBounce = 2;

        /// <summary>Base points, same scale as <see cref="ShowTuning.BasePoints"/>. A ring dive alone is 14.</summary>
        public static float BasePoints(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.Cannonball: return 18f;
                case TrickType.SwingThroughRing: return 20f;
                case TrickType.ClimbAndDive: return 14f;
                case TrickType.BounceStreak: return 10f;
                default: return 0f;
            }
        }

        /// <summary>True for the stage combos.</summary>
        public static bool IsCombo(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.Cannonball:
                case TrickType.SwingThroughRing:
                case TrickType.ClimbAndDive:
                case TrickType.BounceStreak:
                    return true;
                default:
                    return false;
            }
        }
    }
}
