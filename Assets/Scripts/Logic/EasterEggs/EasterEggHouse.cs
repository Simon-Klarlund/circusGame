namespace CircusGame.EasterEggs
{
    /// <summary>The easter-egg houses (Q31, Q40). The value is what the network sends, so only ever append.</summary>
    public enum EasterEggHouse : byte
    {
        /// <summary>The owl's house: the door only opens at night.</summary>
        NightDoor = 0,

        /// <summary>The creaky house: a hidden floor plate behind it must be stood on to open the hatch.</summary>
        HiddenPlate = 1,

        /// <summary>The fortune teller: wants a top-quality pack of cigarettes.</summary>
        FortuneTeller = 2,
    }
}
