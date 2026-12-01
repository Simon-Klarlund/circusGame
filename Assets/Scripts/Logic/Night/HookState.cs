namespace CircusGame.Night
{
    /// <summary>The state of a hook on the drying rack. Stored as a byte on the network.</summary>
    public enum HookState : byte
    {
        Empty = 0,
        Drying = 1,
        Dried = 2,

        /// <summary>Hung too long: still usable but of lower quality.</summary>
        Crisp = 3,
    }
}
