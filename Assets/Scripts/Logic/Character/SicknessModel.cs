using System;
using System.Collections.Generic;
using CircusGame.Show;

namespace CircusGame.Character
{
    /// <summary>
    /// Server-side rules for when smokers get the comic AD3 sicknesses (decisions SY-1 to SY-6).
    /// Each player has a <em>load</em> that every cigarette raises and that wears off slowly and overnight; effects
    /// fade in one after another as the load climbs (<see cref="SicknessTuning.EffectStart"/>). On top of that come
    /// short <em>flares</em>: a bad batch, chain smoking, coughing on stage, falling or being hit in the show.
    /// The result per player is a <see cref="SicknessState"/> that the host sends to everyone. The permanent nicotine stain on the fingers
    /// (GF-1..) is tracked beside the load and travels in the same state.
    /// Plain C# with no Unity, so it can be tested with dotnet. Times are seconds on any steady clock.
    /// </summary>
    public sealed class SicknessModel
    {
        sealed class Smoker
        {
            public float Load;
            public int ObesityLevel;
            public bool ToothLost;
            public float Stain;
            public readonly List<double> RecentCigarettes = new List<double>();
            public readonly int[] FlareLevel = new int[SicknessState.EffectCount];
            public readonly double[] FlareUntil = new double[SicknessState.EffectCount];
        }

        readonly SicknessTuning m_Tuning;
        readonly Dictionary<ulong, Smoker> m_Smokers = new Dictionary<ulong, Smoker>();
        double m_LastTick = double.NaN;

        public SicknessModel(SicknessTuning tuning = null)
        {
            m_Tuning = tuning ?? new SicknessTuning();
        }

        public SicknessTuning Tuning => m_Tuning;

        /// <summary>Players the model knows about (anyone who has smoked or had a mishap).</summary>
        public IEnumerable<ulong> Players => m_Smokers.Keys;

        /// <summary>
        /// How yellow the player's fingers are, from 0 to <see cref="NicotineStainTuning.MaxStain"/> (GF-1..).
        /// Unlike the load it hardly ever wears off.
        /// </summary>
        public float GetStain(ulong player) => m_Smokers.TryGetValue(player, out var smoker) ? smoker.Stain : 0f;

        /// <summary>How much the player has smoked lately, from 0 to <see cref="SicknessTuning.MaxLoad"/>.</summary>
        public float GetLoad(ulong player) => m_Smokers.TryGetValue(player, out var smoker) ? smoker.Load : 0f;

        /// <summary>
        /// A player smoked one cigarette of the given quality (0..100; the show's own pack counts as 50).
        /// A quality at or under <see cref="SicknessTuning.BadBatchQualityAtMost"/> is a bad batch.
        /// </summary>
        public void Smoke(ulong player, int quality, double now)
        {
            var smoker = Get(player);
            AddStain(smoker, quality);
            if (quality <= m_Tuning.BadBatchQualityAtMost)
            {
                AddLoad(smoker, m_Tuning.LoadPerBadBatch);

                // SY-3: a bad batch hits at once, whatever the load.
                Flare(smoker, SicknessEffect.Diarrhea, 15, now, 45.0);
                Flare(smoker, SicknessEffect.GreenFace, 15, now, 60.0);
                Flare(smoker, SicknessEffect.Sweat, 15, now, 60.0);
                Flare(smoker, SicknessEffect.BleedingEyes, 8, now, 20.0);
                Flare(smoker, SicknessEffect.CoughCloud, 12, now, 15.0);
            }
            else if (quality < m_Tuning.PoorQualityBelow)
            {
                AddLoad(smoker, m_Tuning.LoadPerPoorCigarette);
                Flare(smoker, SicknessEffect.CoughCloud, 10, now, 5.0);
            }
            else if (quality >= m_Tuning.TopQualityFrom)
            {
                AddLoad(smoker, m_Tuning.LoadPerTopCigarette);
            }
            else
            {
                AddLoad(smoker, m_Tuning.LoadPerCigarette);
            }

            var recent = smoker.RecentCigarettes;
            recent.Add(now);
            recent.RemoveAll(t => now - t > m_Tuning.ChainSmokeSeconds);
            if (recent.Count >= m_Tuning.ChainSmokeCount)
            {
                // SY-4: chain smoking.
                Flare(smoker, SicknessEffect.Sweat, 10, now, 20.0);
                Flare(smoker, SicknessEffect.GreenFace, 8, now, 20.0);
                Flare(smoker, SicknessEffect.CoughCloud, 12, now, 10.0);
            }

            UpdateSticky(smoker);
        }

        /// <summary>
        /// Something went wrong for the player in the show (SY-5). Mishaps don't add load; they give a short,
        /// matching flare, and a fall makes the eyes bleed if the player is already a heavy smoker.
        /// </summary>
        public void ShowMishap(ulong player, FailType fail, double now)
        {
            var smoker = Get(player);
            switch (fail)
            {
                case FailType.Coughed:
                    Flare(smoker, SicknessEffect.CoughCloud, 15, now, 6.0);
                    Flare(smoker, SicknessEffect.GreenFace, 5, now, 6.0);
                    break;
                case FailType.FellDown:
                case FailType.LadderFell:
                case FailType.LandedBadly:
                    Flare(smoker, SicknessEffect.CrookedFace, 15, now, 10.0);
                    Flare(smoker, SicknessEffect.Sweat, 10, now, 10.0);
                    if (smoker.Load >= m_Tuning.EffectStart[(int)SicknessEffect.GreenFace])
                    {
                        Flare(smoker, SicknessEffect.BleedingEyes, 10, now, 8.0);
                    }

                    break;
                case FailType.HitByProp:
                    Flare(smoker, SicknessEffect.RedNose, 15, now, 12.0);
                    break;
                default:
                    Flare(smoker, SicknessEffect.Sweat, 8, now, 6.0);
                    break;
            }
        }

        /// <summary>Wears the load off as time passes. Call regularly on the server.</summary>
        public void Tick(double now)
        {
            if (!double.IsNaN(m_LastTick) && now > m_LastTick)
            {
                var minutes = (float)((now - m_LastTick) / 60.0);
                var decay = minutes * m_Tuning.LoadDecayPerMinute;
                var stainFade = minutes * m_Tuning.Stain.FadePerMinute;
                foreach (var smoker in m_Smokers.Values)
                {
                    smoker.Load = Math.Max(0f, smoker.Load - decay);
                    smoker.Stain = Math.Max(0f, smoker.Stain - stainFade);
                }
            }

            m_LastTick = now;
        }

        /// <summary>The crew slept through to a new day (SY-2): load and obesity go down, flares end, the tooth stays out.</summary>
        public void NewDay()
        {
            foreach (var smoker in m_Smokers.Values)
            {
                smoker.Load *= m_Tuning.LoadKeptOverNight;
                smoker.Stain *= m_Tuning.Stain.KeptOverNight;
                smoker.ObesityLevel = (int)Math.Round(smoker.ObesityLevel * m_Tuning.ObesityKeptOverNight, MidpointRounding.AwayFromZero);
                smoker.RecentCigarettes.Clear();
                Array.Clear(smoker.FlareLevel, 0, smoker.FlareLevel.Length);
                Array.Clear(smoker.FlareUntil, 0, smoker.FlareUntil.Length);
                UpdateSticky(smoker);
            }
        }

        /// <summary>Forgets a player who left.</summary>
        public void Remove(ulong player) => m_Smokers.Remove(player);

        public void Clear()
        {
            m_Smokers.Clear();
            m_LastTick = double.NaN;
        }

        /// <summary>How sick the player looks right now: the load's effects with any running flares on top.</summary>
        public SicknessState GetState(ulong player, double now)
        {
            if (!m_Smokers.TryGetValue(player, out var smoker))
            {
                return SicknessState.Healthy;
            }

            var state = SicknessState.Healthy;
            for (var i = 0; i < SicknessState.EffectCount; i++)
            {
                var effect = (SicknessEffect)i;
                int level;
                switch (effect)
                {
                    case SicknessEffect.LostTooth:
                        level = smoker.ToothLost ? SicknessState.MaxLevel : 0;
                        break;
                    case SicknessEffect.Obesity:
                        level = Math.Max(smoker.ObesityLevel, LevelFromLoad(effect, smoker.Load));
                        break;
                    default:
                        level = LevelFromLoad(effect, smoker.Load);
                        break;
                }

                if (now < smoker.FlareUntil[i])
                {
                    level = Math.Max(level, smoker.FlareLevel[i]);
                }

                state = state.WithLevel(effect, level);
            }

            return state.WithStainLevel(m_Tuning.Stain.LevelFromStain(smoker.Stain));
        }

        /// <summary>The level (0..15) an effect has at a given load, before flares.</summary>
        public int LevelFromLoad(SicknessEffect effect, float load)
        {
            var start = m_Tuning.EffectStart[(int)effect];
            var full = m_Tuning.EffectFull[(int)effect];
            if (load <= start)
            {
                return 0;
            }

            if (full <= start || load >= full)
            {
                return SicknessState.MaxLevel;
            }

            // Round up, so an effect shows as soon as the load passes its start.
            return (int)Math.Ceiling((load - start) / (full - start) * SicknessState.MaxLevel);
        }

        Smoker Get(ulong player)
        {
            if (!m_Smokers.TryGetValue(player, out var smoker))
            {
                smoker = new Smoker();
                m_Smokers.Add(player, smoker);
            }

            return smoker;
        }

        void AddLoad(Smoker smoker, float amount)
        {
            smoker.Load = Math.Min(m_Tuning.MaxLoad, smoker.Load + amount);
        }

        void AddStain(Smoker smoker, int quality)
        {
            var stain = m_Tuning.Stain;
            var amount = quality >= m_Tuning.TopQualityFrom ? stain.StainPerTopCigarette : stain.StainPerCigarette;
            smoker.Stain = Math.Min(stain.MaxStain, smoker.Stain + amount);
        }

        void UpdateSticky(Smoker smoker)
        {
            smoker.ObesityLevel = Math.Max(smoker.ObesityLevel, LevelFromLoad(SicknessEffect.Obesity, smoker.Load));
            if (smoker.Load >= m_Tuning.ToothFallsOutAt)
            {
                smoker.ToothLost = true;
            }
        }

        static void Flare(Smoker smoker, SicknessEffect effect, int level, double now, double seconds)
        {
            var i = (int)effect;
            var until = now + seconds;
            if (now >= smoker.FlareUntil[i])
            {
                smoker.FlareLevel[i] = level;
                smoker.FlareUntil[i] = until;
                return;
            }

            smoker.FlareLevel[i] = Math.Max(smoker.FlareLevel[i], level);
            smoker.FlareUntil[i] = Math.Max(smoker.FlareUntil[i], until);
        }
    }
}
