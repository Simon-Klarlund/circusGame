using System;

namespace CircusGame.Show
{
    /// <summary>
    /// Every number for the wizard-dust effects (Q33, TS-1 to TS-6): how likely each effect is, how long it lasts and
    /// how it feels. All values are guesses meant to be tuned after playtests.
    /// </summary>
    [Serializable]
    public sealed class WizardDustTuning
    {
        /// <summary>Relative chance of each effect when the dust is smoked (they don't have to add up to 1).</summary>
        public float MegaJumpWeight = 3f;
        public float MeltingFaceWeight = 2f;
        public float BearWeight = 2f;
        public float ParanoiaWeight = 2f;

        /// <summary>How long each effect lasts, in seconds from the first cigarette.</summary>
        public float MegaJumpSeconds = 90f;
        public float MeltingFaceSeconds = 75f;
        public float BearSeconds = 60f;
        public float ParanoiaSeconds = 75f;

        /// <summary>Bear: the body is this many times as big, and walking, running and climbing are this much slower.</summary>
        public float BearScale = 1.5f;
        public float BearMoveFactor = 0.7f;

        /// <summary>Paranoia: seconds between whispers and between fake sirens, each picked randomly between min and max.</summary>
        public float WhisperMinSeconds = 6f;
        public float WhisperMaxSeconds = 12f;
        public float SirenMinSeconds = 10f;
        public float SirenMaxSeconds = 20f;

        /// <summary>Seconds for the melting face to sag in fully, and to run off again at the end.</summary>
        public float MeltInSeconds = 4f;
        public float MeltOutSeconds = 3f;

        public float Weight(WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MegaJump: return Math.Max(0f, MegaJumpWeight);
                case WizardEffect.MeltingFace: return Math.Max(0f, MeltingFaceWeight);
                case WizardEffect.Bear: return Math.Max(0f, BearWeight);
                case WizardEffect.Paranoia: return Math.Max(0f, ParanoiaWeight);
                default: return 0f;
            }
        }

        public float Seconds(WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MegaJump: return MegaJumpSeconds;
                case WizardEffect.MeltingFace: return MeltingFaceSeconds;
                case WizardEffect.Bear: return BearSeconds;
                case WizardEffect.Paranoia: return ParanoiaSeconds;
                default: return 0f;
            }
        }
    }
}
