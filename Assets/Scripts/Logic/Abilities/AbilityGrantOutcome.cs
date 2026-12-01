namespace CircusGame.Abilities
{
    /// <summary>The result of <see cref="AbilityInventories.GrantAbility"/>.</summary>
    public readonly struct AbilityGrantOutcome
    {
        public AbilityGrantOutcome(AbilityDefinition ability, AbilityAddResult result)
        {
            Ability = ability;
            Result = result;
        }

        /// <summary>What was picked from the pool; null only if the pool had nothing of that rarity.</summary>
        public AbilityDefinition Ability { get; }

        public AbilityAddResult Result { get; }

        /// <summary>True when the player got the ability or can still swap it in.</summary>
        public bool Granted => Ability != null && Result != AbilityAddResult.OfferBusy;
    }
}
