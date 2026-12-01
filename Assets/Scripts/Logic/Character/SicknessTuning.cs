using System;

namespace CircusGame.Character
{
    /// <summary>
    /// Every number for how smoking makes a character sick (AD3, decisions SY-1 to SY-6 in docs/decision-tree.md).
    /// All values are guesses meant to be tuned after playtests, like <c>ShowTuning</c>.
    /// </summary>
    [Serializable]
    public sealed class SicknessTuning
    {
        /// <summary>Upper bound of the smoker's load. Every effect is at full strength well before it.</summary>
        public float MaxLoad = 100f;

        /// <summary>Load from one ordinary cigarette (a smoke ring in the show counts as one).</summary>
        public float LoadPerCigarette = 7f;

        /// <summary>Load from a poor cigarette (quality under <see cref="PoorQualityBelow"/>).</summary>
        public float LoadPerPoorCigarette = 12f;

        /// <summary>Load from a top-quality cigarette (quality at or over <see cref="TopQualityFrom"/>): gentler.</summary>
        public float LoadPerTopCigarette = 4f;

        /// <summary>Load from a bad batch, on top of its acute flare.</summary>
        public float LoadPerBadBatch = 25f;

        /// <summary>The nicotine stain on the fingers (GF-1..), kept apart from the sickness load.</summary>
        public NicotineStainTuning Stain = new NicotineStainTuning();

        public int PoorQualityBelow = 30;
        public int TopQualityFrom = 80;

        /// <summary>A cigarette at or under this quality is a bad batch (matches <c>BlendCalculator.BadBatchQuality</c>).</summary>
        public int BadBatchQualityAtMost = 15;

        /// <summary>How fast the load wears off on its own, per minute of real time.</summary>
        public float LoadDecayPerMinute = 1.5f;

        /// <summary>Sleeping through to a new day keeps this share of the load.</summary>
        public float LoadKeptOverNight = 0.5f;

        /// <summary>Obesity only shrinks overnight, and keeps this share of its level.</summary>
        public float ObesityKeptOverNight = 0.67f;

        /// <summary>The tooth falls out once the load reaches this, and stays out for the rest of the session.</summary>
        public float ToothFallsOutAt = 60f;

        /// <summary>This many cigarettes within <see cref="ChainSmokeSeconds"/> is chain smoking: a sweaty, green flare.</summary>
        public int ChainSmokeCount = 3;
        public float ChainSmokeSeconds = 90f;

        /// <summary>
        /// Load at which each effect starts and reaches full strength, indexed by <see cref="SicknessEffect"/>.
        /// The order is the escalation: cough and red nose first, blood, obesity and diarrhea last.
        /// <see cref="SicknessEffect.LostTooth"/> is handled by <see cref="ToothFallsOutAt"/> instead.
        /// </summary>
        public float[] EffectStart =
        {
            50f, // CrookedFace
            40f, // GreenFace
            5f,  // CoughCloud
            30f, // ShakyHands
            15f, // RedNose
            25f, // HoarseVoice
            0f,  // LostTooth (unused)
            20f, // Sweat
            70f, // BleedingEyes
            55f, // Obesity
            80f, // Diarrhea
        };

        public float[] EffectFull =
        {
            90f,  // CrookedFace
            85f,  // GreenFace
            60f,  // CoughCloud
            75f,  // ShakyHands
            55f,  // RedNose
            70f,  // HoarseVoice
            0f,   // LostTooth (unused)
            60f,  // Sweat
            100f, // BleedingEyes
            100f, // Obesity
            100f, // Diarrhea
        };
    }
}
