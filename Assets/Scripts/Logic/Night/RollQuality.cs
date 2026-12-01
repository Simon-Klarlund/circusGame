using System;

namespace CircusGame.Night
{
    /// <summary>
    /// The quality of a hand-rolled cigarette (#30, milestone 3 spec section 4.4): how much blend was sprinkled on,
    /// how calm the rolling was and how good the blend is. Under <see cref="FallsApartBelow"/> the cigarette falls
    /// apart in your hand; from <see cref="TopQualityFrom"/> it is top quality. Numbers are guesses to tune.
    /// </summary>
    public static class RollQuality
    {
        public const int FallsApartBelow = 30;
        public const int TopQualityFrom = 70;

        /// <summary>Sprinkled amount (0 to 1) that counts as just right.</summary>
        public const float IdealAmountMin = 0.45f;
        public const float IdealAmountMax = 0.7f;

        /// <summary>Above this the paper can't be closed and the cigarette is lost.</summary>
        public const float OverfilledFrom = 0.85f;

        /// <summary>Below this there is too little to hold together at all.</summary>
        public const float TooThinBelow = 0.15f;

        const float k_BlendWeight = 0.25f;
        const float k_AmountWeight = 35f;
        const float k_TempoWeight = 40f;

        /// <summary>0 to 1: how good the sprinkled amount is.</summary>
        public static float AmountScore(float amount)
        {
            if (amount < TooThinBelow || amount >= OverfilledFrom)
            {
                return 0f;
            }

            if (amount < IdealAmountMin)
            {
                return (amount - TooThinBelow) / (IdealAmountMin - TooThinBelow);
            }

            if (amount <= IdealAmountMax)
            {
                return 1f;
            }

            return 1f - (amount - IdealAmountMax) / (OverfilledFrom - IdealAmountMax);
        }

        /// <summary>
        /// Quality 0 to 100 from the blend's quality, the sprinkled amount (0 to 1) and the share of the rolling that
        /// was at a calm tempo (0 to 1).
        /// </summary>
        public static int Compute(int blendQuality, float amount, float tempo)
        {
            blendQuality = Math.Max(0, Math.Min(NightItem.MaxQuality, blendQuality));
            tempo = Math.Max(0f, Math.Min(1f, tempo));
            var quality = blendQuality * k_BlendWeight + AmountScore(amount) * k_AmountWeight + tempo * k_TempoWeight;
            return Math.Max(0, Math.Min(NightItem.MaxQuality, (int)Math.Round(quality)));
        }

        /// <summary>
        /// The quality of a cigarette from the rolling machine (#38, UD-2): steady, so it ignores hands and only the blend
        /// counts, and kept between <see cref="ExpansionTuning.MachineMinQuality"/> and
        /// <see cref="ExpansionTuning.MachineMaxQuality"/>.
        /// </summary>
        public static int MachineQuality(int blendQuality) =>
            Math.Max(ExpansionTuning.MachineMinQuality,
                Math.Min(ExpansionTuning.MachineMaxQuality,
                    Compute(blendQuality, ExpansionTuning.MachineAmount, ExpansionTuning.MachineTempo)));

        public static bool FallsApart(int quality) => quality < FallsApartBelow;

        public static bool IsTopQuality(int quality) => quality >= TopQualityFrom;
    }
}
