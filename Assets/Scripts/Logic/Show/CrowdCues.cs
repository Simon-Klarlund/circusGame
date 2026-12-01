namespace CircusGame.Show
{
    /// <summary>
    /// When the audience does its bigger reactions (SB-14): counting bounces, whistling at combos, the wave, fainting
    /// and calling for an encore. The server asks these and sends the reactions to everyone.
    /// </summary>
    public static class CrowdCues
    {
        /// <summary>The wave starts the first time in a show the hype reaches this (the ovation band).</summary>
        public const float WaveHype = 85f;

        /// <summary>A successful show with at least this many stars ends with a call for an encore.</summary>
        public const int EncoreMinStars = 4;

        static readonly string[] k_Numbers = { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten" };

        /// <summary>True once per show, when the hype goes from below <see cref="WaveHype"/> to at least it.</summary>
        public static bool ShouldWave(float hypeBefore, float hypeAfter, bool waveDone) =>
            !waveDone && hypeBefore < WaveHype && hypeAfter >= WaveHype;

        /// <summary>Nasty falls make someone in the audience faint.</summary>
        public static bool Faints(FailType fail) =>
            fail == FailType.StageCollapsed || fail == FailType.LandedBadly || fail == FailType.LadderFell;

        /// <summary>The audience counts out loud from <see cref="StageComboTuning.ChantFromBounce"/> bounces.</summary>
        public static bool Chants(int bounceStreak) => bounceStreak >= StageComboTuning.ChantFromBounce;

        /// <summary>Combos get wolf whistles.</summary>
        public static bool Whistles(TrickType trick) => StageComboTuning.IsCombo(trick);

        public static bool ShouldEncore(bool success, int stars) => success && stars >= EncoreMinStars;

        /// <summary>What the crowd shouts at bounce <paramref name="count"/>: "One! Two! Three!" and so on.</summary>
        public static string ChantLine(int count)
        {
            if (count <= 0)
            {
                return string.Empty;
            }

            if (count > k_Numbers.Length)
            {
                return $"{count}!";
            }

            var line = new System.Text.StringBuilder();
            for (var i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    line.Append(' ');
                }

                line.Append(k_Numbers[i]).Append('!');
            }

            return line.ToString();
        }
    }
}
