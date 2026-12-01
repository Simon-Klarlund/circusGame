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

        /// <summary>Building is paused, for example while a show runs on the stage (SB-10).</summary>
        Locked = 8,

        /// <summary>The spot is kept free, for example the middle of the ring for Stefan's ladder (SB-10).</summary>
        Reserved = 9,
    }
}
