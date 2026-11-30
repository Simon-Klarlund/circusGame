namespace CircusGame.Abilities
{
    /// <summary>Which rarity each <see cref="AbilitySource"/> gives (Q40).</summary>
    public static class AbilitySourceRules
    {
        public static AbilityRarity RarityFor(AbilitySource source)
        {
            switch (source)
            {
                case AbilitySource.NpcTalk:
                    return AbilityRarity.Common;
                case AbilitySource.Delivery:
                    return AbilityRarity.Rare;
                default:
                    return AbilityRarity.Legendary;
            }
        }
    }
}
