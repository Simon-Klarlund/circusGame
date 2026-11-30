using System;
using System.Collections.Generic;

namespace CircusGame.Economy
{
    /// <summary>
    /// What the crew has bought, as a count per item id. The whole crew shares it, like the wallet that paid.
    /// The server owns the real one; clients keep a copy that the server overwrites.
    /// </summary>
    public sealed class CrewItems
    {
        readonly Dictionary<string, int> m_Counts = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Raised after every change.</summary>
        public event Action Changed;

        public IReadOnlyDictionary<string, int> Counts => m_Counts;

        public int Count(string itemId) => itemId != null && m_Counts.TryGetValue(itemId, out var count) ? count : 0;

        public bool Owns(string itemId) => Count(itemId) > 0;

        public void Add(string itemId, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                throw new ArgumentException("Varen skal have et id.", nameof(itemId));
            }

            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Antallet skal være mindst 1.");
            }

            m_Counts[itemId] = checked(Count(itemId) + amount);
            Changed?.Invoke();
        }

        /// <summary>Uses up one of a consumable. Returns false if the crew has none.</summary>
        public bool TryUse(string itemId)
        {
            var count = Count(itemId);
            if (count < 1)
            {
                return false;
            }

            if (count == 1)
            {
                m_Counts.Remove(itemId);
            }
            else
            {
                m_Counts[itemId] = count - 1;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Replaces everything with the given counts (a client copying the server). Ignores counts below 1.</summary>
        public void ReplaceAll(IEnumerable<KeyValuePair<string, int>> counts)
        {
            m_Counts.Clear();
            if (counts != null)
            {
                foreach (var pair in counts)
                {
                    if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                    {
                        m_Counts[pair.Key] = pair.Value;
                    }
                }
            }

            Changed?.Invoke();
        }
    }
}
