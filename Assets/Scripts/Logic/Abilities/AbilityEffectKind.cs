namespace CircusGame.Abilities
{
    /// <summary>
    /// What an ability does besides its visible flourish. Other systems read these through the static queries in
    /// <c>AbilityEffectQuery</c> (runtime) instead of knowing about single abilities.
    /// </summary>
    public enum AbilityEffectKind
    {
        /// <summary>Only a visible effect and a text.</summary>
        None = 0,

        /// <summary>Extra show score for the user, as a fraction (0.1 = +10 %), for a while.</summary>
        ShowBonus = 1,

        /// <summary>The audience laughs more at the user, as a fraction of extra hype, for a while.</summary>
        AudienceLaugh = 2,

        /// <summary>Customers pay more for a pack the user sells, as a fraction, for a while.</summary>
        SalesPrice = 3,

        /// <summary>The user jumps higher, as a fraction of extra jump height, for a while.</summary>
        JumpBoost = 4,

        /// <summary>Wakes every sleeping crew member at once. Instant, host only.</summary>
        WakeCrew = 5,

        /// <summary>The police bear loses track of the user for a while.</summary>
        PoliceEscape = 6,

        /// <summary>Prank (#73): the target sees the world upside down for a while. Runs on the target, not the user.</summary>
        PrankUpsideDown = 7,

        /// <summary>Prank (#73): smoke in the target's eyes clouds their view for a while.</summary>
        PrankSmokeEyes = 8,

        /// <summary>Prank (#73): the target walks slowly on wobbly legs for a while; magnitude is the speed factor.</summary>
        PrankJellyLegs = 9,
    }
}
