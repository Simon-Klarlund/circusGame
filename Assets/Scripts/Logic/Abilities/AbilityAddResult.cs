namespace CircusGame.Abilities
{
    /// <summary>What happened when an ability was added to an inventory.</summary>
    public enum AbilityAddResult
    {
        /// <summary>It went into a free slot.</summary>
        Added = 0,

        /// <summary>All slots are full; it is now waiting as the pending offer until the player swaps or declines.</summary>
        Full = 1,

        /// <summary>All slots are full and another offer already waits, so this one was lost.</summary>
        OfferBusy = 2,
    }
}
