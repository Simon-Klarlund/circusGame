using System;
using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// The audience's shared hype from 0 to 100 (docs/milestone-2.md, section 6). Plain C# with no Unity
    /// dependencies, so the rules are unit tested. The server owns the only instance.
    /// </summary>
    public sealed class HypeModel
    {
        readonly ShowTuning m_Tuning;
        readonly Dictionary<TrickType, int> m_TrickCounts = new Dictionary<TrickType, int>();
        float m_IdleSeconds;

        public HypeModel(ShowTuning tuning)
        {
            m_Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Reset();
        }

        public float Hype { get; private set; }

        public int FailCount { get; private set; }

        /// <summary>The trick that gave the most hype in one go ("Aftenens trick"), or null.</summary>
        public TrickType? BestTrick { get; private set; }

        public float BestTrickHype { get; private set; }

        /// <summary>The first big fail of the show ("Aftenens fail"), or null.</summary>
        public FailType? FirstFail { get; private set; }

        /// <summary>Hype actually added by tricks (after the 0..100 clamp). For the result board's breakdown.</summary>
        public float FromTricks { get; private set; }

        /// <summary>The part of <see cref="FromTricks"/> that came from cigarette tricks (#43), for the result board.</summary>
        public float FromCigaretteTricks { get; private set; }

        /// <summary>Net hype from fails: the first fail's bonus minus later penalties.</summary>
        public float FromFails { get; private set; }

        /// <summary>Hype lost while nothing happened (negative or zero).</summary>
        public float FromIdle { get; private set; }

        /// <summary>Net hype from danger, smoke in the hall and the judges' claps and boos.</summary>
        public float FromOther { get; private set; }

        public CrowdMood Mood => MoodFor(Hype);

        public void Reset()
        {
            Hype = m_Tuning.StartHype;
            FailCount = 0;
            BestTrick = null;
            BestTrickHype = 0f;
            FirstFail = null;
            FromTricks = 0f;
            FromCigaretteTricks = 0f;
            FromFails = 0f;
            FromIdle = 0f;
            FromOther = 0f;
            m_IdleSeconds = 0f;
            m_TrickCounts.Clear();
        }

        /// <summary>Timing multiplier for a trick: perfect near the cymbal, normal in its beat, reduced outside it.</summary>
        public float TimingMultiplier(float secondsFromCymbal, bool countsInBeat)
        {
            if (countsInBeat && Math.Abs(secondsFromCymbal) <= m_Tuning.PerfectWindowSeconds)
            {
                return m_Tuning.PerfectMultiplier;
            }

            return countsInBeat ? m_Tuning.InBeatMultiplier : m_Tuning.OffBeatMultiplier;
        }

        /// <summary>Applies a trick and returns the hype it gave.</summary>
        public float ApplyTrick(TrickType trick, float timingMultiplier = 1f, float extraMultiplier = 1f)
        {
            var variation = 1f;
            if (!ShowTuning.IsContinuous(trick))
            {
                m_TrickCounts.TryGetValue(trick, out var count);
                variation = (float)Math.Pow(m_Tuning.RepeatFactor, count);
                m_TrickCounts[trick] = count + 1;
            }

            var gain = m_Tuning.BasePoints(trick) * timingMultiplier * variation * extraMultiplier * m_Tuning.TrickScale;
            var applied = Add(gain);
            FromTricks += applied;
            if (CigaretteTrickTuning.IsCigaretteTrick(trick))
            {
                FromCigaretteTricks += applied;
            }

            m_IdleSeconds = 0f;

            if (!ShowTuning.IsContinuous(trick) && applied > BestTrickHype)
            {
                BestTrickHype = applied;
                BestTrick = trick;
            }

            return applied;
        }

        /// <summary>The first fail makes the audience laugh (hype up); every later fail costs hype.</summary>
        public float ApplyFail(FailType fail)
        {
            m_IdleSeconds = 0f;
            FailCount++;

            float applied;
            if (FailCount == 1)
            {
                FirstFail = fail;
                applied = Add(m_Tuning.FirstFailBonus);
            }
            else
            {
                applied = Add(-m_Tuning.LaterFailPenalty);
            }

            FromFails += applied;
            return applied;
        }

        /// <summary>
        /// Smoke in the hall from a smoke ring. <paramref name="extraHype"/> is the pack's bonus on top (the blend and
        /// top quality, see <see cref="StageBlendModifiers.RingBonusHype"/>).
        /// </summary>
        public float ApplySmokeInHall(float extraHype = 0f) => AddOther(m_Tuning.SmokeInHallBonus + extraHype);

        /// <summary>
        /// Hype from outside the act's own rules, such as the audience groaning at a performer wrecked by a bad batch
        /// (K6). Negative takes hype away. Counted with the other hype on the result board.
        /// </summary>
        public float ApplyBonus(float amount) => AddOther(amount);

        /// <summary>A disturbance in the hall (a noticed pickpocket, #51) costs a little hype.</summary>
        public float ApplyDisturbance(float amount) => AddOther(-Math.Abs(amount));

        /// <summary>A judge's clap (+1) or boo (−1). Cooldowns are handled by the caller.</summary>
        public float ApplyJudgeReaction(bool positive) => AddOther(positive ? m_Tuning.JudgeReactionHype : -m_Tuning.JudgeReactionHype);

        /// <summary>Advances time: danger raises hype, and nothing happening for a while lowers it.</summary>
        public void Tick(float deltaSeconds, bool inDanger)
        {
            if (deltaSeconds <= 0f)
            {
                return;
            }

            if (inDanger)
            {
                AddOther(m_Tuning.DangerPerSecond * deltaSeconds);
                m_IdleSeconds = 0f;
                return;
            }

            var before = m_IdleSeconds;
            m_IdleSeconds += deltaSeconds;
            var idleOver = m_IdleSeconds - Math.Max(before, m_Tuning.IdleGraceSeconds);
            if (idleOver > 0f)
            {
                FromIdle += Add(-m_Tuning.IdlePerSecond * idleOver);
            }
        }

        public static CrowdMood MoodFor(float hype)
        {
            if (hype >= 85f) return CrowdMood.Ovation;
            if (hype >= 67f) return CrowdMood.Cheer;
            if (hype >= 40f) return CrowdMood.Applause;
            if (hype >= 20f) return CrowdMood.Murmur;
            return CrowdMood.Hostile;
        }

        float AddOther(float amount)
        {
            var applied = Add(amount);
            FromOther += applied;
            return applied;
        }

        float Add(float amount)
        {
            // A NaN would stick in Hype for the rest of the show (every comparison with it is false), so it counts as nothing.
            if (float.IsNaN(amount))
            {
                return 0f;
            }

            var before = Hype;
            Hype = Math.Max(0f, Math.Min(m_Tuning.MaxHype, Hype + amount));
            return Hype - before;
        }
    }
}
