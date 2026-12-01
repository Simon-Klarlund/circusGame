using CircusGame.Economy;

namespace CircusGame.Police
{
    /// <summary>
    /// Bail (#54, Q39): any free player can pay to release a jailed friend early. The price is paid in dirty money
    /// from the shared wallet (PB-4: bail is cash under the table), and the money is only taken if the release happens.
    /// </summary>
    public static class BailRules
    {
        public static BailResult TryPay(JailRoster roster, SharedWallet wallet, ulong payer, ulong prisoner,
            long price = PoliceTuning.BailPrice)
        {
            if (payer == prisoner)
            {
                return BailResult.CannotBailSelf;
            }

            if (roster.IsJailed(payer))
            {
                return BailResult.PayerIsJailed;
            }

            if (!roster.IsJailed(prisoner))
            {
                return BailResult.NotJailed;
            }

            if (wallet == null)
            {
                return BailResult.NoWallet;
            }

            if (!wallet.TrySpendDirty(price))
            {
                return BailResult.NotEnoughMoney;
            }

            roster.Release(prisoner);
            return BailResult.Released;
        }
    }
}
