namespace CircusGame.Coupling
{
    /// <summary>Danish player-facing lines for the run (the day board and the locked "Start show").</summary>
    public static class CouplingTexts
    {
        /// <summary>Why "Start show" is locked, or null when it is open.</summary>
        public static string StartLockReason(ShowStartLock startLock)
        {
            switch (startLock)
            {
                case ShowStartLock.AlreadyPlayed: return "Dagens show er spillet. Næste show i morgen.";
                case ShowStartLock.Night: return "Ingen shows om natten. Næste show i morgen.";
                case ShowStartLock.TooLate: return "For sent til et show i dag. Natten nærmer sig.";
                default: return null;
            }
        }

        /// <summary>One line about what the host laundered after the show, for the event feed.</summary>
        public static string Laundered(long amount) =>
            amount > 0 ? $"{amount} lei sorte penge blev vasket gennem billetsalget." : "Der blev ikke vasket penge i dag.";
    }
}
