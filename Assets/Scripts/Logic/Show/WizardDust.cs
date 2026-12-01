using System;

namespace CircusGame.Show
{
    /// <summary>
    /// The wizard-dust rules (Q33, TS-1 to TS-6): rolling which effect a cigarette gives, how long it lasts and how far
    /// the melting face has sagged. Engine-free so it is unit tested; the host calls <see cref="Roll"/> and the show
    /// replicates the result.
    /// </summary>
    public sealed class WizardDust
    {
        static readonly WizardEffect[] s_All =
        {
            WizardEffect.MegaJump, WizardEffect.MeltingFace, WizardEffect.Bear, WizardEffect.Paranoia
        };

        public WizardDust(WizardDustTuning tuning = null)
        {
            Tuning = tuning ?? new WizardDustTuning();
        }

        public WizardDustTuning Tuning { get; }

        /// <summary>
        /// Picks an effect by weight. <paramref name="unit"/> is a random number from 0 up to (not including) 1; the
        /// caller supplies it so tests can steer the roll. If every weight is 0 the dust gives <see cref="WizardEffect.MegaJump"/>.
        /// </summary>
        public WizardEffect Roll(double unit)
        {
            var total = 0f;
            foreach (var effect in s_All)
            {
                total += Tuning.Weight(effect);
            }

            if (total <= 0f)
            {
                return WizardEffect.MegaJump;
            }

            var target = Math.Max(0d, Math.Min(0.999999d, unit)) * total;
            foreach (var effect in s_All)
            {
                target -= Tuning.Weight(effect);
                if (target < 0d)
                {
                    return effect;
                }
            }

            return WizardEffect.MegaJump;
        }

        /// <summary>How long the effect lasts, in seconds.</summary>
        public float Duration(WizardEffect effect) => Math.Max(0f, Tuning.Seconds(effect));

        /// <summary>True while an effect that began at <paramref name="startedAt"/> still runs at <paramref name="now"/>.</summary>
        public bool IsActive(WizardEffect effect, double startedAt, double now) =>
            effect != WizardEffect.None && now - startedAt < Duration(effect);

        /// <summary>How far the face has sagged, 0 to 1: eases in at the start and runs off again at the end.</summary>
        public float MeltAmount(double startedAt, double now)
        {
            var elapsed = now - startedAt;
            var left = Duration(WizardEffect.MeltingFace) - elapsed;
            if (elapsed < 0d || left <= 0d)
            {
                return 0f;
            }

            var inFactor = Tuning.MeltInSeconds <= 0f ? 1d : Math.Min(1d, elapsed / Tuning.MeltInSeconds);
            var outFactor = Tuning.MeltOutSeconds <= 0f ? 1d : Math.Min(1d, left / Tuning.MeltOutSeconds);
            return (float)Math.Min(inFactor, outFactor);
        }

        /// <summary>The seconds to wait for the next whisper or siren, picked from a range with a 0 to 1 random number.</summary>
        public static float NextDelay(float minSeconds, float maxSeconds, double unit)
        {
            var low = Math.Min(minSeconds, maxSeconds);
            var high = Math.Max(minSeconds, maxSeconds);
            return (float)(low + (high - low) * Math.Max(0d, Math.Min(1d, unit)));
        }
    }
}
