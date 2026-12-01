namespace CircusGame.Night
{
    /// <summary>What lies on the cigar bench (#46). Stored as a byte on the network; add new states at the end.</summary>
    public enum CigarBenchState : byte
    {
        Empty = 0,

        /// <summary>A dried leaf lies on the bench and is being wrapped by hand, one turn per press.</summary>
        Wrapping = 1,

        /// <summary>The wrapped cigar sits in the press; it is ready after <see cref="CigarTuning.PressSeconds"/>.</summary>
        Pressing = 2,

        /// <summary>The cigar is finished and can be taken.</summary>
        Ready = 3,
    }
}
