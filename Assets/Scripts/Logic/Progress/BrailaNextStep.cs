using System;
using CircusGame.Economy;

namespace CircusGame.Progress
{
    /// <summary>
    /// The one thing the crew should do next to leave Braila (Q36), as an English line for the morning board (MB-3).
    /// Order: leave when everything is met; buy what is already affordable (debt payment first, then the truck); say how
    /// many clean lei are missing and where they come from; and last the crew XP. Engine-free so it can be tested.
    /// </summary>
    public static class BrailaNextStep
    {
        /// <summary>Clean money still needed for what is not bought yet: the first payment and truck level 2.</summary>
        public static long CleanStillNeeded(LeaveTownRequirement requirement, long nextPaymentLei, long truckPriceLei)
        {
            if (requirement == null)
            {
                throw new ArgumentNullException(nameof(requirement));
            }

            return (requirement.PaymentMet ? 0 : nextPaymentLei) + (requirement.TruckMet ? 0 : truckPriceLei);
        }

        /// <summary>The next step as one English line.</summary>
        public static string For(LeaveTownRequirement requirement, long cleanLei, long dirtyLei, long nextPaymentLei, long truckPriceLei, int crewXp)
        {
            if (requirement == null)
            {
                throw new ArgumentNullException(nameof(requirement));
            }

            if (requirement.AllMet)
            {
                return "All set. The host can leave Braila on the phone (Tab, \"Debt and departure\").";
            }

            if (!requirement.PaymentMet && cleanLei >= nextPaymentLei)
            {
                return $"Pay the first instalment to the baron ({Lei(nextPaymentLei)} clean) on the phone under \"Debt and departure\".";
            }

            if (!requirement.TruckMet && cleanLei >= truckPriceLei)
            {
                return $"Buy \"Truck level 2\" ({Lei(truckPriceLei)} clean) in the phone shop.";
            }

            var missing = CleanStillNeeded(requirement, nextPaymentLei, truckPriceLei) - Math.Max(0, cleanLei);
            if (missing > 0)
            {
                return dirtyLei > 0
                    ? $"You're short {Lei(missing)} clean. Play today's show, then launder the dirty money at the day board."
                    : $"You're short {Lei(missing)} clean. Play today's show, and roll and sell cigarettes tonight for dirty money.";
            }

            var xpLeft = Math.Max(0, CrewLevels.XpForLevel(CrewLevels.RequiredToLeaveBraila) - crewXp);
            return $"The crew needs {xpLeft} more experience: a good show gives {CrewLevels.ShowSuccessXp}, a night with sales gives {CrewLevels.NightXp}.";
        }

        /// <summary>Lei with a thousands dot (kept as-is), e.g. "1.200 lei".</summary>
        public static string Lei(long amount) =>
            amount.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.') + " lei";
    }
}
