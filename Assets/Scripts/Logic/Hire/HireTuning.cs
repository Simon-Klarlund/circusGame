namespace CircusGame.Hire
{
    /// <summary>Every number of the hire scene.</summary>
    public static class HireTuning
    {
        /// <summary>Seconds Stefan needs to walk from the lot's edge to the truck.</summary>
        public const float WalkSeconds = 14f;

        /// <summary>Seconds she spends handing out the phones before the scene is done.</summary>
        public const float HandoutSeconds = 6f;

        /// <summary>How close to Stefan a player must stand to hire her, in metres.</summary>
        public const float HireReach = 3.2f;

        /// <summary>The lot's rent and the size of Viorel's envelope, in clean lei (LOT-4b).</summary>
        public const long RentLei = 150;

        /// <summary>How close to the landlord a player must stand to pay him, in metres.</summary>
        public const float LandlordReach = 3f;

        /// <summary>How long the truck must stand still in the marked field (seconds).</summary>
        public const float ParkSeconds = 1.5f;

        /// <summary>Seconds per pulse of the painted parking field (POL-26).</summary>
        public const float ParkPulseSeconds = 1.6f;

        /// <summary>Seconds the field takes to fade away once the crew has parked (POL-26).</summary>
        public const float ParkFadeSeconds = 1.2f;

        /// <summary>Stefan's two hops when she is hired (POL-27): total seconds and height in metres.</summary>
        public const float HopSeconds = 1.0f;
        public const float HopHeight = 0.45f;
    }
}
