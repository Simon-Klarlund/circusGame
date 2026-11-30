namespace CircusGame.Intro
{
    /// <summary>All the intro's numbers in one place, so they can be retuned (decisions IN-1 to IN-8).</summary>
    public static class IntroTuning
    {
        /// <summary>Metres from Stefan at which the crew counts as having found her (<see cref="IntroStep.Arrive"/>).</summary>
        public const float NoticeStefanRadius = 7f;

        /// <summary>Metres from Stefan a player may stand and still talk to her with E.</summary>
        public const float TalkRadius = 3.5f;

        /// <summary>Minimum seconds between two accepted talk presses, so a double tap doesn't skip a line.</summary>
        public const float TalkCooldownSeconds = 0.35f;

        /// <summary>How long the "Stefan joins the crew" step lasts.</summary>
        public const float JoinSeconds = 4f;

        /// <summary>Metres from the tent's prep room door that counts as reaching the tent.</summary>
        public const float TentRadius = 4f;

        /// <summary>Metres from a back room station at which Stefan has "shown" it.</summary>
        public const float StationRadius = 3.2f;

        /// <summary>Metres from the middle of the back room that counts as being in it.</summary>
        public const float BackRoomRadius = 6f;

        /// <summary>How long Stefan's last tour line stays up before the intro ends.</summary>
        public const float OutroSeconds = 7f;

        /// <summary>Only this day's night gets the back room tour.</summary>
        public const int TourDay = 1;
    }
}
