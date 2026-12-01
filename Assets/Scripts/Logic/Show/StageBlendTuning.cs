using System;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// Every number for blends smoked in the show (docs/milestone-4.md section 7, decisions M4-5 and SC-1 to SC-5).
    /// All values are guesses meant to be tuned after playtests, like <see cref="ShowTuning"/>.
    /// </summary>
    [Serializable]
    public sealed class StageBlendTuning
    {
        /// <summary>From this quality a pack is top quality. Same line as the night's rolling (<see cref="RollQuality.TopQualityFrom"/>).</summary>
        public int TopQualityFrom = RollQuality.TopQualityFrom;

        /// <summary>Under this quality a pack is poor and makes you cough (milestone 4, section 7: 30 to 49).</summary>
        public int PoorQualityBelow = 50;

        /// <summary>At or under this quality a pack is a bad batch (<see cref="BlendCalculator.BadBatchQuality"/>, SY-3).</summary>
        public int BadBatchQualityAtMost = BlendCalculator.BadBatchQuality;

        /// <summary>Extra hype per smoke ring in the hall from a top-quality pack: 5 on top of the normal 5 makes 10 (K6).</summary>
        public float TopQualityRingHype = 5f;

        /// <summary>Chance that a smoke ring from a poor pack (or a bad batch) ends in a cough (a fail) instead of a trick.</summary>
        public float PoorRingCoughChance = 0.5f;

        /// <summary>Cherry (calm): the ladder's sway noise is multiplied by this while the smoker is on it or holds it.</summary>
        public float CherrySwayFactor = 0.7f;
        public float CherryRingHype = 3f;

        /// <summary>Chili (speed): walking, running and climbing are this much faster.</summary>
        public float ChiliMoveFactor = 1.25f;
        public float ChiliCoughIntervalSeconds = 8f;
        public float ChiliRingCoughChance = 0.3f;

        /// <summary>Sway speed (degrees per second) a chili cough gives the ladder when the smoker stands on it or holds it.</summary>
        public float ChiliCoughSwayKick = 14f;

        /// <summary>Wizard dust (high jump): the jump off the ladder is this many times as high, and its points this many times.</summary>
        public float WizardJumpHeightFactor = 3f;
        public float WizardJumpPointsFactor = 2f;
        public float WizardRingHype = 5f;

        /// <summary>Wizard dust rolls one of four effects (Q33, TS-1): weights, durations and the look of each.</summary>
        public WizardDustTuning Wizard = new WizardDustTuning();

        /// <summary>The wizard-dust jump only works from this height (feet above the floor), so it is the jump off the ladder.</summary>
        public float HighJumpFromMeters = 1.5f;

        /// <summary>Bad batch (wrecked, K6): hype lost once, ladder sway factor, seconds between stumbles, view wobble.</summary>
        public float BadBatchHypeLoss = 10f;
        public float BadBatchSwayFactor = 1.5f;
        public float BadBatchStumbleIntervalSeconds = 7f;
        public float BadBatchWobbleDegrees = 6f;

        /// <summary>The ladder's sway noise is never scaled below or above these, however many smokers are on it.</summary>
        public float MinSwayFactor = 0.3f;
        public float MaxSwayFactor = 2.5f;

        /// <summary>Extra hype per smoke ring for a blend, before quality.</summary>
        public float RingHype(Additive additive)
        {
            switch (additive)
            {
                case Additive.Cherry: return CherryRingHype;
                case Additive.WizardDust: return WizardRingHype;
                default: return 0f;
            }
        }
    }
}
