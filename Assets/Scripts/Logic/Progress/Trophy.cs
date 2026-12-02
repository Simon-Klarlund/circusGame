namespace CircusGame.Progress
{
    /// <summary>
    /// The milestone trophies (issue #10, NS-5). Each is a bit in <see cref="TrophyCase.Mask"/>, so new trophies only
    /// go at the end. The one-per-season cups are counted in <see cref="Season.FinishedSeasons"/> instead.
    /// </summary>
    public enum Trophy : byte
    {
        /// <summary>Paid the baron off for the first time.</summary>
        DebtFree,
        /// <summary>Won the finale with the first finale show.</summary>
        FirstTry,
        /// <summary>Finished <see cref="SeasonTuning.HatTrickSeasons"/> seasons.</summary>
        HatTrick,
        /// <summary>Finished <see cref="SeasonTuning.VeteranSeasons"/> seasons.</summary>
        Veteran,
        /// <summary>Played <see cref="SeasonTuning.HeadlinerShows"/> successful shows over all finished seasons.</summary>
        Headliner,
    }
}
