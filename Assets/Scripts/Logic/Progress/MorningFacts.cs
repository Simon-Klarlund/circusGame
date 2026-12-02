using System.Collections.Generic;

namespace CircusGame.Progress
{
    /// <summary>
    /// What one machine knows at dawn, for <see cref="MorningReport"/>. The night's change is measured on each machine
    /// from what is already synced (wallet and crew XP at dusk and at dawn, MB-2), so no new message is needed.
    /// A machine that joined during the night has no dusk numbers: leave <see cref="HasNight"/> false.
    /// </summary>
    public sealed class MorningFacts
    {
        /// <summary>The day that just started.</summary>
        public int DayNumber { get; set; } = 1;

        /// <summary>True when this machine saw the night start, so the deltas below mean something.</summary>
        public bool HasNight { get; set; }

        /// <summary>Change in dirty money over the night (sales minus supplies, fines and bail).</summary>
        public long NightDirtyChange { get; set; }

        /// <summary>Crew XP gained over the night.</summary>
        public int NightXpGained { get; set; }

        public long CleanLei { get; set; }

        public long DirtyLei { get; set; }

        public int CrewXp { get; set; }

        public int TruckLevel { get; set; } = 1;

        public bool FirstPaymentMade { get; set; }

        public long NextPaymentLei { get; set; }

        public long TruckPriceLei { get; set; }

        /// <summary>Names of hired crew members who are tired (fatigue 50 or more).</summary>
        public IList<string> TiredCrew { get; set; } = new List<string>();

        /// <summary>Wage points the crew still expects this morning (#36).</summary>
        public int WagesDue { get; set; }

        /// <summary>True when yesterday ended without a show (#389). Only meaningful with <see cref="HasNight"/>.</summary>
        public bool ShowMissed { get; set; }

        /// <summary>Players the police bear caught since last dawn, with the fine each cost (#389).</summary>
        public IList<CaughtPlayer> Caught { get; set; } = new List<CaughtPlayer>();

        /// <summary>Players sitting in the cell this morning.</summary>
        public int JailedPlayers { get; set; }
    }
}
