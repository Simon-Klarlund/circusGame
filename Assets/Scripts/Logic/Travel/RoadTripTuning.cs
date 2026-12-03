namespace CircusGame.Travel
{
    /// <summary>
    /// Every number of the road trip in one place (K3, VJ-1 to VJ-6). All are first guesses to retune after a playtest.
    /// At the truck's 11 m/s top speed (13.75 m/s at level 2) 1800 m takes 2.2 to 2.7 minutes and 700 m takes about
    /// 1 minute. K3 asked for about 2 minutes in; shortened to about 1 minute after the first playtest (AR-8).
    /// </summary>
    public static class RoadTripTuning
    {
        /// <summary>How far the crew must drive along the road out of the town (m).</summary>
        public const float LeaveRoadMeters = 1800f;

        /// <summary>The longest the road out may take (s), so a stuck truck never holds the trip up. 5 minutes, the top of K3.</summary>
        public const float LeaveMaxSeconds = 300f;

        /// <summary>The cutscene length (s). The host can skip it.</summary>
        public const float CutsceneSeconds = 24f;

        /// <summary>How far the crew must drive to get into the next town (m): Braila's arrival route from the port square to just short of the lot's gate (#496).</summary>
        public const float ArriveRoadMeters = 240f;

        /// <summary>The longest the drive into the town may take (s).</summary>
        public const float ArriveMaxSeconds = 120f;

        /// <summary>How long the "next town comes after the demo" card stays up before the trip ends (s).</summary>
        public const float ArrivedSeconds = 10f;

        /// <summary>How long someone may stand outside the truck during the trip before they are put back (s).</summary>
        public const float PullBackGraceSeconds = 2f;

        /// <summary>Seconds after a teleport during which the driven distance is not measured, so old positions never count.</summary>
        public const float SettleSeconds = 1.5f;

        /// <summary>How often the server sends the trip state to the clients while a trip runs (s).</summary>
        public const float BroadcastSeconds = 0.5f;

        /// <summary>How long a refusal or notice stays on screen (s).</summary>
        public const float NoticeSeconds = 6f;
    }
}
