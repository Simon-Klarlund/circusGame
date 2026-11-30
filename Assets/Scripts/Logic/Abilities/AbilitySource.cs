namespace CircusGame.Abilities
{
    /// <summary>Where an ability comes from (Q40). The source decides the rarity.</summary>
    public enum AbilitySource
    {
        /// <summary>Talking to an NPC gives a common ability.</summary>
        NpcTalk = 0,

        /// <summary>A delivery (a drop-off sale) gives a rare ability.</summary>
        Delivery = 1,

        /// <summary>An easter-egg house gives a legendary ability.</summary>
        EasterEgg = 2,

        /// <summary>The jail gives a legendary ability.</summary>
        Jail = 3,
    }
}
