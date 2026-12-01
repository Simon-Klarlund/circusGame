namespace CircusGame.Lot
{
    /// <summary>The next thing the crew has to do on the lot, for the objective line and the show's start lock.</summary>
    public enum LotStep : byte
    {
        CarryTent = 0,
        RaiseTent = 1,
        UnpackGear = 2,
        Done = 3,
    }
}
