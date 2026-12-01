namespace CircusGame.Show
{
    /// <summary>The kinds of trick a town's audience can love or find dull (#105, TA-1).</summary>
    public enum TrickFamily : byte
    {
        /// <summary>Getting the ladder up, holding it, the beard and the bow: the routine every show has.</summary>
        Routine = 0,

        /// <summary>Up the ladder and off it: pose, jump, flip, landing.</summary>
        Ladder = 1,

        /// <summary>Smoke rings and the cigarette tricks.</summary>
        Smoke = 2,

        /// <summary>Tricks and combos on parts from the stage builder.</summary>
        Stage = 3,
    }
}
