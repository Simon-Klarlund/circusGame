namespace CircusGame.Pickpocket
{
    /// <summary>
    /// Every number of the audience pickpocketing (#51, decision-tree LT-1 and following) in one place. All values are
    /// guesses. Distances are metres on the ground plane, money is dirty lei.
    /// </summary>
    public static class PickpocketTuning
    {
        /// <summary>How long E is held at an audience member before the wallet is lifted.</summary>
        public const float HoldSeconds = 1.6f;

        /// <summary>How close to the seat the thief must stand.</summary>
        public const float ReachMetres = 1.4f;

        /// <summary>The wallet holds at least this much (dirty lei).</summary>
        public const int MinLoot = 6;

        /// <summary>The wallet holds at most this much (dirty lei).</summary>
        public const int MaxLoot = 18;

        /// <summary>Each player may try this many times a day (successful or not).</summary>
        public const int MaxTriesPerDay = 4;

        /// <summary>Chance of being noticed on the first try of the day, from behind.</summary>
        public const float BaseNoticeChance = 0.10f;

        /// <summary>Added to the chance for each try the player already made today.</summary>
        public const float NoticeChancePerPriorTry = 0.12f;

        /// <summary>Added to the chance when the audience member faces the thief.</summary>
        public const float LookingBonus = 0.40f;

        /// <summary>The chance never goes above this, so a try is never a sure catch.</summary>
        public const float MaxNoticeChance = 0.90f;

        /// <summary>The audience member looks at the thief when the thief is within this angle of where they face.</summary>
        public const float LookingHalfAngleDegrees = 75f;

        /// <summary>Hype lost when a theft is noticed while a show is running.</summary>
        public const float NoticedHypePenalty = 4f;

        /// <summary>How long a noticed thief stays wanted by the bear, in seconds (chase time plus a margin).</summary>
        public const float WantedSeconds = 25f;

        /// <summary>The bear arrives from the tent yard's edge, this far from the thief at most (metres).</summary>
        public const float BearArrivalDistance = 12f;

        /// <summary>The minimum time between two tries by one player, checked by the server (seconds).</summary>
        public const float MinSecondsBetweenTries = 1.0f;
    }
}
