namespace CircusGame.Stage
{
    /// <summary>Why the server refused to place a part. <see cref="None"/> means it can be placed.</summary>
    public enum PlacementError : byte
    {
        None = 0,
        UnknownPart = 1,
        InvalidLength = 2,
        OutOfBounds = 3,
        Overlaps = 4,
        NotSupported = 5,
        NothingToHangFrom = 6,
        TooManyParts = 7,
    }
}
