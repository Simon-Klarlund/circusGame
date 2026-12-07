using System;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>Every number of the planned show (SP-1 to SP-6). Guesses until playtests.</summary>
    public static class ShowPlanTuning
    {
        /// <summary>How long the show's timeline is, in whole seconds.</summary>
        public const int ShowSeconds = 30;

        /// <summary>A fully rested freak's energy for one show.</summary>
        public const int MaxEnergy = 100;

        /// <summary>Share of <see cref="MaxEnergy"/> a completely exhausted freak loses (SP-3: the night shift and the show share the crew).</summary>
        public const float FatigueDrain = 0.5f;

        /// <summary>Hype the crowd loses for every second in which nobody on stage does anything.</summary>
        public const float IdleHypePerSecond = 1.5f;

        /// <summary>A move the crowd has already seen in this show is worth this much of its hype per earlier showing.</summary>
        public const float RepeatFactor = 0.7f;

        /// <summary>Bonus on a move while another freak performs at the same time.</summary>
        public const float DuoFactor = 1.15f;

        /// <summary>Hype factors of a smoke card by the pack's quality (SP-5).</summary>
        public const float TopPackFactor = 1.3f;
        public const float PoorPackFactor = 0.8f;
        public const float BadBatchFactor = 0.4f;

        /// <summary>The energy a freak brings to a show, from their tiredness (0 to <see cref="CrewFatigue.Max"/>).</summary>
        public static int EnergyFor(float fatigue)
        {
            var tired = Math.Max(0f, Math.Min(CrewFatigue.Max, fatigue)) / CrewFatigue.Max;
            return (int)Math.Round(MaxEnergy * (1f - FatigueDrain * tired));
        }
    }
}
