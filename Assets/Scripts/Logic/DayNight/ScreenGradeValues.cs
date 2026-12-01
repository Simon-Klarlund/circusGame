namespace CircusGame.DayNight
{
    /// <summary>
    /// The numbers of the film grade for one <see cref="TimeOfDayLook"/> (GFX-1): noon is a soft warm grade, dawn and
    /// dusk are hot and saturated with strong bloom, the night is cool and dark so lamps, embers and the spotlight glow.
    /// <c>ScreenGrade</c> feeds them into the URP volume; the colours stay in Runtime.
    /// </summary>
    public readonly struct ScreenGradeValues
    {
        public ScreenGradeValues(float temperature, float saturation, float contrast, float exposure, float bloom, float vignette)
        {
            Temperature = temperature;
            Saturation = saturation;
            Contrast = contrast;
            Exposure = exposure;
            Bloom = bloom;
            Vignette = vignette;
        }

        /// <summary>White balance temperature (URP range -100 to 100; positive is warmer).</summary>
        public float Temperature { get; }

        /// <summary>Colour adjustments saturation (-100 to 100).</summary>
        public float Saturation { get; }

        /// <summary>Colour adjustments contrast (-100 to 100).</summary>
        public float Contrast { get; }

        /// <summary>Post exposure in EV.</summary>
        public float Exposure { get; }

        /// <summary>Bloom intensity.</summary>
        public float Bloom { get; }

        /// <summary>Vignette intensity (0 to 1).</summary>
        public float Vignette { get; }

        public static readonly ScreenGradeValues Noon = new ScreenGradeValues(6f, -4f, 10f, 0f, 0.5f, 0.25f);
        public static readonly ScreenGradeValues GoldenHour = new ScreenGradeValues(26f, 12f, 14f, 0.05f, 0.95f, 0.32f);
        public static readonly ScreenGradeValues Night = new ScreenGradeValues(-22f, -18f, 16f, -0.35f, 1.1f, 0.38f);

        public static ScreenGradeValues For(TimeOfDayLook look) => Lerp(Lerp(Noon, GoldenHour, look.Golden), Night, look.Night);

        public static ScreenGradeValues Lerp(ScreenGradeValues a, ScreenGradeValues b, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return new ScreenGradeValues(
                a.Temperature + (b.Temperature - a.Temperature) * t,
                a.Saturation + (b.Saturation - a.Saturation) * t,
                a.Contrast + (b.Contrast - a.Contrast) * t,
                a.Exposure + (b.Exposure - a.Exposure) * t,
                a.Bloom + (b.Bloom - a.Bloom) * t,
                a.Vignette + (b.Vignette - a.Vignette) * t);
        }
    }
}
