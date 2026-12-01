namespace CircusGame.DayNight
{
    /// <summary>
    /// How the light should feel at one moment of the day/night cycle (GFX-1): golden around dawn and dusk, neutral at
    /// noon, blue at night. Both factors are 0 to 1 and change smoothly, also across the day/night switch, so the screen
    /// grade, fog and dust can blend instead of jumping when the phase changes.
    /// </summary>
    public readonly struct TimeOfDayLook
    {
        /// <summary>Share of a day phase, from each end, that still has golden light.</summary>
        public const double GoldenWidth = 0.18;

        /// <summary>Share of the night phase, from each end, over which night fades in (after dusk) or out (before dawn).</summary>
        public const double NightFadeWidth = 0.12;

        public TimeOfDayLook(float golden, float night)
        {
            Golden = golden;
            Night = night;
        }

        /// <summary>1 right at dawn and dusk, 0 at noon and in the middle of the night.</summary>
        public float Golden { get; }

        /// <summary>1 in the middle of the night, 0 all day.</summary>
        public float Night { get; }

        /// <summary>Plain daylight, used when no cycle is running (menus, the stage builder).</summary>
        public static TimeOfDayLook Noon => new TimeOfDayLook(0f, 0f);

        public static TimeOfDayLook For(DayNightState state) => For(state.IsNight, state.PhaseProgress);

        /// <param name="isNight">Whether the cycle is in the night phase.</param>
        /// <param name="phaseProgress">0 at the start of the phase, 1 at its end.</param>
        public static TimeOfDayLook For(bool isNight, double phaseProgress)
        {
            var progress = Clamp01(phaseProgress);
            var fromEdge = progress < 1.0 - progress ? progress : 1.0 - progress;
            if (isNight)
            {
                var night = SmoothStep(fromEdge / NightFadeWidth);
                return new TimeOfDayLook(1f - night, night);
            }

            return new TimeOfDayLook(1f - SmoothStep(fromEdge / GoldenWidth), 0f);
        }

        static double Clamp01(double value) => value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;

        static float SmoothStep(double value)
        {
            var x = Clamp01(value);
            return (float)(x * x * (3.0 - 2.0 * x));
        }
    }
}
