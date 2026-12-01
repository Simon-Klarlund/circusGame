namespace CircusGame.Police
{
    /// <summary>
    /// Every number of the jail's cellmates (#55, FG-1 to FG-6) in one place, so playtests can retune them [guesses].
    /// Positions are on the ground plane in metres, relative to the centre of the police cell (<c>PoliceCellLevel.Center</c>).
    /// A jailed player stands still in the middle of the cell (PB-3), so the cellmates stand within talking reach of it.
    /// </summary>
    public static class CellmateTuning
    {
        /// <summary>Where the old-timer stands: by the barred window.</summary>
        public static readonly PlanePoint OldTimerSpot = new PlanePoint(-1.3f, 1.4f);

        /// <summary>Where the tattoo artist stands: at the foot of the bunk on the other side.</summary>
        public static readonly PlanePoint TattooArtistSpot = new PlanePoint(1.4f, -1.2f);

        /// <summary>How close (flat metres) a jailed player must be to a cellmate to talk.</summary>
        public const float TalkRadius = 2.6f;

        /// <summary>Extra metres the host allows on top of <see cref="TalkRadius"/>, because the client's position lags a little.</summary>
        public const float ServerTalkSlack = 1f;

        /// <summary>The player talks to the cellmate they face, within this many degrees either side of straight ahead.</summary>
        public const float FacingDegrees = 50f;

        /// <summary>Seconds a cellmate's line stays on screen.</summary>
        public const float MessageSeconds = 6f;

        /// <summary>Seconds after the cell door shuts before a cellmate says hello, so it doesn't hide the "caught" message.</summary>
        public const float GreetingDelaySeconds = 3f;
    }
}
