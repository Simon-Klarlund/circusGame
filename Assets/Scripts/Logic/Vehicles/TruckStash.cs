using System;
using System.Collections.Generic;
using CircusGame.Night;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// The hidden crate on the truck's bed (#77): packs of cigarettes ride here on the way to the drop-off points, out of
    /// the police bear's sight. "The first truck doesn't hold much" (Q28): it starts at 6 packs and can be upgraded once
    /// to 10 in the phone shop (M4-11). Plain C#; the server owns the real one on <see cref="TruckController"/>.
    /// </summary>
    public sealed class TruckStash
    {
        /// <summary>Packs the first truck's crate holds (milestone 3 spec, section 7; M4-11).</summary>
        public const int DefaultCapacity = 6;

        /// <summary>Packs after the "Bigger hidden crate" upgrade (M4-11).</summary>
        public const int DefaultUpgradedCapacity = 10;

        readonly List<NightItem> m_Packs = new List<NightItem>();
        int m_BaseCapacity;
        int m_UpgradedCapacity;
        bool m_Upgraded;

        public TruckStash(int capacity = DefaultCapacity, int upgradedCapacity = DefaultUpgradedCapacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The crate must hold at least one pack.");
            }

            m_BaseCapacity = capacity;
            m_UpgradedCapacity = Math.Max(capacity, upgradedCapacity);
        }

        /// <summary>Raised after every change.</summary>
        public event Action Changed;

        public int Capacity => m_Upgraded ? m_UpgradedCapacity : m_BaseCapacity;

        public int Count => m_Packs.Count;

        public bool IsFull => m_Packs.Count >= Capacity;

        /// <summary>True once the "Bigger hidden crate" upgrade has been bought.</summary>
        public bool IsUpgraded => m_Upgraded;

        /// <summary>The packs in the crate, oldest first.</summary>
        public IReadOnlyList<NightItem> Packs => m_Packs;

        /// <summary>Only whole packs go in, and only while there is room.</summary>
        public bool TryAdd(NightItem pack)
        {
            if (pack.Kind != NightItemKind.Pack || IsFull)
            {
                return false;
            }

            m_Packs.Add(pack);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes the newest pack, the one on top.</summary>
        public bool TryTakeLast(out NightItem pack) => TryTakeAt(m_Packs.Count - 1, out pack);

        /// <summary>Takes the newest pack that matches, for example the blend a customer asked for.</summary>
        public bool TryTake(Predicate<NightItem> match, out NightItem pack)
        {
            if (match == null)
            {
                throw new ArgumentNullException(nameof(match));
            }

            for (var i = m_Packs.Count - 1; i >= 0; i--)
            {
                if (match(m_Packs[i]))
                {
                    return TryTakeAt(i, out pack);
                }
            }

            pack = NightItem.Empty;
            return false;
        }

        public bool TryTakeAt(int index, out NightItem pack)
        {
            if (index < 0 || index >= m_Packs.Count)
            {
                pack = NightItem.Empty;
                return false;
            }

            pack = m_Packs[index];
            m_Packs.RemoveAt(index);
            Changed?.Invoke();
            return true;
        }

        /// <summary>The one-time upgrade from the phone shop. False if it was already bought.</summary>
        public bool TryUpgrade()
        {
            if (m_Upgraded)
            {
                return false;
            }

            m_Upgraded = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// New sizes for a bigger truck (#76). The shop upgrade carries over: an upgraded crate gets the new upgraded
        /// size. Packs already inside stay, even if the crate is now smaller than what it holds.
        /// </summary>
        public void SetCapacities(int capacity, int upgradedCapacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The crate must hold at least one pack.");
            }

            m_BaseCapacity = capacity;
            m_UpgradedCapacity = Math.Max(capacity, upgradedCapacity);
            Changed?.Invoke();
        }

        /// <summary>Empties the crate, for example when the bear confiscates it later on.</summary>
        public void Clear()
        {
            if (m_Packs.Count == 0)
            {
                return;
            }

            m_Packs.Clear();
            Changed?.Invoke();
        }
    }
}
