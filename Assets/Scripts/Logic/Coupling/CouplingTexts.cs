namespace CircusGame.Coupling
{
    /// <summary>English player-facing lines for the run (the day board and the locked "Start show").</summary>
    public static class CouplingTexts
    {
        /// <summary>Why "Start show" is locked, or null when it is open.</summary>
        public static string StartLockReason(ShowStartLock startLock)
        {
            switch (startLock)
            {
                case ShowStartLock.AlreadyPlayed: return "Today's show is done. Next show tomorrow.";
                case ShowStartLock.Night: return "No shows at night. Next show tomorrow.";
                case ShowStartLock.TooLate: return "Too late for a show today. Night is closing in.";
                default: return null;
            }
        }

        /// <summary>One line about what the host laundered after the show, for the event feed.</summary>
        public static string Laundered(long amount) =>
            amount > 0 ? $"{amount} lei of dirty money got washed through ticket sales." : "No money got laundered today.";
    }
}
