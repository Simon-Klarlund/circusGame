namespace CircusGame.Economy
{
    /// <summary>
    /// How one in-game day goes, as input for <see cref="EconomyProjection"/>: the show's final score, and the packs
    /// sold that night.
    /// </summary>
    public readonly struct EconomyDay
    {
        public EconomyDay(int showScore, int packsSold, int packQuality, bool rightBlends)
        {
            ShowScore = showScore;
            PacksSold = packsSold;
            PackQuality = packQuality;
            RightBlends = rightBlends;
        }

        /// <summary>Final show score, 0 to 100. A negative score means no show that day.</summary>
        public int ShowScore { get; }

        /// <summary>Packs sold that night, spread over the customers in their usual order.</summary>
        public int PacksSold { get; }

        /// <summary>Quality of every pack sold, 0 to 100.</summary>
        public int PackQuality { get; }

        /// <summary>True if each customer gets the blend they want.</summary>
        public bool RightBlends { get; }

        public bool HasShow => ShowScore >= 0;
    }
}
