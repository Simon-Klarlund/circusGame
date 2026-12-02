using System;

namespace CircusGame.Audio
{
    /// <summary>
    /// How loud the day and night town ambience are (LY-10). The two beds crossfade over the start and end of each phase,
    /// so dusk and dawn blend instead of switching.
    /// </summary>
    public static class AmbienceMix
    {
        /// <summary>Share (0 to 1) of a phase that is spent crossfading at each end.</summary>
        public const float CrossfadeShare = 0.12f;

        /// <summary>Returns the day and night levels (each 0 to 1) for a phase and how far into it we are (0 to 1).</summary>
        public static (float day, float night) Levels(bool isNight, double phaseProgress)
        {
            var progress = (float)Math.Min(1.0, Math.Max(0.0, phaseProgress));
            var edge = Math.Min(progress, 1f - progress) / CrossfadeShare;
            var own = Smooth(Math.Min(1f, 0.5f + edge * 0.5f));
            var other = 1f - own;
            return isNight ? (other, own) : (own, other);
        }

        /// <summary>Gap in seconds before the next one-shot (a crow by day, an owl by night), from a random value 0 to 1.</summary>
        public static float NextOneShotDelay(float random01)
        {
            var value = Math.Min(1f, Math.Max(0f, random01));
            return AudioTuning.AmbienceOneShotMin + value * (AudioTuning.AmbienceOneShotMax - AudioTuning.AmbienceOneShotMin);
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
