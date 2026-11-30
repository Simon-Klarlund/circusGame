namespace CircusGame.Stage
{
    /// <summary>The scrap parts a stage can be built from. The order is the 1-0 hotkey order in the builder.</summary>
    public enum StagePartKind : byte
    {
        Platform = 0,
        Pole = 1,
        Crate = 2,
        Stairs = 3,
        Ladder = 4,
        Rope = 5,
        Swing = 6,
        Ring = 7,
        Trampoline = 8,
        SmokeVent = 9,
    }
}
