using System;

namespace CircusGame.Economy
{
    /// <summary>
    /// The crew's debt to the tobacco baron (K11, issue #5): the frame of the whole game, also solo. The crew pays it
    /// off in instalments with clean money (ØK-2), one town at a time, and the last payment is in Aarhus. The first
    /// instalment is needed to leave Braila (Q36). Plain C#; the server owns the real one (see
    /// <c>BrailaProgressNetwork</c>) and clients keep a copy of <see cref="PaidLei"/>.
    /// </summary>
    public sealed class TobaccoDebt
    {
        long m_Paid;

        public TobaccoDebt()
            : this(BrailaEconomy.TotalDebtLei, BrailaEconomy.FirstDebtPaymentLei)
        {
        }

        public TobaccoDebt(long totalLei, long installmentLei)
        {
            if (totalLei < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(totalLei), totalLei, "Gælden skal være mindst 1 lei.");
            }

            if (installmentLei < 1 || installmentLei > totalLei)
            {
                throw new ArgumentOutOfRangeException(nameof(installmentLei), installmentLei, "Afdraget skal være mellem 1 lei og hele gælden.");
            }

            TotalLei = totalLei;
            InstallmentLei = installmentLei;
        }

        /// <summary>Raised after the paid amount changed.</summary>
        public event Action Changed;

        public long TotalLei { get; }

        /// <summary>The size of one instalment. The first one is <see cref="BrailaEconomy.FirstDebtPaymentLei"/>.</summary>
        public long InstallmentLei { get; }

        public long PaidLei => m_Paid;

        public long RemainingLei => TotalLei - m_Paid;

        public bool IsPaidOff => m_Paid >= TotalLei;

        /// <summary>True once at least the first instalment is paid, which Q36 asks for before leaving Braila.</summary>
        public bool FirstPaymentMade => m_Paid >= InstallmentLei;

        /// <summary>What the next payment costs: one instalment, or what is left if that is less.</summary>
        public long NextPaymentLei => Math.Min(InstallmentLei, RemainingLei);

        /// <summary>How much of the debt is paid, 0 to 1.</summary>
        public float PaidFraction => (float)((double)m_Paid / TotalLei);

        /// <summary>Pays the next instalment with clean money from the wallet. Changes nothing unless it returns <see cref="DebtPaymentResult.Paid"/>.</summary>
        public DebtPaymentResult TryPayInstallment(SharedWallet wallet)
        {
            if (wallet == null)
            {
                return DebtPaymentResult.NotAvailable;
            }

            if (IsPaidOff)
            {
                return DebtPaymentResult.NothingToPay;
            }

            var amount = NextPaymentLei;
            if (!wallet.TrySpendClean(amount))
            {
                return DebtPaymentResult.NotEnoughCleanMoney;
            }

            m_Paid += amount;
            Changed?.Invoke();
            return DebtPaymentResult.Paid;
        }

        /// <summary>Clients: takes over the paid amount the host sent, clamped to the debt.</summary>
        public void SetPaid(long paidLei)
        {
            var value = Math.Max(0, Math.Min(TotalLei, paidLei));
            if (value == m_Paid)
            {
                return;
            }

            m_Paid = value;
            Changed?.Invoke();
        }

        /// <summary>A short Danish line for the answer to a payment.</summary>
        public static string Describe(DebtPaymentResult result, long amountLei)
        {
            switch (result)
            {
                case DebtPaymentResult.Paid:
                    return $"Afdrag på {amountLei} lei betalt til baronen.";
                case DebtPaymentResult.NotEnoughCleanMoney:
                    return $"Baronen vil have {amountLei} lei i rene penge. Vask flere sorte penge først.";
                case DebtPaymentResult.NothingToPay:
                    return "Der er ikke mere at betale i Braila.";
                case DebtPaymentResult.ShowFirst:
                    return "Baronen vil se et vellykket finaleshow, før han tager imod pengene.";
                default:
                    return "Du kan ikke betale lige nu.";
            }
        }
    }
}
