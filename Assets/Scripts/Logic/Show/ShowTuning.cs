using System;

namespace CircusGame.Show
{
    /// <summary>
    /// Every number for hype and score from docs/milestone-2.md sections 5 and 6. All values are guesses meant to
    /// be tuned after playtests. It is a plain serializable class so the rules can be unit tested without assets;
    /// it can become a ScriptableObject once someone wants to tune it in the Inspector.
    /// </summary>
    [Serializable]
    public sealed class ShowTuning
    {
        public float StartHype = 30f;
        public float MaxHype = 100f;

        /// <summary>Trick points are multiplied by this before they become hype.</summary>
        public float TrickScale = 0.5f;

        /// <summary>Each repeat of the same trick multiplies it by this (the audience gets bored).</summary>
        public float RepeatFactor = 0.6f;

        /// <summary>A trick within this many seconds of the cymbal counts as perfect timing.</summary>
        public float PerfectWindowSeconds = 0.3f;
        public float PerfectMultiplier = 1.5f;
        public float InBeatMultiplier = 1f;
        public float OffBeatMultiplier = 0.5f;

        public float DangerPerSecond = 2f;
        public float FirstFailBonus = 8f;
        public float LaterFailPenalty = 5f;
        public float IdleGraceSeconds = 5f;
        public float IdlePerSecond = 1f;
        public float SmokeInHallBonus = 5f;
        public float SmokeRingHitMultiplier = 2f;
        public float JudgeReactionHype = 1f;

        public float SuccessScore = 67f;
        public float JudgeMaxShift = 5f;

        /// <summary>Lower bounds of 2, 3, 4 and 5 stars.</summary>
        public float[] StarThresholds = { 20f, 40f, 67f, 85f };

        /// <summary>
        /// A performer standing at least this high on a built structure that sways counts as danger (SB-9), which
        /// pays <see cref="DangerPerSecond"/> like standing on Stefan's swaying ladder.
        /// </summary>
        public float StageDangerHeightMeters = 3f;

        public float BasePoints(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.LadderPlaced: return 6f;
                case TrickType.HoldSteady: return 2f;
                case TrickType.GrabBeard: return 10f;
                case TrickType.Pose: return 5f;
                case TrickType.JumpFromLadder: return 8f;
                case TrickType.Flip: return 15f;
                case TrickType.Landing: return 10f;
                case TrickType.SmokeRing: return 12f;
                case TrickType.Bow: return 3f;
                case TrickType.TrampolineBounce: return 6f;
                case TrickType.RingDive: return 14f;
                case TrickType.SwingLeap: return 12f;
                case TrickType.RopeClimb: return 7f;
                case TrickType.Cannonball:
                case TrickType.SwingThroughRing:
                case TrickType.ClimbAndDive:
                case TrickType.BounceStreak:
                    return StageComboTuning.BasePoints(trick);
                default: return CigaretteTrickTuning.BasePoints(trick);
            }
        }

        /// <summary>Continuous tricks are paid per second and never get boring.</summary>
        public static bool IsContinuous(TrickType trick) => trick == TrickType.HoldSteady;
    }
}
