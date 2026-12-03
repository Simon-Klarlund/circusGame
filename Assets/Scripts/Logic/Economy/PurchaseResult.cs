namespace CircusGame.Economy
{
    /// <summary>The server's answer to a purchase in the phone shop.</summary>
    public enum PurchaseResult : byte
    {
        Bought,
        UnknownItem,
        /// <summary>The shop only takes clean money, so dirty money doesn't count here.</summary>
        NotEnoughCleanMoney,
        /// <summary>The crew already owns as many as the item allows.</summary>
        LimitReached,
        /// <summary>No session, or the host isn't ready yet.</summary>
        NotAvailable,
        /// <summary>The purchase would eat into the landlord's rent, which is paid first (#490).</summary>
        RentReserved,
    }
}
