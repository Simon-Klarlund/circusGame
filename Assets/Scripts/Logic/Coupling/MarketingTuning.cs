namespace CircusGame.Coupling
{
    /// <summary>
    /// Every number of the phone's marketing page (#85, TM-4 to TM-6): what a one-day promotion costs and how much it
    /// raises the share of seats that fill at the next show. All values are guesses to tune after playtests. The
    /// posters in the shop are not here; they work on reputation, not on the fill (<c>CouplingTuning.PosterReputationBonus</c>).
    /// </summary>
    public static class MarketingTuning
    {
        /// <summary>Price of the street crier in lei, paid with clean money.</summary>
        public const int StreetCrierPriceLei = 30;

        /// <summary>Share of the seats the street crier fills on top of what the reputation fills (0.15 = 15 percentage points).</summary>
        public const double StreetCrierFillBonus = 0.15;

        /// <summary>Price of the radio spot in lei, paid with clean money.</summary>
        public const int RadioSpotPriceLei = 80;

        /// <summary>Share of the seats the radio spot fills on top of what the reputation fills.</summary>
        public const double RadioSpotFillBonus = 0.35;
    }
}
