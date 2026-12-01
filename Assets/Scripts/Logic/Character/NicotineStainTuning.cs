using System;

namespace CircusGame.Character
{
    /// <summary>
    /// Every number for the nicotine stain that slowly turns a smoker's fingers yellow-brown (GF-1 to GF-5 in
    /// docs/decision-tree.md). All values are guesses meant to be tuned after playtests, like <see cref="SicknessTuning"/>.
    /// Aim: about 60 ordinary cigarettes, roughly the whole Braila chapter (around four hours), make the fingers fully stained.
    /// </summary>
    [Serializable]
    public sealed class NicotineStainTuning
    {
        /// <summary>How far toward the nicotine colour the hands are tinted when the stain is full (0..1).</summary>
        public const float MaxTint = 0.85f;

        /// <summary>Upper bound of the stain. Fully yellow-brown at this value.</summary>
        public float MaxStain = 100f;

        /// <summary>Stain from one cigarette of any quality below <see cref="SicknessTuning.TopQualityFrom"/>.</summary>
        public float StainPerCigarette = 1.8f;

        /// <summary>Stain from a top-quality cigarette: a little gentler, like the load.</summary>
        public float StainPerTopCigarette = 1.3f;

        /// <summary>How much the stain fades in a minute of real time. Almost nothing: 2.4 over a four-hour chapter.</summary>
        public float FadePerMinute = 0.01f;

        /// <summary>Sleeping through to a new day keeps this share of the stain.</summary>
        public float KeptOverNight = 0.97f;

        /// <summary>The level (0..15) a stain value shows as. Rounds up, so the first cigarette is already visible.</summary>
        public int LevelFromStain(float stain)
        {
            if (stain <= 0f || MaxStain <= 0f)
            {
                return 0;
            }

            if (stain >= MaxStain)
            {
                return SicknessState.MaxLevel;
            }

            return (int)Math.Ceiling(stain / MaxStain * SicknessState.MaxLevel);
        }
    }
}
