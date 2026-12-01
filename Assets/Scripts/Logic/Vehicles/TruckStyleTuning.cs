namespace CircusGame.Vehicles
{
    /// <summary>All numbers for the truck's styling and cargo area (#79, TR-1 to TR-6). Prices are guesses, to be retuned.</summary>
    public static class TruckStyleTuning
    {
        /// <summary>One paint job, in clean lei (TR-1).</summary>
        public const long PaintPrice = 120;

        /// <summary>The hand-painted circus sign on the sides (TR-2).</summary>
        public const long SignPrice = 90;

        /// <summary>String lights along the bed (TR-3).</summary>
        public const long LightsPrice = 110;

        /// <summary>The circus horn that replaces the lorry horn (TR-4).</summary>
        public const long HornPrice = 80;

        /// <summary>Cargo slots on a level 1 truck (TR-5).</summary>
        public const int Level1CargoSlots = 4;

        /// <summary>Cargo slots on a level 2 truck (TR-5).</summary>
        public const int Level2CargoSlots = 8;

        // The cargo area is used from beside or behind the bed, in the truck's local space (m). Matches TruckLayout's bed.
        public const float CargoReachX = 3.3f;
        public const float CargoReachFrontZ = 1.8f;
        public const float CargoReachBackZ = -6.6f;
        public const float CargoReachMinY = -1f;
        public const float CargoReachMaxY = 3.5f;

        /// <summary>Paint colours as 0 to 1 RGB. <see cref="TruckPaint.Original"/> returns the rusty brown.</summary>
        public static void PaintColor(TruckPaint paint, out float r, out float g, out float b)
        {
            switch (paint)
            {
                case TruckPaint.Blue:
                    r = 0.16f;
                    g = 0.35f;
                    b = 0.68f;
                    break;
                case TruckPaint.Green:
                    r = 0.20f;
                    g = 0.50f;
                    b = 0.28f;
                    break;
                case TruckPaint.Yellow:
                    r = 0.88f;
                    g = 0.70f;
                    b = 0.18f;
                    break;
                default:
                    r = 0.62f;
                    g = 0.38f;
                    b = 0.22f;
                    break;
            }
        }
    }
}
