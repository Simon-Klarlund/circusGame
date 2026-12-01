namespace CircusGame.EasterEggs
{
    /// <summary>What happened when a player knocked on an easter-egg house.</summary>
    public enum EasterEggResult
    {
        /// <summary>The puzzle is solved and the player gets a legendary ability (once per player).</summary>
        Granted = 0,

        /// <summary>The player has already got this house's ability this session.</summary>
        AlreadyClaimed = 1,

        /// <summary>The night door is shut because it is day.</summary>
        DoorLockedByDay = 2,

        /// <summary>The hatch has not been opened yet: nobody has stood on the hidden plate.</summary>
        HatchShut = 3,

        /// <summary>The fortune teller got no pack: the player's hands hold something else or nothing.</summary>
        NoPack = 4,

        /// <summary>The player holds a pack, but it is not top quality.</summary>
        PackTooPoor = 5,
    }
}
