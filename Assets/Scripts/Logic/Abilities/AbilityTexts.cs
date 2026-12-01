namespace CircusGame.Abilities
{
    /// <summary>
    /// English player lines of the ability system (CH-1): the grant notices and the town-unique abilities' text (#74).
    /// The older pool abilities still carry their Danish text in <see cref="AbilityCatalog"/>.
    /// </summary>
    public static class AbilityTexts
    {
        public const string BrailaCharmName = "Braila charm";
        public const string BrailaCharmDescription = "A wink, a compliment in Romanian and a story about the Danube. Customers pay a little more for a while.";
        public const string BrailaCharmUseText = "turns on the Braila charm!";

        /// <summary>English word for a rarity, lower case.</summary>
        public static string RarityWord(AbilityRarity rarity)
        {
            switch (rarity)
            {
                case AbilityRarity.Common:
                    return "common";
                case AbilityRarity.Rare:
                    return "rare";
                default:
                    return "legendary";
            }
        }

        /// <summary>The notice for a player who got an ability. <paramref name="full"/> when it waits as the pending offer (EV-2).</summary>
        public static string Granted(AbilityDefinition ability, bool full)
        {
            if (ability == null)
            {
                return string.Empty;
            }

            var kind = ability.IsTownUnique ? "town-unique" : RarityWord(ability.Rarity);
            return full
                ? $"New ability: {ability.Name} ({kind}). Your slots are full, so hold X and pick a slot to swap."
                : $"New ability: {ability.Name} ({kind})";
        }
    }
}
