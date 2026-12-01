namespace CircusGame.Night
{
    /// <summary>How well a plant was watered. Stored as a byte on the network.</summary>
    public enum WaterCare : byte
    {
        None = 0,
        Late = 1,
        OnTime = 2,
    }
}
