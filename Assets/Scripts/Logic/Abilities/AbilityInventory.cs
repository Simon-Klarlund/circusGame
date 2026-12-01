using System;

namespace CircusGame.Abilities
{
    /// <summary>
    /// One player's 12 ability slots (Q31). Adding goes into the first free slot; when full, the new ability waits as
    /// a pending offer and the player swaps it into a slot or declines (EV-2). Rarity rule (EV-3): an offer can only
    /// replace an ability of the same or a lower rarity, so a legendary is never lost by accident. Using a slot starts
    /// its cooldown. Time is passed in as seconds so the rules stay engine-free and testable. The server owns the real
    /// inventory; a client's copy is overwritten with <see cref="Load"/>.
    /// </summary>
    public sealed class AbilityInventory
    {
        readonly string[] m_Slots;
        readonly double[] m_ReadyAt;

        public AbilityInventory(int slotCount = AbilityTuning.SlotCount)
        {
            if (slotCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount), slotCount, "There must be at least one slot.");
            }

            m_Slots = new string[slotCount];
            m_ReadyAt = new double[slotCount];
        }

        public int SlotCount => m_Slots.Length;

        /// <summary>Raised after every change.</summary>
        public event Action Changed;

        /// <summary>The ability waiting for a slot because the inventory was full, or null.</summary>
        public AbilityDefinition Pending { get; private set; }

        public int Count
        {
            get
            {
                var count = 0;
                foreach (var slot in m_Slots)
                {
                    if (slot != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsFull => Count == m_Slots.Length;

        /// <summary>The ability in a slot, or null when the slot is empty or out of range.</summary>
        public AbilityDefinition Get(int slot)
        {
            if (slot < 0 || slot >= m_Slots.Length || m_Slots[slot] == null)
            {
                return null;
            }

            AbilityCatalog.TryGet(m_Slots[slot], out var ability);
            return ability;
        }

        public bool Owns(string id)
        {
            foreach (var slot in m_Slots)
            {
                if (slot != null && slot == id)
                {
                    return true;
                }
            }

            return false;
        }

        public AbilityAddResult Add(AbilityDefinition ability)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            for (var i = 0; i < m_Slots.Length; i++)
            {
                if (m_Slots[i] == null)
                {
                    m_Slots[i] = ability.Id;
                    m_ReadyAt[i] = 0;
                    Changed?.Invoke();
                    return AbilityAddResult.Added;
                }
            }

            if (Pending != null)
            {
                return AbilityAddResult.OfferBusy;
            }

            Pending = ability;
            Changed?.Invoke();
            return AbilityAddResult.Full;
        }

        /// <summary>True when <paramref name="incoming"/> may take the place of what is in a slot (same or lower rarity).</summary>
        public bool CanReplace(int slot, AbilityDefinition incoming)
        {
            var current = Get(slot);
            return current != null && incoming != null && current.Rarity <= incoming.Rarity;
        }

        /// <summary>Swaps the pending offer into a slot. False if nothing is pending or the rarity rule forbids it.</summary>
        public bool ResolvePending(int slot)
        {
            if (Pending == null || !CanReplace(slot, Pending))
            {
                return false;
            }

            m_Slots[slot] = Pending.Id;
            m_ReadyAt[slot] = 0;
            Pending = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Throws the pending offer away. False if nothing was pending.</summary>
        public bool DeclinePending()
        {
            if (Pending == null)
            {
                return false;
            }

            Pending = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Seconds until a slot can be used again; 0 when ready or empty.</summary>
        public float CooldownLeft(int slot, double now)
        {
            if (slot < 0 || slot >= m_Slots.Length || m_Slots[slot] == null)
            {
                return 0f;
            }

            return (float)Math.Max(0.0, m_ReadyAt[slot] - now);
        }

        /// <summary>Uses a slot: starts its cooldown. The effect itself is applied by the caller.</summary>
        public AbilityUseResult Use(int slot, double now, out AbilityDefinition ability)
        {
            ability = Get(slot);
            if (ability == null)
            {
                return AbilityUseResult.EmptySlot;
            }

            if (CooldownLeft(slot, now) > 0f)
            {
                return AbilityUseResult.OnCooldown;
            }

            m_ReadyAt[slot] = now + ability.CooldownSeconds;
            Changed?.Invoke();
            return AbilityUseResult.Used;
        }

        /// <summary>Overwrites this inventory with what the server sent (a client's copy). Unknown ids become empty slots.</summary>
        public void Load(string[] ids, float[] cooldownLeft, string pendingId, double now)
        {
            for (var i = 0; i < m_Slots.Length; i++)
            {
                var id = ids != null && i < ids.Length ? ids[i] : null;
                m_Slots[i] = id != null && AbilityCatalog.IndexOf(id) >= 0 ? id : null;
                var left = cooldownLeft != null && i < cooldownLeft.Length ? Math.Max(0f, cooldownLeft[i]) : 0f;
                m_ReadyAt[i] = now + left;
            }

            AbilityDefinition pending = null;
            if (pendingId != null)
            {
                AbilityCatalog.TryGet(pendingId, out pending);
            }

            Pending = pending;
            Changed?.Invoke();
        }
    }
}
