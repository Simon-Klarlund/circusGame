using System;

namespace CircusGame.Economy
{
    /// <summary>
    /// Money rules for Braila (issue #84) that don't belong to a single system: the first debt payment and the
    /// laundering cap. Shop prices stay in <see cref="ShopCatalog"/>, ticket sales in <c>CouplingTuning</c>/<c>TicketSales</c> and pack prices
    /// with the night's customers; <see cref="EconomyProjection"/> ties them together and its tests check the pacing.
    /// All lei amounts are guesses to tune after playtest (see docs/economy.md and the decision tree, ØK-1 to ØK-6).
    /// </summary>
    public static class BrailaEconomy
    {
        /// <summary>
        /// The first payment to the tobacco baron, needed to leave Braila (Q36). Paid with clean money, so laundering
        /// matters (ØK-2).
        /// </summary>
        public const long FirstDebtPaymentLei = 800;

        /// <summary>
        /// The whole debt to the tobacco baron (K11, BR-3). Paid in instalments of <see cref="FirstDebtPaymentLei"/>
        /// town by town, with the last payment in Aarhus. Only the first instalment is payable in Braila.
        /// </summary>
        public const long TotalDebtLei = 20000;

        /// <summary>After a successful show the crew may launder up to this many times the ticket sales (M4-1).</summary>
        public const int LaunderCapSuccessFactor = 2;

        /// <summary>After a failed show the crew may launder up to this many times the ticket sales (M4-1).</summary>
        public const int LaunderCapFailFactor = 1;

        /// <summary>
        /// The demo is about 4 hours (Q35) and a day plus a night is 40 minutes, so a crew that plays well should be
        /// ready to leave Braila on about this day (ØK-1).
        /// </summary>
        public const int TargetDays = 6;

        /// <summary>The most dirty money that may be laundered after a show with these ticket sales (M4-1).</summary>
        public static long LaunderCap(long ticketSalesLei, bool showSucceeded)
        {
            if (ticketSalesLei < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ticketSalesLei), ticketSalesLei, "Billetsalget kan ikke være negativt.");
            }

            return checked(ticketSalesLei * (showSucceeded ? LaunderCapSuccessFactor : LaunderCapFailFactor));
        }
    }
}
