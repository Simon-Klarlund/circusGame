using System;

namespace CircusGame.Hire
{
    /// <summary>The look of the hire scene over time (POL-26, POL-27): the parking field's pulse and fade, and Stefan's hop when hired. Pure maths.</summary>
    public static class HireFx
    {
        /// <summary>How bright the painted field is (0.4 to 1) while the crew still has to park: a slow pulse.</summary>
        public static float ParkGlow(float seconds) => 0.7f + 0.3f * (float)Math.Sin(seconds * 2f * Math.PI / HireTuning.ParkPulseSeconds);

        /// <summary>How much of the field is left, 1 while pending and then 1 to 0 over <see cref="HireTuning.ParkFadeSeconds"/> after the crew has parked.</summary>
        public static float ParkVisible(HirePhase phase, float secondsSincePending)
        {
            if (phase == HirePhase.Pending)
            {
                return 1f;
            }

            return Math.Max(0f, Math.Min(1f, 1f - secondsSincePending / HireTuning.ParkFadeSeconds));
        }

        /// <summary>Stefan's height above the ground, in metres, <paramref name="age"/> seconds after she was hired: two happy hops, then still.</summary>
        public static float HopHeight(float age)
        {
            if (age < 0f || age >= HireTuning.HopSeconds)
            {
                return 0f;
            }

            return HireTuning.HopHeight * (float)Math.Abs(Math.Sin(age / HireTuning.HopSeconds * 2.0 * Math.PI));
        }
    }
}
