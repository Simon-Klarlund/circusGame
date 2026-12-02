using System;

namespace CircusGame.Coupling
{
    /// <summary>
    /// Every number for the coupling between day and night in milestone 4: ticket sales, the laundering cap, Braila's
    /// reputation and when "Start show" locks (docs/milestone-4.md, sections 3 to 5). All values are guesses meant to
    /// be tuned after playtests. A plain serializable class like <c>ShowTuning</c>, so the rules can be unit tested
    /// without assets; it can become the ScriptableObject from section 10 once someone wants to tune it in the
    /// Inspector.
    /// </summary>
    [Serializable]
    public sealed class CouplingTuning
    {
        // ---------------------------------------------------------------- Tickets (section 4)

        /// <summary>Seats in the starter tent.</summary>
        public int BaseSeats = 24;

        /// <summary>Seats each "Extra bench" from the phone shop adds.</summary>
        public int SeatsPerBench = 6;

        /// <summary>Share of the seats that fill at the lowest reputation (1 star).</summary>
        public double MinFill = 0.4;

        /// <summary>Share of the seats that fill at the highest reputation (5 stars).</summary>
        public double MaxFill = 1.0;

        public int TicketPriceLei = 10;

        // ---------------------------------------------------------------- Laundering (section 4, M4-1, M4-10)
        // The cap factors (× 2 after a successful show, × 1 after a failed one) are in BrailaEconomy (#84).

        /// <summary>The day board's slider moves in steps of this many lei.</summary>
        public long LaunderStepLei = 10;

        // ---------------------------------------------------------------- Reputation (section 5, M4-6)

        public double MinReputation = 1.0;
        public double MaxReputation = 5.0;

        /// <summary>Nobody knows the freakshow yet when the crew arrives in Braila.</summary>
        public double StartReputation = 1.0;

        /// <summary>Reputation is the average stars of this many most recent shows.</summary>
        public int ReputationShowWindow = 3;

        /// <summary>How much reputation a day without a show costs.</summary>
        public double NoShowReputationDrop = 0.5;

        /// <summary>
        /// Word of mouth (#104, RY-2): the share of the last town's reputation above (or below) the start value that a
        /// new town starts with. 0.5 means leaving Braila at 5 stars opens the next town at 3.
        /// </summary>
        public double WordOfMouthShare = 0.5;

        /// <summary>Extra reputation the posters from the phone shop give the next show.</summary>
        public double PosterReputationBonus = 1.0;

        /// <summary>The audience's start hype at 1 star.</summary>
        public float BaseStartHype = 30f;

        /// <summary>Extra start hype for each star of reputation above 1.</summary>
        public float StartHypePerStar = 2f;

        // ---------------------------------------------------------------- The day (section 3, M4-8)

        /// <summary>"Start show" locks this many seconds before the day ends, so the show can finish before night.</summary>
        public double ShowLockSecondsBeforeNight = 180.0;

        /// <summary>
        /// Day 1 holds the clock this many seconds before dusk while the first show is pending (#379), so the show
        /// can still start (it is above <see cref="ShowLockSecondsBeforeNight"/>).
        /// </summary>
        public double FirstShowHoldSecondsBeforeNight => ShowLockSecondsBeforeNight + 30.0;
    }
}
