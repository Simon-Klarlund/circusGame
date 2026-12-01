namespace CircusGame.Night
{
    /// <summary>
    /// Every number of cigars (#46, CG-1 to CG-7): the cigar bench from the phone shop, how long a cigar takes, its
    /// quality and what drop-off customers pay for one. All [guess, tune after playtest].
    /// </summary>
    public static class CigarTuning
    {
        /// <summary>Presses of the interact key it takes to wrap one leaf into a cigar.</summary>
        public const int WrapTurns = 6;

        /// <summary>Seconds between two wrap turns, so wrapping takes at least about 10 s of a player's time.</summary>
        public const float WrapCooldownSeconds = 2f;

        /// <summary>Seconds the wrapped cigar sits in the press before it can be taken (only while the factory is open).</summary>
        public const float PressSeconds = 90f;

        /// <summary>A cigar is this much better than the leaf it was wrapped from (whole leaf, no blend to spoil it).</summary>
        public const int QualityBonus = 10;

        /// <summary>
        /// A cigar of quality 50 sells for this share of the customer's pack base price, so one cigar is worth about a
        /// whole pack of ten cigarettes. Cigars have no blend, so the customer's wish never changes the price.
        /// </summary>
        public const float PriceFactor = 1.5f;

        /// <summary>Price of the cigar bench in clean lei (the phone shop only takes clean money, M4-2).</summary>
        public const long BenchPrice = 400;
    }
}
