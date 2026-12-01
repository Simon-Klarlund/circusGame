using System;

namespace CircusGame.Abilities
{
    /// <summary>One ability: id, Danish name and description, rarity, cooldown and the effect other systems can read.</summary>
    public sealed class AbilityDefinition
    {
        public AbilityDefinition(string id, string name, string description, AbilityRarity rarity, float cooldownSeconds,
            AbilityEffectKind effect = AbilityEffectKind.None, float magnitude = 0f, float durationSeconds = 0f, string useText = null)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Evnen skal have et id.", nameof(id));
            }

            if (cooldownSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cooldownSeconds), cooldownSeconds, "Nedkølingen kan ikke være negativ.");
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
        }

        public string Id { get; }

        /// <summary>Danish name shown to players.</summary>
        public string Name { get; }

        /// <summary>One short Danish sentence.</summary>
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

        /// <summary>Danish text shown when it is used, starting with a verb. The player's name is put in front by the caller.</summary>
        public string UseText { get; }

        /// <summary>Danish word for a rarity.</summary>
        public static string RarityName(AbilityRarity rarity)
        {
            switch (rarity)
            {
                case AbilityRarity.Common:
                    return "Almindelig";
                case AbilityRarity.Rare:
                    return "Sjælden";
                default:
                    return "Legendarisk";
            }
        }
    }
}
