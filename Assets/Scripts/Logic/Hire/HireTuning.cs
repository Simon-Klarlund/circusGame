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

        /// <summary>How close to its parking spot the truck must stand (m) before Stefan turns up (AR-7).</summary>
        public const float ParkRadius = 15f;

        /// <summary>How long the truck must stand still there (seconds).</summary>
        public const float ParkSeconds = 1.5f;
    }
}
