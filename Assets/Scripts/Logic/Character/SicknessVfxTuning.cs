using System;

namespace CircusGame.Character
{
    /// <summary>
    /// How strong each comic sickness effect looks: maps a sickness strength (0..1) to particle counts, sizes and
    /// rates, and works out how a ground splat fades. Engine-free so it can be unit tested; the runtime's
    /// SicknessVfx reads it to build the particle systems.
    /// </summary>
    public static class SicknessVfxTuning
    {
        /// <summary>Most splats a character leaves on the ground at once. A new one makes the oldest fade away.</summary>
        public const int MaxSplats = 25;

        /// <summary>How long a splat stays on the ground, in seconds, including its fade.</summary>
        public const float SplatLifetime = 20f;

        /// <summary>How long a splat takes to fade out at the end of its life, in seconds.</summary>
        public const float SplatFadeTime = 3f;

        /// <summary>How long a splat pushed out by a newer one takes to fade, in seconds.</summary>
        public const float SplatEvictFadeTime = 0.6f;

        /// <summary>Green face below this strength shows only the skin colour, no stink particles.</summary>
        public const float StinkThreshold = 0.5f;

        /// <summary>Smoke puffs in one cough: 0 when healthy, 4 at the weakest cough, 14 at full strength.</summary>
        public static int CoughPuffCount(float strength)
        {
            var s = Clamp01(strength);
            return s <= 0f ? 0 : (int)Math.Round(Lerp(4f, 14f, s), MidpointRounding.AwayFromZero);
        }

        /// <summary>Starting diameter of a cough puff in metres; it grows from there.</summary>
        public static float CoughPuffSize(float strength) => Lerp(0.15f, 0.35f, Clamp01(strength));

        /// <summary>Speed the cough smoke leaves the mouth with, in metres per second.</summary>
        public static float CoughPuffSpeed(float strength) => Lerp(0.6f, 1.6f, Clamp01(strength));

        /// <summary>Smoke puffs in one diarrhea 'pfft' cloud: 0 when healthy, 5 to 12 otherwise.</summary>
        public static int FartPuffCount(float strength)
        {
            var s = Clamp01(strength);
            return s <= 0f ? 0 : (int)Math.Round(Lerp(5f, 12f, s), MidpointRounding.AwayFromZero);
        }

        /// <summary>Red drops falling from each eye per second: 0 when not bleeding, 1.5 to 8 otherwise.</summary>
        public static float BloodDripRate(float strength)
        {
            var s = Clamp01(strength);
            return s <= 0f ? 0f : Lerp(1.5f, 8f, s);
        }

        /// <summary>Sweat drops flying off the head per second: 0 when dry, 2 to 12 otherwise.</summary>
        public static float SweatFlyRate(float strength)
        {
            var s = Clamp01(strength);
            return s <= 0f ? 0f : Lerp(2f, 12f, s);
        }

        /// <summary>
        /// Green stink twirls over the head per second. Nothing below <see cref="StinkThreshold"/>, then 1.5 rising
        /// to 6 at full strength, so only a properly green face smells.
        /// </summary>
        public static float StinkRate(float greenFace)
        {
            var s = Clamp01(greenFace);
            if (s < StinkThreshold)
            {
                return 0f;
            }

            return Lerp(1.5f, 6f, (s - StinkThreshold) / (1f - StinkThreshold));
        }

        /// <summary>
        /// Opacity of a splat <paramref name="age"/> seconds after it landed: fully visible, then a linear fade over
        /// the last <see cref="SplatFadeTime"/> seconds of <see cref="SplatLifetime"/>.
        /// </summary>
        public static float SplatAlpha(float age) => FadeAlpha(age, SplatLifetime, SplatFadeTime);

        /// <summary>
        /// Opacity at <paramref name="age"/> for something that lives <paramref name="lifetime"/> seconds and fades
        /// out linearly over its last <paramref name="fadeTime"/> seconds. 1 before the fade, 0 once it is over.
        /// </summary>
        public static float FadeAlpha(float age, float lifetime, float fadeTime)
        {
            if (age >= lifetime)
            {
                return 0f;
            }

            if (fadeTime <= 0f)
            {
                return 1f;
            }

            return Clamp01((lifetime - age) / fadeTime);
        }

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
