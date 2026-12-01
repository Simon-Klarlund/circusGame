namespace CircusGame.Coupling
{
    /// <summary>Whether the host may press "Start show" now, and if not, why (M4-8).</summary>
    public enum ShowStartLock
    {
        Open,

        /// <summary>Only one show a day, and today's is played.</summary>
        AlreadyPlayed,

        /// <summary>Shows are a day thing; the ring is a factory at night.</summary>
        Night,

        /// <summary>The last minutes of the day: a show started now couldn't finish before night.</summary>
        TooLate,
    }
}
