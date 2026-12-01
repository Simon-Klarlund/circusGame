namespace CircusGame.Townsfolk
{
    /// <summary>Every number of the townsfolk in one place, so they can be retuned (NA-1 to NA-5). All are guesses.</summary>
    public static class TownsfolkTuning
    {
        /// <summary>How close (flat, metres) a player must stand to a townsperson to talk.</summary>
        public const float TalkRadius = 2.5f;

        /// <summary>Extra metres the host allows on top of <see cref="TalkRadius"/>, because the client's position lags a little.</summary>
        public const float ServerTalkSlack = 1.5f;

        /// <summary>A townsperson turns to face the local player within this many metres.</summary>
        public const float FacePlayerRadius = 5f;

        /// <summary>How fast a townsperson turns, in degrees per second.</summary>
        public const float TurnDegreesPerSecond = 180f;

        /// <summary>Seconds a townsperson's answer stays on screen.</summary>
        public const float MessageSeconds = 6f;

        /// <summary>
        /// Smallest flat distance (metres) between a townsperson and any other E spot (easter-egg doors, Stefan, the
        /// truck), so two prompts never show at once. Checked by a dotnet test against the positions in
        /// <see cref="TownsfolkCatalog"/>.
        /// </summary>
        public const float MinGapToOtherInteractions = 2f * TalkRadius + 1f;
    }
}
