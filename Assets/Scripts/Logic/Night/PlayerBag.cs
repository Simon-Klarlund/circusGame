using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    /// <summary>
    /// What one player carries (BAG-1): a row of hotbar slots, one of them selected. The selected slot is "the hands":
    /// every station, the truck crate and the show shelf only ever see that item, so the old one-item-in-hands rules
    /// still hold slot by slot. Owned by <see cref="BackRoomFactory"/> on the server and mirrored on clients.
    /// </summary>
    public sealed class PlayerBag
    {
        /// <summary>Number of hotbar slots (keys 1 to 6).</summary>
        public const int SlotCount = 6;

        readonly NightItem[] m_Slots = new NightItem[SlotCount];

        /// <summary>The slot in hand, 0 to <see cref="SlotCount"/> - 1.</summary>
        public int Selected { get; private set; }

        /// <summary>The item in the selected slot (may be empty).</summary>
        public NightItem Held
        {
            get => m_Slots[Selected];
            set => m_Slots[Selected] = value;
        }

        /// <summary>All slots in order.</summary>
        public IReadOnlyList<NightItem> Slots => m_Slots;

        /// <summary>True when no slot holds anything.</summary>
        public bool IsEmpty
        {
            get
            {
                foreach (var item in m_Slots)
                {
                    if (!item.IsEmpty)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Number of slots that hold something.</summary>
        public int Count
        {
            get
            {
                var count = 0;
                foreach (var item in m_Slots)
                {
                    if (!item.IsEmpty)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public NightItem Get(int slot) => IsValid(slot) ? m_Slots[slot] : NightItem.Empty;

        public void Set(int slot, NightItem item)
        {
            if (IsValid(slot))
            {
                m_Slots[slot] = item;
            }
        }

        /// <summary>Puts <paramref name="slot"/> in hand. Returns false for a slot outside the bar or the one already selected.</summary>
        public bool Select(int slot)
        {
            if (!IsValid(slot) || slot == Selected)
            {
                return false;
            }

            Selected = slot;
            return true;
        }

        /// <summary>The first empty slot, or -1 when the bag is full.</summary>
        public int FirstEmpty()
        {
            for (var i = 0; i < SlotCount; i++)
            {
                if (m_Slots[i].IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The first slot holding a <paramref name="kind"/>, or -1.</summary>
        public int IndexOf(NightItemKind kind)
        {
            for (var i = 0; i < SlotCount; i++)
            {
                if (m_Slots[i].Kind == kind && !m_Slots[i].IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Empties every slot and returns what was in them.</summary>
        public List<NightItem> TakeAll()
        {
            var items = new List<NightItem>();
            for (var i = 0; i < SlotCount; i++)
            {
                if (!m_Slots[i].IsEmpty)
                {
                    items.Add(m_Slots[i]);
                    m_Slots[i] = NightItem.Empty;
                }
            }

            return items;
        }

        /// <summary>Replaces the whole bag with a state received from the server.</summary>
        public void Load(int selected, IReadOnlyList<NightItem> slots)
        {
            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            for (var i = 0; i < SlotCount; i++)
            {
                m_Slots[i] = i < slots.Count ? slots[i] : NightItem.Empty;
            }

            Selected = IsValid(selected) ? selected : 0;
        }

        static bool IsValid(int slot) => slot >= 0 && slot < SlotCount;
    }
}
