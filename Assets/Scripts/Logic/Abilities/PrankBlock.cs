namespace CircusGame.Abilities
{
    /// <summary>Why a prank can't be used right now (#73), or <see cref="None"/> when it can.</summary>
    public enum PrankBlock
    {
        None = 0,

        /// <summary>The host has turned pranks off in the lobby setting.</summary>
        TurnedOff = 1,

        /// <summary>A show is running and the lobby setting keeps pranks out of shows.</summary>
        ShowRunning = 2,

        /// <summary>Nobody that can be pranked stands in front of the user within reach.</summary>
        NoTarget = 3,
    }
}
