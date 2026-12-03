namespace CircusGame.PreShow
{
    /// <summary>Every number for the time before the first show (SH-1 to SH-4). Claude's first guesses; tune after a playtest.</summary>
    public sealed class PreShowTuning
    {
        /// <summary>Seats in the tent; the same as <c>CouplingTuning.BaseSeats</c>, so every screen shows one capacity (#371).</summary>
        public int Capacity = 24;

        /// <summary>How many must be inside before "Start the show" opens (SH-4).</summary>
        public int MinInsideToStart = 6;

        /// <summary>People walking up to the booth per minute with no posters at all.</summary>
        public float BaseArrivalsPerMinute = 3f;

        /// <summary>Extra arrivals per minute for each poster hung in town (SH-1).</summary>
        public float ArrivalsPerPoster = 4f;

        /// <summary>Longest the line at the booth gets; the rest give up and walk away.</summary>
        public int MaxQueue = 8;

        /// <summary>Seconds between one person and the next being let in when nobody works the booth.</summary>
        public float UnattendedAdmitSeconds = 12f;

        /// <summary>Seconds between two people being let in by the ticket seller (the seller's tap).</summary>
        public float SellerAdmitSeconds = 1f;

        /// <summary>People the barker pulls into the line with an ok hit (SH-2b).</summary>
        public int ShoutPullsIn = 2;

        /// <summary>People a perfect hit pulls in.</summary>
        public int ShoutPerfectPullsIn = 3;

        /// <summary>People a badly timed shout still pulls in.</summary>
        public int ShoutMissPullsIn = 1;

        /// <summary>Seconds before the barker can try again after a badly timed shout.</summary>
        public float ShoutMissCooldownSeconds = 3f;

        /// <summary>Seconds before the barker can shout again.</summary>
        public float ShoutCooldownSeconds = 6f;

        /// <summary>Clean lei one snack sells for at the kiosk.</summary>
        public int SnackLei = 8;

        /// <summary>Seconds between two kiosk sales.</summary>
        public float SnackCooldownSeconds = 3f;

        /// <summary>Snacks the kiosk sells before the show; people only buy so much.</summary>
        public int MaxSnackSales = 10;

        /// <summary>Seconds between two beard-care steps (SH-2e).</summary>
        public float PrepCooldownSeconds = 1.5f;

        /// <summary>Start hype for a step done at the right moment (comb, powder, dye in that order: 3 x 5/3 = +5 at best).</summary>
        public float CarePerfectHype = 5f / 3f;

        /// <summary>Start hype for a step that was a little off.</summary>
        public float CareOkHype = 1.4f;

        /// <summary>Start hype for a step with bad timing (right tool, wrong moment): 3 x 1 = +3, the old flat bonus, at the least.</summary>
        public float CareMissHype = 1f;

        /// <summary>Price of one ticket in lei (SH-2d).</summary>
        public int TicketPriceLei = 10;

        /// <summary>The notes customers pay with, one after the other. The seller counts out the change.</summary>
        public int[] BankNotes = { 20, 50 };

        /// <summary>A customer notices short change when the shortfall is more than this share of what was due.</summary>
        public float ChangeNoticeShare = 0.35f;

        /// <summary>Every this many noticed cheats a bunch of people walk out of the line.</summary>
        public int NoticedForWalkout = 2;

        /// <summary>People who leave the line at that point.</summary>
        public int WalkoutLeaves = 3;

        /// <summary>Start hype each noticed cheat costs the show.</summary>
        public float NoticedHypePenalty = 2f;

        /// <summary>The most start hype cheating can cost in all.</summary>
        public float MaxCheatHypePenalty = 10f;

        /// <summary>How far from a station a player may stand to work it.</summary>
        public float StationReach = 2.6f;

        /// <summary>Sideways distance of the line from the booth (metres, SH-3).</summary>
        public float QueueOffsetX = 0.2f;

        /// <summary>Distance from the booth to the first person in the line, along the street (metres).</summary>
        public float QueueFirstOffsetZ = -1.5f;

        /// <summary>Distance between two people in the line (metres).</summary>
        public float QueueSpacing = 0.9f;

        /// <summary>People at the front who give up and leave when a thief is noticed in the line.</summary>
        public int ScareLeaves = 2;

        public static PreShowTuning Default => new PreShowTuning();
    }
}
