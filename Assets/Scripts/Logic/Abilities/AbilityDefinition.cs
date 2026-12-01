using System;

namespace CircusGame.Abilities
{
    /// <summary>One ability: id, English name and description, rarity, cooldown and the effect other systems can read.</summary>
    public sealed class AbilityDefinition
    {
        public AbilityDefinition(string id, string name, string description, AbilityRarity rarity, float cooldownSeconds,
            AbilityEffectKind effect = AbilityEffectKind.None, float magnitude = 0f, float durationSeconds = 0f, string useText = null,
            string townId = null)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("An ability needs an id.", nameof(id));
            }

            if (cooldownSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cooldownSeconds), cooldownSeconds, "The cooldown cannot be negative.");
            }

            Id = id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Description = description ?? string.Empty;
            Rarity = rarity;
            CooldownSeconds = cooldownSeconds;
            Effect = effect;
            Magnitude = magnitude;
            DurationSeconds = durationSeconds;
            UseText = useText ?? name + "!";
            TownId = string.IsNullOrEmpty(townId) ? null : townId;
        }

        public string Id { get; }

        /// <summary>English name shown to players.</summary>
        public string Name { get; }

        /// <summary>One short English sentence.</summary>
        public string Description { get; }

        public AbilityRarity Rarity { get; }

        public float CooldownSeconds { get; }

        public AbilityEffectKind Effect { get; }

        /// <summary>Strength of <see cref="Effect"/>, meaning depends on the kind (see <see cref="AbilityEffectKind"/>).</summary>
        public float Magnitude { get; }

        /// <summary>How long <see cref="Effect"/> lasts in seconds; 0 for instant effects.</summary>
        public float DurationSeconds { get; }

        /// <summary>True for a prank (#73): it is aimed at another player and its effect runs on them.</summary>
        public bool IsPrank => PrankRules.IsPrank(Effect);

        /// <summary>English text shown when it is used, starting with a verb. The player's name is put in front by the caller.</summary>
        public string UseText { get; }

        /// <summary>
        /// The tour city id (<c>TourRoute.BrailaId</c>, ...) of a town-unique ability (#74), or null for an ability of the
        /// random pools. Only that town's NPC gives it, never a random draw (<see cref="AbilityCatalog.PoolOf"/>).
        /// </summary>
        public string TownId { get; }

        /// <summary>True for an ability that only one town's NPC gives (#74, NA-3).</summary>
        public bool IsTownUnique => TownId != null;

        /// <summary>English word for a rarity.</summary>
        public static string RarityName(AbilityRarity rarity)
        {
            switch (rarity)
            {
                case AbilityRarity.Common:
                    return "Common";
                case AbilityRarity.Rare:
                    return "Rare";
                default:
                    return "Legendary";
            }
        }
    }
}
