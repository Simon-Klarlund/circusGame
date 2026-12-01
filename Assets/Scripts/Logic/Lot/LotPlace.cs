namespace CircusGame.Lot
{
    /// <summary>Where a carried item can be put down. The runtime checks that the player really stands there.</summary>
    public enum LotPlace : byte
    {
        TruckBed = 0,
        TentSpot = 1,
        PrepRoom = 2,
    }
}
