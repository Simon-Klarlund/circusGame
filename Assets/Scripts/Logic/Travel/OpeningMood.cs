using System;

namespace CircusGame.Travel
{
    /// <summary>
    /// The mood of the opening (AR-1): the crew arrives in Braila at dusk with a Romanian pop song on the radio, and both
    /// fade out once Stefan has been hired and the phones are handed out. Engine-free, so the rule is easy to test and tune.
    /// </summary>
    public static class OpeningMood
    {
        /// <summary>Seconds for the dusk light and the radio to fade in or out.</summary>
        public const float FadeSeconds = 6f;

        /// <summary>How much of the daylight turns golden at the strongest point (1 = like real dusk).</summary>
        public const float DuskStrength = 1f;

        /// <summary>Radio volume at the strongest point; the show music is 0.28.</summary>
        public const float RadioVolume = 0.16f;

        /// <summary>
        /// Whether the opening mood is on: during the arrival drive and cutscene, and while Stefan's hire scene still
        /// locks the phones. A trip away from town (not an arrival) never has it.
        /// </summary>
        public static bool IsWanted(bool arrivalTripRunning, bool hireActive) => arrivalTripRunning || hireActive;

        /// <summary>Moves <paramref name="level"/> (0 to 1) towards on or off at the fade speed.</summary>
        public static float Step(float level, bool wanted, float deltaSeconds)
        {
            var step = deltaSeconds / FadeSeconds * (wanted ? 1f : -1f);
            return Math.Min(1f, Math.Max(0f, level + step));
        }
    }
}
