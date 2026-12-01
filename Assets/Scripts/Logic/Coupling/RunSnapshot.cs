namespace CircusGame.Coupling
{
    /// <summary>Everything clients need to know about the run, as the server sends it (see <see cref="RunState.Snapshot"/>).</summary>
    public readonly struct RunSnapshot
    {
        public RunSnapshot(int dayNumber, bool showPlayedToday, double reputation, long ticketSalesLei, int audience, int seats,
            bool showSuccess, int showStars, long launderCap, long launderedToday)
        {
            DayNumber = dayNumber;
            ShowPlayedToday = showPlayedToday;
            Reputation = reputation;
            TicketSalesLei = ticketSalesLei;
            Audience = audience;
            Seats = seats;
            ShowSuccess = showSuccess;
            ShowStars = showStars;
            LaunderCap = launderCap;
            LaunderedToday = launderedToday;
        }

        public int DayNumber { get; }
        public bool ShowPlayedToday { get; }
        public double Reputation { get; }
        public long TicketSalesLei { get; }
        public int Audience { get; }
        public int Seats { get; }
        public bool ShowSuccess { get; }
        public int ShowStars { get; }
        public long LaunderCap { get; }
        public long LaunderedToday { get; }
    }
}
