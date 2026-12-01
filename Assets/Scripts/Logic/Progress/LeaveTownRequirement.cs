using CircusGame.Vehicles;

namespace CircusGame.Progress
{
    /// <summary>
    /// What it takes to leave a town (Q35: by meeting a requirement, not after a number of days). In Braila (Q36) that
    /// is a truck of level 2, crew level 3 and the first debt payment. The three are checked separately (LB-3), each
    /// with an English status line for the phone. Immutable; build one with <see cref="ForBraila"/>.
    /// </summary>
    public sealed class LeaveTownRequirement
    {
        LeaveTownRequirement(int truckLevel, int crewLevel, bool firstPaymentMade)
        {
            TruckLevel = truckLevel;
            CrewLevel = crewLevel;
            FirstPaymentMade = firstPaymentMade;
        }

        public int TruckLevel { get; }

        public int CrewLevel { get; }

        public bool FirstPaymentMade { get; }

        public bool TruckMet => TruckLevel >= TruckLevels.RequiredToLeaveBraila;

        public bool CrewMet => CrewLevel >= CrewLevels.RequiredToLeaveBraila;

        public bool PaymentMet => FirstPaymentMade;

        /// <summary>True when all three are met and the host may leave.</summary>
        public bool AllMet => TruckMet && CrewMet && PaymentMet;

        public string TruckLine => TruckMet
            ? $"Truck: level {TruckLevel} (ready)"
            : $"Truck: level {TruckLevel} of {TruckLevels.RequiredToLeaveBraila}. Buy \"Truck level 2\" in the shop.";

        public string CrewLine => CrewMet
            ? $"Crew: level {CrewLevel} (ready)"
            : $"Crew: level {CrewLevel} of {CrewLevels.RequiredToLeaveBraila}. Play shows and night shifts to earn experience.";

        public string PaymentLine => PaymentMet
            ? "Debt: first instalment paid (ready)"
            : "Debt: the first instalment to the baron hasn't been paid yet.";

        /// <summary>One line for the whole thing, for the leave button.</summary>
        public string SummaryLine => AllMet
            ? "All set. The host can leave Braila."
            : "The crew can't leave Braila yet.";

        /// <summary>The check for Braila (Q36).</summary>
        public static LeaveTownRequirement ForBraila(int truckLevel, int crewLevel, bool firstPaymentMade)
            => new LeaveTownRequirement(truckLevel, crewLevel, firstPaymentMade);
    }
}
