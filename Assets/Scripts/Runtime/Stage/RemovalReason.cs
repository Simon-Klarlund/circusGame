namespace CircusGame.Stage
{
    /// <summary>Why parts left the stage. Fell and Toppled turn into physics debris on every machine.</summary>
    public enum RemovalReason : byte
    {
        /// <summary>A player took it down.</summary>
        Removed = 0,
        /// <summary>What held it up was removed.</summary>
        Fell = 1,
        /// <summary>The structure it was part of tipped over.</summary>
        Toppled = 2,
    }
}
