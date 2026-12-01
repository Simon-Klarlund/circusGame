namespace CircusGame.Show
{
    /// <summary>What the result board shows after a show (docs/milestone-2.md, section 6).</summary>
    public sealed class ShowResults
    {
        public int Score { get; }
        public int AudienceHype { get; }
        public float JudgeShift { get; }
        public int Stars { get; }
        public bool Success { get; }
        public string BestTrick { get; }
        public string FirstFail { get; }
        public int TicketSalesLei { get; }
        public string JudgeLines { get; }
        public bool HadJudges { get; }

        /// <summary>One English line on where the hype came from and went, for example "start 30 · tricks +22 · ...".</summary>
        public string HypeBreakdown { get; }

        public ShowResults(int score, int audienceHype, float judgeShift, int stars, bool success, string bestTrick,
            string firstFail, int ticketSalesLei, string judgeLines, bool hadJudges, string hypeBreakdown = null)
        {
            HypeBreakdown = hypeBreakdown ?? string.Empty;
            Score = score;
            AudienceHype = audienceHype;
            JudgeShift = judgeShift;
            Stars = stars;
            Success = success;
            BestTrick = bestTrick;
            FirstFail = firstFail;
            TicketSalesLei = ticketSalesLei;
            JudgeLines = judgeLines;
            HadJudges = hadJudges;
        }
    }
}
