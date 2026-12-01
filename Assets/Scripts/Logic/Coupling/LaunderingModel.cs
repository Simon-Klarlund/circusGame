using System;
using CircusGame.Economy;

namespace CircusGame.Coupling
{
    /// <summary>
    /// How much dirty money one show can launder through its ticket sales (docs/milestone-4.md, section 4, M4-1):
    /// fake tickets are booked as real ones, so a full tent hides more than an empty one. The cap is ticket sales × 2
    /// after a successful show and × 1 after a failed one, it never launders more dirty money than the crew has, and
    /// whatever isn't used that day is lost (see <see cref="RunState"/>). No fee yet (M4-10). Moving the money is
    /// <c>SharedWallet.TryLaunder</c>.
    /// </summary>
    public static class LaunderingModel
    {
        /// <summary>The day's cap in lei. The factors live in <see cref="BrailaEconomy"/> (#84), so there is one copy.</summary>
        public static long Cap(long ticketSalesLei, bool success) => BrailaEconomy.LaunderCap(Math.Max(0, ticketSalesLei), success);

        /// <summary>The factor the cap multiplies the ticket sales by, for the day board.</summary>
        public static int CapFactor(bool success) =>
            success ? BrailaEconomy.LaunderCapSuccessFactor : BrailaEconomy.LaunderCapFailFactor;

        /// <summary>The most that can be laundered right now: the cap or all the dirty money, whichever is smaller.</summary>
        public static long MaxLaunder(long cap, long dirty) => Math.Max(0, Math.Min(cap, dirty));

        /// <summary>
        /// Snaps a slider value to steps of <see cref="CouplingTuning.LaunderStepLei"/>, between 0 and
        /// <paramref name="max"/>. The top of the slider is the exact max, so the last few lei that don't fill a
        /// whole step can still be laundered.
        /// </summary>
        public static long Snap(long amount, long max, CouplingTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            max = Math.Max(0, max);
            if (amount >= max)
            {
                return max;
            }

            if (amount <= 0)
            {
                return 0;
            }

            var step = Math.Max(1, tuning.LaunderStepLei);
            var snapped = (long)Math.Round(amount / (double)step, MidpointRounding.AwayFromZero) * step;
            return Math.Min(max, snapped);
        }

        /// <summary>What the server actually launders when the host asks for <paramref name="requested"/> lei.</summary>
        public static long Clamp(long requested, long cap, long dirty, CouplingTuning tuning) =>
            Snap(requested, MaxLaunder(cap, dirty), tuning);
    }
}
