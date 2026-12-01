using System;
using System.Collections.Generic;

namespace CircusGame.Lobby
{
    /// <summary>
    /// The pre-game lobby (CH-2): who is in, who has pressed Ready, and whether the host has pressed Play. Plain C#.
    /// The server owns the real one; clients keep a copy that the server's state message overwrites through
    /// <see cref="SetState"/>. Once started it stays started for the rest of the session, so a friend who joins
    /// later goes straight into the game.
    /// </summary>
    public sealed class LobbyRoster
    {
        readonly List<ulong> m_Players = new List<ulong>();
        readonly HashSet<ulong> m_Ready = new HashSet<ulong>();

        /// <summary>True once the host pressed Play.</summary>
        public bool Started { get; private set; }

        /// <summary>The client ids in the lobby, in the order they joined (the host first).</summary>
        public IReadOnlyList<ulong> Players => m_Players;

        public int ReadyCount
        {
            get
            {
                var count = 0;
                foreach (var id in m_Players)
                {
                    if (m_Ready.Contains(id))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>True when every player who is not the host has pressed Ready (always true when alone).</summary>
        public bool EveryoneReady(ulong hostId)
        {
            foreach (var id in m_Players)
            {
                if (id != hostId && !m_Ready.Contains(id))
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsReady(ulong clientId) => m_Ready.Contains(clientId);

        /// <summary>Adds a player. Returns true if they were not already in.</summary>
        public bool Add(ulong clientId)
        {
            if (m_Players.Contains(clientId))
            {
                return false;
            }

            m_Players.Add(clientId);
            return true;
        }

        /// <summary>Removes a player and their ready flag. Returns true if they were in.</summary>
        public bool Remove(ulong clientId)
        {
            m_Ready.Remove(clientId);
            return m_Players.Remove(clientId);
        }

        /// <summary>Sets a player's ready flag. Ignored after the start and for unknown players.</summary>
        public bool SetReady(ulong clientId, bool ready)
        {
            if (Started || !m_Players.Contains(clientId))
            {
                return false;
            }

            return ready ? m_Ready.Add(clientId) : m_Ready.Remove(clientId);
        }

        /// <summary>
        /// The host presses Play. The host may start without waiting for Ready (LB-T1): the button only warns.
        /// Returns false if the caller is not the host or the game already started.
        /// </summary>
        public bool TryStart(ulong callerId, ulong hostId)
        {
            if (Started || callerId != hostId)
            {
                return false;
            }

            Started = true;
            m_Ready.Clear();
            return true;
        }

        /// <summary>Back to an empty, not started lobby (a new session).</summary>
        public void Reset()
        {
            Started = false;
            m_Players.Clear();
            m_Ready.Clear();
        }

        /// <summary>Overwrites this copy with the server's state (clients only).</summary>
        public void SetState(bool started, IReadOnlyList<ulong> players, IReadOnlyCollection<ulong> ready)
        {
            if (players == null)
            {
                throw new ArgumentNullException(nameof(players));
            }

            Started = started;
            m_Players.Clear();
            m_Players.AddRange(players);
            m_Ready.Clear();
            if (ready != null)
            {
                foreach (var id in ready)
                {
                    if (m_Players.Contains(id))
                    {
                        m_Ready.Add(id);
                    }
                }
            }
        }
    }
}
