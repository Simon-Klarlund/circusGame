using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// What one pack does to its smoker on stage once they have smoked from it (M4-5): factors for movement and the
    /// ladder, coughs, stumbles and extra hype. Made by <see cref="StageBlendEffects.For"/>; <see cref="None"/> changes nothing.
    /// </summary>
    public readonly struct StageBlendModifiers
    {
        public static readonly StageBlendModifiers None = new StageBlendModifiers(Additive.None, StageBlendEffects.DefaultPackQuality,
            false, false, false, 1f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f);

        public StageBlendModifiers(Additive additive, int quality, bool isTopQuality, bool isPoorQuality, bool isBadBatch,
            float swayFactor, float moveSpeedFactor, float jumpHeightFactor, float jumpPointsFactor, float coughIntervalSeconds,
            float ringCoughChance, float ringBonusHype, float badBatchHypeLoss, float stumbleIntervalSeconds, float wobbleDegrees)
        {
            Additive = additive;
            Quality = quality;
            IsTopQuality = isTopQuality;
            IsPoorQuality = isPoorQuality;
            IsBadBatch = isBadBatch;
            SwayFactor = swayFactor;
            MoveSpeedFactor = moveSpeedFactor;
            JumpHeightFactor = jumpHeightFactor;
            JumpPointsFactor = jumpPointsFactor;
            CoughIntervalSeconds = coughIntervalSeconds;
            RingCoughChance = ringCoughChance;
            RingBonusHype = ringBonusHype;
            BadBatchHypeLoss = badBatchHypeLoss;
            StumbleIntervalSeconds = stumbleIntervalSeconds;
            WobbleDegrees = wobbleDegrees;
        }

        public Additive Additive { get; }

        /// <summary>The pack's quality, 0 to 100. Also what the sickness rules get for each cigarette (SY-1).</summary>
        public int Quality { get; }

        public bool IsTopQuality { get; }

        public bool IsPoorQuality { get; }

        /// <summary>A bad batch replaces the blend's effect: you are wrecked (K6).</summary>
        public bool IsBadBatch { get; }

        /// <summary>Multiplies the ladder's sway noise while the smoker stands on it or holds it.</summary>
        public float SwayFactor { get; }

        /// <summary>Multiplies walking, running and climbing speed.</summary>
        public float MoveSpeedFactor { get; }

        /// <summary>Multiplies the jump height when jumping from high up (the jump off the ladder).</summary>
        public float JumpHeightFactor { get; }

        /// <summary>Multiplies the points for the jump from the ladder.</summary>
        public float JumpPointsFactor { get; }

        /// <summary>Seconds between coughs on stage, or 0 for none.</summary>
        public float CoughIntervalSeconds { get; }

        /// <summary>Chance (0 to 1) that a smoke ring ends in a cough instead of a trick.</summary>
        public float RingCoughChance { get; }

        /// <summary>Extra hype each smoke ring in the hall gives, on top of <see cref="ShowTuning.SmokeInHallBonus"/>.</summary>
        public float RingBonusHype { get; }

        /// <summary>Hype the audience loses once, when the smoker gets wrecked by a bad batch.</summary>
        public float BadBatchHypeLoss { get; }

        /// <summary>Seconds between stumbles, or 0 for none.</summary>
        public float StumbleIntervalSeconds { get; }

        /// <summary>How far (degrees) the smoker's view rolls back and forth, or 0.</summary>
        public float WobbleDegrees { get; }

        /// <summary>True when the pack does something on stage beyond a plain smoke ring.</summary>
        public bool HasEffect => Additive != Additive.None || IsTopQuality || IsPoorQuality || IsBadBatch;
    }
}
