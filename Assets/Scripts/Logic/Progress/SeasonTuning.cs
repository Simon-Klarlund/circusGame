using System;

namespace CircusGame.Progress
{
    /// <summary>
    /// Every number for new seasons after the finale (issue #10, NS-1 to NS-7). All values are guesses meant to be
    /// tuned after playtests.
    /// </summary>
    [Serializable]
    public sealed class SeasonTuning
    {
        // ---------------------------------------------------------------- Harder audiences (NS-3)

        /// <summary>Share of the fill that stays home for each season after the first.</summary>
        public double FillDropPerSeason = 0.08;

        /// <summary>The fill never drops by more than this share, however many seasons.</summary>
        public double MaxFillDrop = 0.3;

        /// <summary>Start hype points the audience loses for each season after the first.</summary>
        public float StartHypeDropPerSeason = 4f;

        public float MaxStartHypeDrop = 16f;

        /// <summary>How much faster an idle act bores the audience, for each season after the first.</summary>
        public float ExtraIdlePerSeason = 0.25f;

        public float MaxExtraIdle = 1.5f;

        // ---------------------------------------------------------------- Trophies (NS-5)

        /// <summary>Finished seasons for <see cref="Trophy.HatTrick"/>.</summary>
        public int HatTrickSeasons = 3;

        /// <summary>Finished seasons for <see cref="Trophy.Veteran"/>.</summary>
        public int VeteranSeasons = 5;

        /// <summary>Successful shows over all finished seasons for <see cref="Trophy.Headliner"/>.</summary>
        public int HeadlinerShows = 25;
    }
}
