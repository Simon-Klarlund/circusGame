namespace CircusGame.DayNight
{
    /// <summary>
    /// Where the sun (by day) or the moon (by night) is and how bright it is, as one continuous path (QA 9): the light
    /// keeps turning the same way across dusk and dawn instead of jumping back 160°, and brightness, colour and ambient
    /// slide from dusk to moonlight while night fades in (<see cref="TimeOfDayLook.Night"/>). <c>DayNightCycle</c> turns
    /// these numbers into the light's rotation, intensity and colour.
    /// </summary>
    public readonly struct SunPath
    {
        public const float LowElevation = 9f;
        public const float NoonElevation = 60f;
        public const float MoonElevation = 35f;

        /// <summary>Heading at dawn relative to the scene sun's own yaw; the day arc ends at <see cref="DayEndHeading"/>.</summary>
        public const float DayStartHeading = -80f;
        public const float DayEndHeading = 80f;

        public const float DuskIntensity = 0.65f; // #527: the first minutes of day 1 were nearly black in the shade
        public const float MoonLowIntensity = 0.08f;
        public const float MoonHighIntensity = 0.3f;
        public const float DuskAmbient = 0.95f;
        public const float NightAmbient = 0.55f;

        public SunPath(float elevation, float heading, float intensity, float ambient, float moonBlend, float dayArc)
        {
            Elevation = elevation;
            Heading = heading;
            Intensity = intensity;
            Ambient = ambient;
            MoonBlend = moonBlend;
            DayArc = dayArc;
        }

        /// <summary>Degrees above the horizon.</summary>
        public float Elevation { get; }

        /// <summary>Degrees added to the scene sun's yaw. Grows through day and night, wrapping by 360 each full day.</summary>
        public float Heading { get; }

        /// <summary>Multiplier on the scene sun's intensity.</summary>
        public float Intensity { get; }

        /// <summary>Multiplier on the scene's ambient intensity.</summary>
        public float Ambient { get; }

        /// <summary>0 = sun colours, 1 = moon colour.</summary>
        public float MoonBlend { get; }

        /// <summary>By day 0 at dawn/dusk and 1 at noon, for blending the dusk colour into the sun's own colour; 0 at night.</summary>
        public float DayArc { get; }

        public static SunPath For(DayNightState state) => For(state.IsNight, state.PhaseProgress);

        public static SunPath For(bool isNight, double phaseProgress)
        {
            var progress = (float)(phaseProgress < 0.0 ? 0.0 : phaseProgress > 1.0 ? 1.0 : phaseProgress);
            var arc = (float)System.Math.Sin(progress * System.Math.PI);
            if (!isNight)
            {
                return new SunPath(
                    Lerp(LowElevation, NoonElevation, arc),
                    Lerp(DayStartHeading, DayEndHeading, progress),
                    Lerp(DuskIntensity, 1f, arc),
                    Lerp(DuskAmbient, 1f, arc),
                    0f,
                    arc);
            }

            // The moon carries on from where the sun set round to where it rises (80° -> 280°, the same as -80°).
            var night = TimeOfDayLook.For(true, progress).Night;
            return new SunPath(
                Lerp(LowElevation, MoonElevation, arc),
                Lerp(DayEndHeading, DayStartHeading + 360f, progress),
                Lerp(DuskIntensity, Lerp(MoonLowIntensity, MoonHighIntensity, arc), night),
                Lerp(DuskAmbient, NightAmbient, night),
                night,
                0f);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
