namespace CircusGame.Night
{
    /// <summary>The state of a plant box. Stored as a byte on the network.</summary>
    public enum PlantState : byte
    {
        Empty = 0,
        Growing = 1,
        Ready = 2,
    }
}
