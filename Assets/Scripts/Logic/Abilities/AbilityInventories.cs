using System;
using System.Collections.Generic;

namespace CircusGame.Abilities
{
    /// <summary>
    /// Every connected player's <see cref="AbilityInventory"/>, by client id. This is the server's side of the ability
    /// system; <see cref="GrantAbility"/> is the one API other systems call to hand out abilities (#72).
    /// </summary>
    public sealed class AbilityInventories
    {
        readonly Dictionary<ulong, AbilityInventory> m_Inventories = new Dictionary<ulong, AbilityInventory>();
        readonly Random m_Random;

        public AbilityInventories(Random random = null)
        {
            m_Random = random ?? new Random();
        }

        /// <summary>Raised with the client id after that player's inventory changed.</summary>
        public event Action<ulong> Changed;

        /// <summary>The inventory of a client; created empty on first use.</summary>
        public AbilityInventory Get(ulong clientId)
        {
            if (!m_Inventories.TryGetValue(clientId, out var inventory))
            {
                inventory = new AbilityInventory();
                inventory.Changed += () => Changed?.Invoke(clientId);
                m_Inventories[clientId] = inventory;
            }

            return inventory;
        }

        public void Remove(ulong clientId) => m_Inventories.Remove(clientId);

        /// <summary>Gives a player a random ability whose rarity follows from the source (Q40).</summary>
        public AbilityGrantOutcome GrantAbility(ulong clientId, AbilitySource source)
        {
            var inventory = Get(clientId);
            var ability = AbilityCatalog.Pick(AbilitySourceRules.RarityFor(source), m_Random, inventory);
            if (ability == null)
            {
                return new AbilityGrantOutcome(null, AbilityAddResult.OfferBusy);
            }

            return new AbilityGrantOutcome(ability, inventory.Add(ability));
        }

        /// <summary>
        /// Gives a player one named ability, for example a town NPC's town-unique ability (#74). An unknown id gives
        /// nothing (<see cref="AbilityGrantOutcome.Granted"/> is false).
        /// </summary>
        public AbilityGrantOutcome GrantSpecific(ulong clientId, string abilityId)
        {
            if (!AbilityCatalog.TryGet(abilityId, out var ability))
            {
                return new AbilityGrantOutcome(null, AbilityAddResult.OfferBusy);
            }

            return new AbilityGrantOutcome(ability, Get(clientId).Add(ability));
        }

        /// <summary>True with the chance a drop-off sale grants a rare ability (EV-5).</summary>
        public bool RollDeliveryGrant() => m_Random.NextDouble() < AbilityTuning.DeliveryGrantChance;
    }
}
