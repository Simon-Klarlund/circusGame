namespace CircusGame.Lot
{
    /// <summary>The next thing the crew has to do on the lot, for the objective line and the show's start lock.</summary>
    public enum LotStep : byte
    {
        CarryTent = 0,
        RaiseTent = 1,
        UnpackGear = 2,
        Done = 3,

        /// <summary>The tent lies on its spot, folded: the crew spreads it out (#451).</summary>
        SpreadTent = 4,

        /// <summary>The canvas is spread: a peg is hammered in at each of the four corners (#451).</summary>
        DrivePegs = 5,
    }
}
