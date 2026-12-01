using CircusGame.Night;
using CircusGame.Show;

namespace CircusGame.Onboarding
{
    /// <summary>
    /// What the local player's client sees right now, gathered by the HUD from state the host already replicates.
    /// <see cref="HintRules"/> turns it into the hints that apply (OB-4).
    /// </summary>
    public struct HintSituation
    {
        /// <summary>The day/night clock is running (we are in a game, not the connection menu).</summary>
        public bool InGame;
        public int DayNumber;
        public bool IsNight;

        /// <summary>Seconds until the phase (day or night) ends.</summary>
        public double SecondsLeftInPhase;

        /// <summary>The intro is still walking the crew to Stefan or the tent; day hints wait until it is done.</summary>
        public bool IntroBusy;

        public bool ShowRunning;
        public ShowPhase ShowPhase;
        public PerformerRole LocalRole;

        /// <summary>The back room factory is open (night, or forced open for testing).</summary>
        public bool FactoryOpen;
        public NightItemKind Held;
        public bool Rolling;

        /// <summary>Hired crew, Stefan included (she is hired from the start, CR-1).</summary>
        public int HiredCrew;

        /// <summary>The local player is the host (wages are paid by the host).</summary>
        public bool IsHost;

        public bool BearActive;
        public bool LocalJailed;

        /// <summary>The debt panel exists (the Braila progress is running).</summary>
        public bool HasDebt;
        public bool DebtFirstPaymentMade;
    }
}
