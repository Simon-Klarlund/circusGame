namespace CircusGame.Show
{
    /// <summary>Where the ladder is. Replicated by <see cref="ShowDirector"/>.</summary>
    public enum LadderMode : byte
    {
        InRack,
        Carried,
        Standing,
        Fallen,
    }
}
