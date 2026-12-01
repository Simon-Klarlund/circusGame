using System;
using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// What each town's audience remembers of the crew's shows (#105, TA-2 to TA-5), on the server. While a show runs,
    /// <see cref="Multiplier"/> says how much a trick is worth in this town (its taste, how bored it is of the trick
    /// from the last shows, and a bonus for something new), and <see cref="Record"/> notes what was shown. When the
    /// show ends, <see cref="EndShow"/> commits it to the town's memory. The multiplier goes into
    /// <see cref="HypeModel.ApplyTrick"/> on top of the in-show repeat rule.
    /// </summary>
    public sealed class AudienceMemory
    {
        readonly AudienceTuning m_Tuning;
        readonly Dictionary<string, List<Dictionary<TrickType, int>>> m_Towns =
            new Dictionary<string, List<Dictionary<TrickType, int>>>();
        readonly Dictionary<TrickType, int> m_Current = new Dictionary<TrickType, int>();
        string m_ShowTown;

        public AudienceMemory(AudienceTuning tuning = null)
        {
            m_Tuning = tuning ?? new AudienceTuning();
        }

        public AudienceTuning Tuning => m_Tuning;

        /// <summary>True between <see cref="BeginShow"/> and <see cref="EndShow"/>.</summary>
        public bool InShow => m_ShowTown != null;

        /// <summary>The town of the running show, or null.</summary>
        public string ShowTown => m_ShowTown;

        /// <summary>Starts recording a show in a town. A show that was never ended is dropped.</summary>
        public void BeginShow(string townId)
        {
            m_Current.Clear();
            m_ShowTown = townId ?? string.Empty;
        }

        /// <summary>How many times the town saw <paramref name="trick"/> in its remembered shows (not counting this one).</summary>
        public int TimesSeen(string townId, TrickType trick)
        {
            if (townId == null || !m_Towns.TryGetValue(townId, out var shows))
            {
                return 0;
            }

            var total = 0;
            foreach (var show in shows)
            {
                if (show.TryGetValue(trick, out var count))
                {
                    total += count;
                }
            }

            return total;
        }

        /// <summary>True when the town has seen the trick in any remembered show.</summary>
        bool EverSeen(string townId, TrickType trick) => TimesSeen(townId, trick) > 0;

        /// <summary>How bored the town is of a trick from its last shows: 1 = fresh, down to the minimum.</summary>
        public float BoredMultiplier(string townId, TrickType trick)
        {
            if (TrickFamilies.IsFixedStep(trick))
            {
                return 1f;
            }

            var seen = TimesSeen(townId, trick);
            var value = (float)Math.Pow(m_Tuning.BoredFactorPerSighting, seen);
            return Math.Max(m_Tuning.MinBoredMultiplier, value);
        }

        /// <summary>
        /// What a trick is worth in the running show's town right now: taste × boredom × novelty (the first time in a
        /// show that the town has never seen it). 1 outside a show.
        /// </summary>
        public float Multiplier(TrickType trick)
        {
            if (m_ShowTown == null)
            {
                return 1f;
            }

            var factor = TownTaste.For(m_ShowTown).Multiplier(trick, m_Tuning) * BoredMultiplier(m_ShowTown, trick);
            if (!TrickFamilies.IsFixedStep(trick) && !EverSeen(m_ShowTown, trick) && !m_Current.ContainsKey(trick))
            {
                factor *= m_Tuning.NoveltyMultiplier;
            }

            return factor;
        }

        /// <summary>Notes that a trick was shown in the running show. Does nothing outside a show.</summary>
        public void Record(TrickType trick)
        {
            if (m_ShowTown == null)
            {
                return;
            }

            m_Current.TryGetValue(trick, out var count);
            m_Current[trick] = count + 1;
        }

        /// <summary>
        /// Ends the running show and returns the Danish note for the result board (TA-5), built before the show is
        /// remembered: the town's taste, the trick it was most tired of, and how many new tricks it saw. Empty when no
        /// show runs.
        /// </summary>
        public string EndShow()
        {
            if (m_ShowTown == null)
            {
                return string.Empty;
            }

            var town = m_ShowTown;
            var note = AudienceTexts.ResultNote(town, m_Current, this);

            if (!m_Towns.TryGetValue(town, out var shows))
            {
                shows = new List<Dictionary<TrickType, int>>();
                m_Towns[town] = shows;
            }

            shows.Add(new Dictionary<TrickType, int>(m_Current));
            var keep = Math.Max(0, m_Tuning.RememberedShows);
            while (shows.Count > keep)
            {
                shows.RemoveAt(0);
            }

            m_Current.Clear();
            m_ShowTown = null;
            return note;
        }

        /// <summary>Drops the running show without remembering it (a show stopped before the results).</summary>
        public void CancelShow()
        {
            m_Current.Clear();
            m_ShowTown = null;
        }

        /// <summary>Tricks shown so far in the running show, with counts.</summary>
        public IReadOnlyDictionary<TrickType, int> CurrentShow => m_Current;
    }
}
