namespace CircusGame.Decor
{
    /// <summary>
    /// Every piece the crew can build on the lot (#502). The numbers are sent over the network and saved, so new kinds only go at the end.
    /// No fairground stalls: they are cut from the scope.
    /// </summary>
    public enum DecorKind : byte
    {
        StringLights = 0,
        Bunting = 1,
        Torch = 2,
        EntranceGate = 3,
        ArrowSign = 4,
        PosterColumn = 5,
        Cage = 6,
        GlassCabinet = 7,
        ArtistBanner = 8,
        HayBale = 9,
    }
}
