namespace CircusGame.Economy
{
    /// <summary>The answer to paying an instalment of the tobacco debt.</summary>
    public enum DebtPaymentResult : byte
    {
        Paid,
        /// <summary>The baron only takes clean money, so dirty money doesn't count (ØK-2).</summary>
        NotEnoughCleanMoney,
        /// <summary>Nothing is left to pay, or the demo only takes the first instalment in Braila.</summary>
        NothingToPay,
        /// <summary>No session, or the host isn't ready yet.</summary>
        NotAvailable,
        /// <summary>The finale: the baron takes the last instalment only after a successful finale show (FN-3).</summary>
        ShowFirst,
    }
}
