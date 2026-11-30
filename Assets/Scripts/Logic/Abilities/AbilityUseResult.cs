namespace CircusGame.Abilities
{
    /// <summary>What happened when a player tried to use a slot.</summary>
    public enum AbilityUseResult
    {
        Used = 0,
        EmptySlot = 1,
        OnCooldown = 2,
    }
}
