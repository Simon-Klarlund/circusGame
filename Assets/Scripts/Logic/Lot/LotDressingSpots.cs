namespace CircusGame.Lot
{
    /// <summary>
    /// Where the empty lot's dressing stands (POL-25): weed tufts, puddles and one lamp. Pure look, but the spots are
    /// rules: <c>LotDressingTests</c> keeps every one of them clear of the parking field, the tent, the E spots and the camp.
    /// </summary>
    public static class LotDressingSpots
    {
        /// <summary>A weed tuft or puddle: centre (x, z) and its radius in metres.</summary>
        public readonly struct Spot
        {
            public readonly float X;
            public readonly float Z;
            public readonly float Radius;

            public Spot(float x, float z, float radius)
            {
                X = x;
                Z = z;
                Radius = radius;
            }
        }

        /// <summary>Weeds along the fence and a few tufts in the cracked ground.</summary>
        public static readonly Spot[] Weeds =
        {
            new Spot(-28.8f, -3f, 0.6f), new Spot(-28.8f, -0.5f, 0.5f),
            new Spot(28.8f, -4f, 0.6f), new Spot(28.6f, 0f, 0.5f), new Spot(28.7f, 10f, 0.6f),
            new Spot(5f, 28.8f, 0.6f), new Spot(-4f, 28.8f, 0.5f),
            new Spot(12f, -28.8f, 0.6f), new Spot(2f, -28.8f, 0.5f), new Spot(-10f, -28.8f, 0.6f),
            new Spot(6f, -17f, 0.5f), new Spot(-7f, -9f, 0.5f),
        };

        /// <summary>Flat puddles on the open south side.</summary>
        public static readonly Spot[] Puddles =
        {
            new Spot(-1f, -15f, 1.2f), new Spot(9f, -12f, 1.6f), new Spot(14f, -3f, 0.9f),
            new Spot(-3f, -20f, 1.4f), new Spot(18f, -9f, 1.0f),
        };

        /// <summary>The one lamp, by the west fence.</summary>
        public static readonly Spot Lamp = new Spot(-27.5f, -6f, 0.3f);
    }
}
