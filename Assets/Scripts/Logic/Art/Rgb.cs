namespace CircusGame.Art
{
    /// <summary>An engine-free colour, 0 to 1 per channel, for vertex tints and brand colours.</summary>
    public readonly struct Rgb
    {
        public readonly float R, G, B;

        public Rgb(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        /// <summary>Both colours blended: 0 gives this one, 1 gives <paramref name="other"/>.</summary>
        public Rgb Lerp(Rgb other, float t) => new Rgb(R + (other.R - R) * t, G + (other.G - G) * t, B + (other.B - B) * t);

        public Rgb Scaled(float f) => new Rgb(R * f, G * f, B * f);

        public static readonly Rgb White = new Rgb(1f, 1f, 1f);
        public static readonly Rgb Black = new Rgb(0.07f, 0.07f, 0.08f);
        public static readonly Rgb Cream = new Rgb(0.93f, 0.88f, 0.76f);
        public static readonly Rgb Gold = new Rgb(0.95f, 0.72f, 0.22f);
        public static readonly Rgb Red = new Rgb(0.72f, 0.14f, 0.12f);
        public static readonly Rgb Chrome = new Rgb(0.80f, 0.82f, 0.84f);
        public static readonly Rgb Steel = new Rgb(0.46f, 0.47f, 0.50f);
        public static readonly Rgb Rubber = new Rgb(0.13f, 0.13f, 0.14f);
        public static readonly Rgb Glass = new Rgb(0.30f, 0.42f, 0.48f);
        public static readonly Rgb HeadGlass = new Rgb(1.00f, 0.93f, 0.72f);
        public static readonly Rgb TailGlass = new Rgb(0.78f, 0.10f, 0.08f);
        public static readonly Rgb Amber = new Rgb(0.95f, 0.58f, 0.10f);
        public static readonly Rgb Plank = new Rgb(0.62f, 0.46f, 0.30f);
        public static readonly Rgb Rust = new Rgb(0.42f, 0.26f, 0.15f);
    }
}
