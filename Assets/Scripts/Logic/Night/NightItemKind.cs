namespace CircusGame.Night
{
    /// <summary>The kinds of goods that move around the night factory. Stored as a byte on the network.</summary>
    public enum NightItemKind : byte
    {
        None = 0,
        DriedTobacco = 1,
        Blend = 2,
        RollingPaper = 3,
        Cigarette = 4,
        Pack = 5,
    }
}
