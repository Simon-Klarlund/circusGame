namespace CircusGame.Show
{
    /// <summary>
    /// How a show ended, handed to whoever listens on the server when it reaches the result board (milestone 4's
    /// "show slut" hook). The listener that pays the tickets (the run) fills in <see cref="TicketSalesLei"/>, and the
    /// result board shows that amount, so there is one ticket formula. 0 when nobody pays.
    /// </summary>
    public sealed class ShowOutcome
    {
        public ShowOutcome(int score, int stars, bool success)
        {
            Score = score;
            Stars = stars;
            Success = success;
        }

        public int Score { get; }
        public int Stars { get; }
        public bool Success { get; }

        /// <summary>Clean money the tickets paid into the wallet.</summary>
        public long TicketSalesLei { get; set; }
    }
}
