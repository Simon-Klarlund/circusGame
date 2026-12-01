using System.Collections.Generic;

namespace CircusGame.Pickpocket
{
    /// <summary>
    /// The server's book of today's pickpocketing: tries per player and which audience members are already robbed.
    /// Everything resets when the day number changes. One try per call to <see cref="Resolve"/>; the caller has already
    /// checked reach, role and time of day.
    /// </summary>
    public sealed class PickpocketLedger
    {
        readonly Dictionary<ulong, int> m_Tries = new Dictionary<ulong, int>();
        readonly HashSet<int> m_RobbedSeats = new HashSet<int>();
        int m_Day = -1;

        /// <summary>Tries the player has made on <paramref name="day"/>.</summary>
        public int TriesToday(ulong clientId, int day)
        {
            Roll(day);
            return m_Tries.TryGetValue(clientId, out var tries) ? tries : 0;
        }

        /// <summary>True when someone already got this audience member's wallet today.</summary>
        public bool IsRobbed(int seat, int day)
        {
            Roll(day);
            return m_RobbedSeats.Contains(seat);
        }

        /// <summary>
        /// Settles one try. <paramref name="noticeRoll"/> and <paramref name="lootRoll"/> are random numbers in [0, 1).
        /// A blocked try (cap or robbed seat) costs nothing. A noticed try counts as a try but the seat stays full; a
        /// successful one empties it.
        /// </summary>
        public PickpocketOutcome Resolve(ulong clientId, int seat, int day, bool looking, double noticeRoll, double lootRoll)
        {
            var tries = TriesToday(clientId, day);
            if (tries >= PickpocketTuning.MaxTriesPerDay)
            {
                return new PickpocketOutcome(PickpocketResult.DailyCap, 0);
            }

            if (m_RobbedSeats.Contains(seat))
            {
                return new PickpocketOutcome(PickpocketResult.AlreadyRobbed, 0);
            }

            m_Tries[clientId] = tries + 1;
            if (noticeRoll < PickpocketRules.NoticeChance(tries, looking))
            {
                return new PickpocketOutcome(PickpocketResult.Noticed, 0);
            }

            m_RobbedSeats.Add(seat);
            return new PickpocketOutcome(PickpocketResult.Stolen, PickpocketRules.LootFor(lootRoll));
        }

        /// <summary>Forgets everything, for a new session.</summary>
        public void Clear()
        {
            m_Tries.Clear();
            m_RobbedSeats.Clear();
            m_Day = -1;
        }

        void Roll(int day)
        {
            if (day == m_Day)
            {
                return;
            }

            m_Day = day;
            m_Tries.Clear();
            m_RobbedSeats.Clear();
        }
    }
}
