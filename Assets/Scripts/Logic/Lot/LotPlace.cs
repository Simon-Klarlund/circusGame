namespace CircusGame.Lot
{
    /// <summary>Where a carried item can be put down. The runtime checks that the player really stands there.</summary>
    public enum LotPlace : byte
    {
        TruckBed = 0,
        TentSpot = 1,
        PrepRoom = 2,

        /// <summary>Inside the big top: the ring and the benches (LOT-6).</summary>
        BigTop = 3,

        /// <summary>The ticket booth's spot outside the big top's entrance (LOT-6, SH-1).</summary>
        Entrance = 4,
    }
}
