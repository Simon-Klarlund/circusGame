using System.Collections.Generic;

namespace CircusGame.DayNight
{
    /// <summary>
    /// Server-side list of which players are asleep. The night is skipped once every connected player
    /// sleeps (decision Q35: "man kan sove og skippe natten"; that everyone has to sleep is our co-op reading).
    /// Plain C# so the rule can be unit tested.
    /// </summary>
    public sealed class SleepRoster
    {
        readonly HashSet<ulong> m_Sleepers = new HashSet<ulong>();

        public int Count => m_Sleepers.Count;

        public bool IsAsleep(ulong clientId) => m_Sleepers.Contains(clientId);

        /// <summary>Marks the player asleep or awake. Returns true if that changed anything.</summary>
        public bool Set(ulong clientId, bool asleep) => asleep ? m_Sleepers.Add(clientId) : m_Sleepers.Remove(clientId);

        /// <summary>Forgets a player, for example when they leave. Returns true if they were asleep.</summary>
        public bool Remove(ulong clientId) => m_Sleepers.Remove(clientId);

        public void Clear() => m_Sleepers.Clear();

        /// <summary>
        /// True when there is at least one connected player and all of them are asleep.
        /// Sleepers who are no longer connected don't count.
        /// </summary>
        public bool EveryoneAsleep(IReadOnlyList<ulong> connectedClientIds)
        {
            if (connectedClientIds == null || connectedClientIds.Count == 0)
            {
                return false;
            }

            foreach (var clientId in connectedClientIds)
            {
                if (!m_Sleepers.Contains(clientId))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>How many of the connected players are asleep, for the HUD ("1/2 sover").</summary>
        public int CountAsleep(IReadOnlyList<ulong> connectedClientIds)
        {
            var count = 0;
            if (connectedClientIds == null)
            {
                return count;
            }

            foreach (var clientId in connectedClientIds)
            {
                if (m_Sleepers.Contains(clientId))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
