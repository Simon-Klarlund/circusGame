using System;
using CircusGame.Show;

namespace CircusGame.Character
{
    /// <summary>
    /// Picks which <see cref="FaceExpression"/> a character wears from state that is already synced (sickness, inhaling,
    /// the crowd's reactions), so no new network message is needed. Order: cough, smoking, a timed reaction, sickness, idle.
    /// </summary>
    public static class ExpressionRules
    {
        /// <summary>The worst sickness effect (0..1) above which a character looks ill.</summary>
        public const float SickThreshold = 0.25f;

        /// <summary>How long a face holds a crowd reaction, in seconds.</summary>
        public const float ReactionSeconds = 2.2f;

        static readonly SicknessEffect[] k_Visible =
        {
            SicknessEffect.CrookedFace, SicknessEffect.GreenFace, SicknessEffect.CoughCloud, SicknessEffect.ShakyHands,
            SicknessEffect.Sweat, SicknessEffect.BleedingEyes, SicknessEffect.Diarrhea,
        };

        /// <summary>The strongest of the effects that make a face look unwell, 0..1 (weight and a red nose do not).</summary>
        public static float SickSeverity(SicknessState sickness)
        {
            var worst = 0f;
            foreach (var effect in k_Visible)
            {
                worst = Math.Max(worst, sickness.Get(effect));
            }

            return worst;
        }

        public static FaceExpression Pick(bool coughing, bool inhaling, FaceExpression? timed, float sickSeverity, FaceExpression idle)
        {
            if (coughing)
            {
                return FaceExpression.Cough;
            }

            if (inhaling)
            {
                return FaceExpression.Smoking;
            }

            if (timed.HasValue)
            {
                return timed.Value;
            }

            return sickSeverity >= SickThreshold ? FaceExpression.Sick : idle;
        }

        /// <summary>The face a crowd reaction brings out, or false when it should not change faces (drum rolls, cymbals).</summary>
        public static bool TryFromReaction(CrowdReaction reaction, out FaceExpression expression)
        {
            switch (reaction)
            {
                case CrowdReaction.Cheer:
                case CrowdReaction.Applause:
                case CrowdReaction.Encore:
                case CrowdReaction.Whistle:
                    expression = FaceExpression.Smile;
                    return true;
                case CrowdReaction.Laugh:
                    expression = FaceExpression.Laugh;
                    return true;
                case CrowdReaction.Boo:
                    expression = FaceExpression.Frown;
                    return true;
                case CrowdReaction.Gasp:
                case CrowdReaction.Ooh:
                case CrowdReaction.Splat:
                case CrowdReaction.Clonk:
                case CrowdReaction.Gulp:
                case CrowdReaction.Faint:
                    expression = FaceExpression.Shock;
                    return true;
                case CrowdReaction.Cough:
                    expression = FaceExpression.Cough;
                    return true;
                default:
                    expression = FaceExpression.Neutral;
                    return false;
            }
        }

        /// <summary>
        /// A quiet resting face: neutral, with a short smile for about a tenth of every 23 seconds, at a different moment for each
        /// <paramref name="seed"/> so a crowd does not smile in step.
        /// </summary>
        public static FaceExpression Idle(float time, int seed)
        {
            var phase = time / 23.0 + seed * 0.6180339887;
            phase -= Math.Floor(phase);
            return phase < 0.1 ? FaceExpression.Smile : FaceExpression.Neutral;
        }
    }
}
