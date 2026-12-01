using System;
using CircusGame.Economy;

namespace CircusGame.Progress
{
    /// <summary>
    /// The one thing the crew should do next to leave Braila (Q36), as a Danish line for the morning board (MB-3).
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

        /// <summary>The next step as one Danish line.</summary>
        public static string For(LeaveTownRequirement requirement, long cleanLei, long dirtyLei, long nextPaymentLei, long truckPriceLei, int crewXp)
        {
            if (requirement == null)
            {
                throw new ArgumentNullException(nameof(requirement));
            }

            if (requirement.AllMet)
            {
                return "Alt er klart. Værten kan forlade Braila på telefonen (Tab, \"Gæld og afrejse\").";
            }

            if (!requirement.PaymentMet && cleanLei >= nextPaymentLei)
            {
                return $"Betal første afdrag til baronen ({Lei(nextPaymentLei)} rene) på telefonen under \"Gæld og afrejse\".";
            }

            if (!requirement.TruckMet && cleanLei >= truckPriceLei)
            {
                return $"Køb \"Lastbil niveau 2\" ({Lei(truckPriceLei)} rene) i telefonshoppen.";
            }

            var missing = CleanStillNeeded(requirement, nextPaymentLei, truckPriceLei) - Math.Max(0, cleanLei);
            if (missing > 0)
            {
                return dirtyLei > 0
                    ? $"I mangler {Lei(missing)} rene. Spil dagens show, og vask de sorte penge på dagtavlen bagefter."
                    : $"I mangler {Lei(missing)} rene. Spil dagens show, og rul og sælg cigaretter i nat for sorte penge.";
            }

            var xpLeft = Math.Max(0, CrewLevels.XpForLevel(CrewLevels.RequiredToLeaveBraila) - crewXp);
            return $"Crewet mangler {xpLeft} erfaring: et godt show giver {CrewLevels.ShowSuccessXp}, en nat med salg {CrewLevels.NightXp}.";
        }

        /// <summary>Lei with a Danish thousands dot, e.g. "1.200 lei".</summary>
        public static string Lei(long amount) =>
            amount.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.') + " lei";
    }
}
