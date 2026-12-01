using System;

namespace CircusGame.UI
{
    /// <summary>
    /// Timing of the opening splash (ST-1, POL-1): black, a match strikes, the flame lights a cigarette, smoke rises
    /// and the title fades in, then the black lifts off the main menu. Every value is a pure function of the seconds
    /// since the splash began, so the screen only draws what this says. Later launches use the short version: just
    /// the fade from black (POL-2), so the menu never pops in.
    /// </summary>
    public sealed class SplashTimeline
    {
        public const float StrikeAt = 0.35f;
        public const float LightAt = 1.05f;
        public const float TitleAt = 1.45f;
        public const float TitleFullAt = 2.15f;
        public const float FullFadeOutAt = 3.0f;
        public const float FadeOutSeconds = 0.7f;
        public const float ShortFadeOutSeconds = 0.6f;

        readonly bool m_Full;

        public SplashTimeline(bool full)
        {
            m_Full = full;
        }

        /// <summary>True for the whole match-and-cigarette sequence, false for the short fade from black.</summary>
        public bool IsFull => m_Full;

        /// <summary>When the black starts lifting.</summary>
        public float FadeOutAt => m_Full ? FullFadeOutAt : 0f;

        /// <summary>Total length in seconds.</summary>
        public float TotalSeconds => FadeOutAt + (m_Full ? FadeOutSeconds : ShortFadeOutSeconds);

        public bool IsDone(float seconds) => seconds >= TotalSeconds;

        /// <summary>Where a skip (any key or click) jumps to: straight to the fade-out, never backwards.</summary>
        public float Skip(float seconds) => Math.Max(seconds, FadeOutAt);

        /// <summary>The black cover over the menu: 1 until the fade-out, then eased down to 0.</summary>
        public float Cover(float seconds)
        {
            var length = TotalSeconds - FadeOutAt;
            return 1f - SmoothStep(FadeOutAt, FadeOutAt + length, seconds);
        }

        /// <summary>Brightness of everything drawn on the black (match, cigarette, smoke, title); it fades with the cover.</summary>
        public float Content(float seconds) => m_Full ? Cover(seconds) : 0f;

        /// <summary>0..1 how far the lit match has travelled from the right towards the cigarette's tip.</summary>
        public float MatchTravel(float seconds) => m_Full ? SmoothStep(StrikeAt + 0.1f, LightAt, seconds) : 0f;

        /// <summary>The match flame: flares up at the strike, burns steady, then is shaken out after lighting.</summary>
        public float Flame(float seconds)
        {
            if (!m_Full || seconds < StrikeAt)
            {
                return 0f;
            }

            var flare = seconds < StrikeAt + 0.12f ? 1.6f - (seconds - StrikeAt) / 0.12f * 0.6f : 1f;
            return flare * (1f - SmoothStep(LightAt + 0.25f, LightAt + 0.75f, seconds));
        }

        /// <summary>The cigarette's ember: off, a hard draw that glows bright, then a steady burn.</summary>
        public float Ember(float seconds)
        {
            if (!m_Full || seconds < LightAt)
            {
                return 0f;
            }

            var draw = SmoothStep(LightAt, LightAt + 0.35f, seconds);
            var settle = SmoothStep(LightAt + 0.5f, LightAt + 1.1f, seconds);
            return draw * (1f - 0.35f * settle);
        }

        /// <summary>0..1 how much smoke rises from the tip.</summary>
        public float Smoke(float seconds) => m_Full ? SmoothStep(LightAt + 0.15f, TitleAt + 0.3f, seconds) : 0f;

        /// <summary>0..1 the title printed over the smoke.</summary>
        public float Title(float seconds) => m_Full ? SmoothStep(TitleAt, TitleFullAt, seconds) : 0f;

        static float SmoothStep(float from, float to, float value)
        {
            if (to <= from)
            {
                return value >= to ? 1f : 0f;
            }

            var t = Math.Min(1f, Math.Max(0f, (value - from) / (to - from)));
            return t * t * (3f - 2f * t);
        }
    }
}
