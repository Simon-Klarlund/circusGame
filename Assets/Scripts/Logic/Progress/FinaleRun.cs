using System;
using CircusGame.Economy;

namespace CircusGame.Progress
{
    /// <summary>
    /// The finale (issue #9, FN-1 to FN-6): the last stop of the tour, where the tobacco baron comes to the show himself.
    /// Only the last instalment of the debt is left. The baron takes it only after a successful finale show; a failed
    /// show costs nothing but a day ("Sjovt at fejle"), and the crew can try again the next day. When the last
    /// instalment is paid the debt is gone and the game ends. Plain C#; the server owns the real one (see
    /// <c>BrailaProgressNetwork</c>) and clients keep a copy through <see cref="SetState"/>.
    /// </summary>
    public sealed class FinaleRun
    {
        /// <summary>Raised after the phase or the number of finale shows changed.</summary>
        public event Action Changed;

        public FinalePhase Phase { get; private set; }

        /// <summary>Finale shows played so far, won or lost.</summary>
        public int ShowsPlayed { get; private set; }

        /// <summary>Finale shows that failed before the one that won.</summary>
        public int ShowsFailed { get; private set; }

        public bool ShowWon => Phase != FinalePhase.WaitingForShow;

        public bool IsOver => Phase == FinalePhase.PaidOff;

        /// <summary>Sets the debt up for the finale: everything is paid except the last instalment (FN-2).</summary>
        public static void PrepareDebt(TobaccoDebt debt)
        {
            if (debt == null)
            {
                throw new ArgumentNullException(nameof(debt));
            }

            debt.SetPaid(debt.TotalLei - debt.InstallmentLei);
        }

        /// <summary>Starts the finale over, as a new session does.</summary>
        public void Reset()
        {
            SetState(FinalePhase.WaitingForShow, 0, 0);
        }

        /// <summary>Server: counts a finished show. The first successful one lets the crew pay the baron.</summary>
        public void RecordShow(bool success)
        {
            if (IsOver)
            {
                return;
            }

            ShowsPlayed++;
            if (Phase == FinalePhase.WaitingForShow)
            {
                if (success)
                {
                    Phase = FinalePhase.ShowWon;
                }
                else
                {
                    ShowsFailed++;
                }
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// Server: pays the last instalment with clean money once the finale show is won (FN-3). Changes nothing
        /// unless it returns <see cref="DebtPaymentResult.Paid"/>.
        /// </summary>
        public DebtPaymentResult TryPayFinal(TobaccoDebt debt, SharedWallet wallet)
        {
            if (debt == null || wallet == null)
            {
                return DebtPaymentResult.NotAvailable;
            }

            if (IsOver || debt.IsPaidOff)
            {
                return DebtPaymentResult.NothingToPay;
            }

            if (Phase == FinalePhase.WaitingForShow)
            {
                return DebtPaymentResult.ShowFirst;
            }

            // The baron wants all that is left in one go, so nothing is taken unless the crew can pay all of it.
            if (!wallet.CanSpendClean(debt.RemainingLei))
            {
                return DebtPaymentResult.NotEnoughCleanMoney;
            }

            while (!debt.IsPaidOff)
            {
                if (debt.TryPayInstallment(wallet) != DebtPaymentResult.Paid)
                {
                    return DebtPaymentResult.NotAvailable;
                }
            }

            Phase = FinalePhase.PaidOff;
            Changed?.Invoke();
            return DebtPaymentResult.Paid;
        }

        /// <summary>Clients: takes over the state the host sent.</summary>
        public void SetState(FinalePhase phase, int showsPlayed, int showsFailed)
        {
            var played = Math.Max(0, showsPlayed);
            var failed = Math.Max(0, Math.Min(played, showsFailed));
            if (phase == Phase && played == ShowsPlayed && failed == ShowsFailed)
            {
                return;
            }

            Phase = phase;
            ShowsPlayed = played;
            ShowsFailed = failed;
            Changed?.Invoke();
        }
    }
}
