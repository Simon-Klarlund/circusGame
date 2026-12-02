namespace CircusGame.PreShow
{
    /// <summary>What came of one customer at the booth (SH-2d).</summary>
    public struct ChangeResult
    {
        /// <summary>Lei the customer was owed.</summary>
        public int Due;

        /// <summary>Lei the seller handed over (never more than due).</summary>
        public int Given;

        /// <summary>The customer saw the short change.</summary>
        public bool Noticed;

        /// <summary>Clean lei the seller keeps: the shortfall when nobody noticed, otherwise 0.</summary>
        public int Profit;

        /// <summary>People who walked out of the line after this cheat.</summary>
        public int WalkedOut;
    }

    /// <summary>The ticket seller's change-making (SH-2d): pure rules, judged by the host.</summary>
    public static class ChangeMaking
    {
        /// <summary>Change owed for a customer paying with <paramref name="note"/>.</summary>
        public static int Due(int note, PreShowTuning tuning) => note > tuning.TicketPriceLei ? note - tuning.TicketPriceLei : 0;

        /// <summary>Judges <paramref name="given"/> against what was due. A claim above or below the possible range is clamped.</summary>
        public static ChangeResult Judge(int note, int given, PreShowTuning tuning)
        {
            var due = Due(note, tuning);
            given = given < 0 ? 0 : given > due ? due : given;
            var shortBy = due - given;
            var noticed = due > 0 && shortBy > due * tuning.ChangeNoticeShare;
            return new ChangeResult { Due = due, Given = given, Noticed = noticed, Profit = noticed ? 0 : shortBy };
        }
    }
}
