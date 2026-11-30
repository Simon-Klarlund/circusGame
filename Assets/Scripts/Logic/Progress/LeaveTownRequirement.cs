using CircusGame.Vehicles;

namespace CircusGame.Progress
{
    /// <summary>
    /// What it takes to leave a town (Q35: by meeting a requirement, not after a number of days). In Braila (Q36) that
    /// is a truck of level 2, crew level 3 and the first debt payment. The three are checked separately (LB-3), each
    /// with a Danish status line for the phone. Immutable; build one with <see cref="ForBraila"/>.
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
            ? $"Lastbil: niveau {TruckLevel} (klar)"
            : $"Lastbil: niveau {TruckLevel} af {TruckLevels.RequiredToLeaveBraila}. Køb \"Lastbil niveau 2\" i butikken.";

        public string CrewLine => CrewMet
            ? $"Crew: niveau {CrewLevel} (klar)"
            : $"Crew: niveau {CrewLevel} af {CrewLevels.RequiredToLeaveBraila}. Spil shows og natskift for at få erfaring.";

        public string PaymentLine => PaymentMet
            ? "Gæld: første afdrag er betalt (klar)"
            : "Gæld: første afdrag til baronen er ikke betalt endnu.";

        /// <summary>One line for the whole thing, for the leave button.</summary>
        public string SummaryLine => AllMet
            ? "Alt er klart. Værten kan forlade Braila."
            : "Crewet kan ikke forlade Braila endnu.";

        /// <summary>The check for Braila (Q36).</summary>
        public static LeaveTownRequirement ForBraila(int truckLevel, int crewLevel, bool firstPaymentMade)
            => new LeaveTownRequirement(truckLevel, crewLevel, firstPaymentMade);
    }
}
