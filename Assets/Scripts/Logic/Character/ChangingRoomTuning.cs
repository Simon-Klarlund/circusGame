namespace CircusGame.Character
{
    /// <summary>Numbers for the changing room (FP-3 to FP-6), kept in one place so they can be retuned.</summary>
    public static class ChangingRoomTuning
    {
        /// <summary>How close (metres) the player must be to the mirror for E to open the changing room.</summary>
        public const float MirrorReach = 1.8f;

        /// <summary>
        /// Open idea, not used yet (FP-6): hype added to a performer's first entrance when dressed up. The show code
        /// would check <c>AppearanceExtras.IsDressedUp</c> and add this; <c>ShowDirector</c> is untouched for now.
        /// </summary>
        public const float DressedUpEntranceHype = 2f;
    }
}
