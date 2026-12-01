namespace CircusGame.Police
{
    /// <summary>The outcome of a friend trying to pay bail (Q39). Sent as a byte on the network.</summary>
    public enum BailResult : byte
    {
        Released = 0,
        NotJailed = 1,
        PayerIsJailed = 2,
        CannotBailSelf = 3,
        NotEnoughMoney = 4,
        NoWallet = 5,
    }
}
