namespace CircusGame.Lot
{
    /// <summary>The answer to a pick-up or put-down request.</summary>
    public enum LotResult : byte
    {
        Ok = 0,
        NotActive = 1,
        NotOnTruck = 2,
        HandsFull = 3,
        NothingCarried = 4,
        TentFirst = 5,
        WrongPlace = 6,
    }
}
