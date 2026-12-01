using CircusGame.Economy;

namespace CircusGame.Hire
{
    /// <summary>
    /// The lot's first mission (LOT-4): once Stefan is hired, the landlord in the tall top hat wants his rent before the
    /// crew may unpack. The crew arrives broke, so Viorel's envelope (<see cref="HireTuning.RentLei"/> clean lei) goes into
    /// the wallet when the scene starts and the rent takes exactly that, leaving Braila's money balance as it was (LOT-4b).
    /// Engine-free; the host owns it inside <c>HireNetwork</c>.
    /// </summary>
    public sealed class LandlordRent
    {
        /// <summary>True while the rent is due. False when there is no hire scene or the rent is paid.</summary>
        public bool IsOwed { get; private set; }

        /// <summary>The rent is due (the hire scene has started).</summary>
        public void Start() => IsOwed = true;

        /// <summary>No rent: skipped intros and session changes.</summary>
        public void Reset() => IsOwed = false;

        /// <summary>True when a player may pay now: the rent is due and Stefan has been hired.</summary>
        public bool CanPay(StefanHire hire) => IsOwed && hire != null && hire.IsHired;

        /// <summary>Pays the rent with clean money. False (and nothing spent) if it can't be paid now.</summary>
        public bool TryPay(StefanHire hire, SharedWallet wallet)
        {
            if (!CanPay(hire) || wallet == null || !wallet.TrySpendClean(HireTuning.RentLei))
            {
                return false;
            }

            IsOwed = false;
            return true;
        }

        /// <summary>Copies the host's state on a client.</summary>
        public void SetState(bool owed) => IsOwed = owed;
    }
}
