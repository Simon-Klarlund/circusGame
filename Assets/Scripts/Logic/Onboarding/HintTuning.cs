namespace CircusGame.Onboarding
{
    /// <summary>The onboarding hints' numbers in one place (OB-2).</summary>
    public static class HintTuning
    {
        /// <summary>How long a card stays up if nobody presses F1. Running out counts as seen.</summary>
        public const float ShowSeconds = 14f;

        /// <summary>Quiet time between two cards, so they don't stack up back to back.</summary>
        public const float GapSeconds = 3f;

        /// <summary>
        /// A queued hint whose situation hasn't been seen for this long is dropped (not marked seen), so it doesn't
        /// pop up after the moment has passed. The HUD re-requests hints a few times a second while they apply.
        /// </summary>
        public const float StaleSeconds = 2f;
    }
}
