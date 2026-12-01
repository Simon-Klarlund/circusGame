namespace CircusGame.Coupling
{
    /// <summary>The answer to a try at booking a promotion on the phone.</summary>
    public enum MarketingResult
    {
        Booked,
        UnknownPromotion,
        NotEnoughCleanMoney,

        /// <summary>One promotion at a time: the next show already has one.</summary>
        AlreadyBooked,

        /// <summary>No run yet, or the host doesn't answer.</summary>
        NotAvailable,
    }
}
