using System;
using System.Collections.Generic;
using CircusGame.DayNight;

namespace CircusGame.Police
{
    /// <summary>
    /// Who sits in the cell (#53) and on which day each prisoner is released at noon (M4-9). The server owns the real
    /// roster; clients keep a mirror loaded from the server's message. Plain C#, unit tested.
    /// </summary>
    public sealed class JailRoster
    {
        readonly Dictionary<ulong, int> m_ReleaseDay = new Dictionary<ulong, int>();
        readonly List<ulong> m_Due = new List<ulong>();

        public int Count => m_ReleaseDay.Count;

        public IEnumerable<KeyValuePair<ulong, int>> Prisoners => m_ReleaseDay;

        /// <summary>Raised after the roster changed.</summary>
        public event Action Changed;

        public bool IsJailed(ulong clientId) => m_ReleaseDay.ContainsKey(clientId);

        /// <summary>The day whose noon frees the prisoner, or 0 if not jailed.</summary>
        public int ReleaseDay(ulong clientId) => m_ReleaseDay.TryGetValue(clientId, out var day) ? day : 0;

        /// <summary>Puts a player in the cell until noon of the right day. False if already jailed.</summary>
        public bool Jail(ulong clientId, DayNightState now)
        {
            if (m_ReleaseDay.ContainsKey(clientId))
            {
                return false;
            }

            m_ReleaseDay[clientId] = PoliceRules.ReleaseDay(now);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Lets a player out (bail, noon, or they left the session). False if they weren't jailed.</summary>
        public bool Release(ulong clientId)
        {
            if (!m_ReleaseDay.Remove(clientId))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Releases everyone whose noon has come and returns who was released.</summary>
        public IReadOnlyList<ulong> ReleaseDue(DayNightState now)
        {
            m_Due.Clear();
            foreach (var pair in m_ReleaseDay)
            {
                if (PoliceRules.IsReleaseDue(now, pair.Value))
                {
                    m_Due.Add(pair.Key);
                }
            }

            foreach (var id in m_Due)
            {
                m_ReleaseDay.Remove(id);
            }

            if (m_Due.Count > 0)
            {
                Changed?.Invoke();
            }

            return m_Due;
        }

        /// <summary>Replaces the roster with what the server sent. Clients only.</summary>
        public void Load(IEnumerable<KeyValuePair<ulong, int>> prisoners)
        {
            m_ReleaseDay.Clear();
            foreach (var pair in prisoners)
            {
                m_ReleaseDay[pair.Key] = pair.Value;
            }

            Changed?.Invoke();
        }

        public void Clear()
        {
            if (m_ReleaseDay.Count == 0)
            {
                return;
            }

            m_ReleaseDay.Clear();
            Changed?.Invoke();
        }
    }
}
