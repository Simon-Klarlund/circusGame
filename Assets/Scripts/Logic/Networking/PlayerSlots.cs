using System;

namespace CircusGame.Networking
{
    /// <summary>
    /// Server-side bookkeeping of which client sits in which player slot (0 = host). The slot decides the
    /// spawn point and the player colour, and the number of slots is the player cap.
    /// A slot is freed when its client leaves and is reused by the next client who joins.
    /// </summary>
    public sealed class PlayerSlots
    {
        readonly ulong[] m_ClientIds;
        readonly bool[] m_Taken;

        public PlayerSlots(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "There must be at least one slot.");
            }

            m_ClientIds = new ulong[capacity];
            m_Taken = new bool[capacity];
        }

        public int Capacity => m_Taken.Length;

        public int Count
        {
            get
            {
                var count = 0;
                foreach (var taken in m_Taken)
                {
                    if (taken)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsFull => Count >= Capacity;

        /// <summary>
        /// Gives the client the lowest free slot. A client that already has a slot keeps it.
        /// Returns false when every slot is taken.
        /// </summary>
        public bool TryAssign(ulong clientId, out int slot)
        {
            if (TryGetSlot(clientId, out slot))
            {
                return true;
            }

            for (var i = 0; i < m_Taken.Length; i++)
            {
                if (!m_Taken[i])
                {
                    m_Taken[i] = true;
                    m_ClientIds[i] = clientId;
                    slot = i;
                    return true;
                }
            }

            slot = -1;
            return false;
        }

        public bool TryGetSlot(ulong clientId, out int slot)
        {
            for (var i = 0; i < m_Taken.Length; i++)
            {
                if (m_Taken[i] && m_ClientIds[i] == clientId)
                {
                    slot = i;
                    return true;
                }
            }

            slot = -1;
            return false;
        }

        /// <summary>Frees the client's slot. Returns false if the client had none.</summary>
        public bool Release(ulong clientId)
        {
            if (!TryGetSlot(clientId, out var slot))
            {
                return false;
            }

            m_Taken[slot] = false;
            m_ClientIds[slot] = 0;
            return true;
        }

        public void Clear()
        {
            Array.Clear(m_Taken, 0, m_Taken.Length);
            Array.Clear(m_ClientIds, 0, m_ClientIds.Length);
        }
    }
}
