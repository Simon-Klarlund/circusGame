namespace CircusGame.Vehicles
{
    /// <summary>
    /// The legal goods that ride in the truck's open cargo area (#79, TR-5): things for the show, never tobacco. Stored as a
    /// byte on the network.
    /// </summary>
    public enum CargoGood : byte
    {
        None = 0,

        /// <summary>A crate of rolling paper, put there by hand with a carried rolling paper.</summary>
        PaperCrate = 1,

        /// <summary>A ladder the crew owns. It rides along on its own, so it is never forgotten at the tent.</summary>
        Ladder = 2,
    }
}
