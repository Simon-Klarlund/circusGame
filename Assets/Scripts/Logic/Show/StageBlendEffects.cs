using System;
using System.Collections.Generic;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// Blend and quality of a cigarette pack → what it does on stage (#40, #42, docs/milestone-4.md section 7, M4-5,
    /// SC-1 to SC-5): cherry calms the ladder, chili gives speed but coughs, wizard dust gives the high jump, top quality
    /// pleases the audience and a bad batch wrecks you. Engine-free so the rules are unit tested; the show applies it.
    /// </summary>
    public sealed class StageBlendEffects
    {
        /// <summary>Quality of Stefan's standard pack (plain tobacco), as in milestone 2.</summary>
        public const int DefaultPackQuality = 50;

        public StageBlendEffects(StageBlendTuning tuning = null)
        {
            Tuning = tuning ?? new StageBlendTuning();
        }

        public StageBlendTuning Tuning { get; }

        public bool IsBadBatch(int quality) => quality <= Tuning.BadBatchQualityAtMost;

        public bool IsTopQuality(int quality) => quality >= Tuning.TopQualityFrom;

        /// <summary>Poor but not a bad batch (that has its own, worse rule).</summary>
        public bool IsPoorQuality(int quality) => quality < Tuning.PoorQualityBelow && !IsBadBatch(quality);

        /// <summary>
        /// What a pack of this blend and quality does to its smoker on stage. For wizard dust, <paramref name="wizard"/> is the
        /// effect the host rolled (TS-1): only mega jump gives the jump, the bear slows you down, the rest change only how it looks.
        /// </summary>
        public StageBlendModifiers For(Additive additive, int quality, WizardEffect wizard = WizardEffect.MegaJump)
        {
            quality = Math.Max(0, Math.Min(NightItem.MaxQuality, quality));
            var t = Tuning;

            if (IsBadBatch(quality))
            {
                // A bad batch wrecks you whatever was in it: the blend's good side is gone (SC-4).
                return new StageBlendModifiers(additive, quality, false, false, true,
                    t.BadBatchSwayFactor, 1f, 1f, 1f, 0f, t.PoorRingCoughChance, 0f, t.BadBatchHypeLoss,
                    t.BadBatchStumbleIntervalSeconds, t.BadBatchWobbleDegrees);
            }

            var top = IsTopQuality(quality);
            var poor = IsPoorQuality(quality);
            var sway = 1f;
            var move = 1f;
            var jumpHeight = 1f;
            var jumpPoints = 1f;
            var coughInterval = 0f;
            var ringCough = poor ? t.PoorRingCoughChance : 0f;
            var ringHype = t.RingHype(additive) + (top ? t.TopQualityRingHype : 0f);

            switch (additive)
            {
                case Additive.Cherry:
                    sway = t.CherrySwayFactor;
                    break;
                case Additive.Chili:
                    move = t.ChiliMoveFactor;
                    coughInterval = t.ChiliCoughIntervalSeconds;
                    ringCough = Math.Max(ringCough, t.ChiliRingCoughChance);
                    break;
                case Additive.WizardDust:
                    if (wizard == WizardEffect.MegaJump)
                    {
                        jumpHeight = t.WizardJumpHeightFactor;
                        jumpPoints = t.WizardJumpPointsFactor;
                    }
                    else if (wizard == WizardEffect.Bear)
                    {
                        move = t.Wizard.BearMoveFactor;
                    }

                    break;
            }

            return new StageBlendModifiers(additive, quality, top, poor, false, sway, move, jumpHeight, jumpPoints,
                coughInterval, ringCough, ringHype, 0f, 0f, 0f);
        }

        /// <summary>
        /// The ladder's sway factor when several smokers stand on it or hold it: their factors multiplied, kept
        /// within the tuning's bounds. No smokers gives 1.
        /// </summary>
        public float CombinedSwayFactor(IEnumerable<StageBlendModifiers> onLadder)
        {
            var factor = 1f;
            if (onLadder != null)
            {
                foreach (var modifiers in onLadder)
                {
                    factor *= modifiers.SwayFactor;
                }
            }

            return Math.Max(Tuning.MinSwayFactor, Math.Min(Tuning.MaxSwayFactor, factor));
        }

        /// <summary>The jump-height factor for a jump that starts with the feet this high above the floor.</summary>
        public float JumpHeightFactorAt(StageBlendModifiers modifiers, float feetHeightMeters) =>
            feetHeightMeters >= Tuning.HighJumpFromMeters ? modifiers.JumpHeightFactor : 1f;
    }
}
