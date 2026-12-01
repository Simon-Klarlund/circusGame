using System;

namespace CircusGame.Night
{
    /// <summary>One of the one-time back room expansions from the phone shop (#38). A bit flag; add new ones at the end.</summary>
    [Flags]
    public enum Expansion
    {
        None = 0,
        RollingMachine = 1,
        BiggerRack = 2,
        SecretRoom = 4,

        /// <summary>The cigar bench (#46). Same kind of one-time shop item as the three from #38.</summary>
        CigarBench = 8,
    }
}
