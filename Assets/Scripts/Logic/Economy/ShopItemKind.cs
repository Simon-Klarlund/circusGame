namespace CircusGame.Economy
{
    /// <summary>What kind of thing a phone shop item is (milestone 4, section 6).</summary>
    public enum ShopItemKind
    {
        /// <summary>Stands on the rack in the prep room once bought.</summary>
        Tool,
        /// <summary>Works straight away and keeps working.</summary>
        Upgrade,
        /// <summary>Used up once (single use).</summary>
        Consumable,
        /// <summary>A crew member to hire (CR-1). Not counted in the "buy everything" balance target.</summary>
        Crew,
        /// <summary>A one-time back room expansion (#38). Optional, so not counted in the "buy everything" balance target.</summary>
        Expansion,
        /// <summary>Looks and sounds only, like truck paint (#79). Not counted in the "buy everything" balance target.</summary>
        Cosmetic,
    }
}
