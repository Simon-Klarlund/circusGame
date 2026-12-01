namespace CircusGame.Abilities
{
    /// <summary>Every number of the pranks (#73, PK-1 to PK-5) in one place. All are guesses.</summary>
    public static class PrankTuning
    {
        /// <summary>How far away a target may stand, in metres on the ground.</summary>
        public const float Range = 8f;

        /// <summary>Half the width of the aiming cone in degrees: the target must be roughly in front of the user.</summary>
        public const float AimHalfAngleDegrees = 30f;

        /// <summary>How long the world stays upside down (the issue's example: 5 seconds).</summary>
        public const float UpsideDownSeconds = 5f;

        /// <summary>How long the smoke clouds the target's view.</summary>
        public const float SmokeEyesSeconds = 6f;

        /// <summary>How long the jelly legs last, and how fast the target walks meanwhile (1 = normal).</summary>
        public const float JellyLegsSeconds = 6f;
        public const float JellyLegsSpeedFactor = 0.55f;

        /// <summary>How far the jelly legs sway the target's view, in degrees.</summary>
        public const float JellyLegsWobbleDegrees = 9f;

        /// <summary>How long the flip onto and off the head takes, in seconds.</summary>
        public const float FlipSeconds = 0.35f;
    }
}
