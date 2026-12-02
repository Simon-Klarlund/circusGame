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

        /// <summary>
        /// The real back room behind the tent (LOT-7). Until it is bought the crew works in the caravan, which has only the
        /// blending and rolling stations; growing, drying and every other expansion need this room.
        /// </summary>
        BigTopRoom = 16,
    }
}
