namespace CircusGame.Night
{
    /// <summary>The crew members in the grey-box night (milestone 3 spec section 6, M3-2). Stored as a byte.</summary>
    public enum CrewId : byte
    {
        Stefan = 0,
        Mouse = 1,
        BlindMan = 2,

        /// <summary>The snake man (slangemennesket, Q34), the demo's fourth artist (CR-3).</summary>
        SnakeMan = 3,

        /// <summary>The bear (#62): fast but sloppy at night. A later artist (CA-2).</summary>
        Bear = 4,

        /// <summary>The tiger (#63): works no station, guards the circus from the police bear (CA-3).</summary>
        Tiger = 5,

        /// <summary>The dwarf (#64): an average worker, at home inside the rolling machine (CA-4).</summary>
        Dwarf = 6,

        /// <summary>The very fat man (#65): slow and tires fast, but has a hidden talent (CA-5, CA-7).</summary>
        FatMan = 7,
    }
}
