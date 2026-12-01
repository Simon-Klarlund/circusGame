namespace CircusGame.Night
{
    /// <summary>The hidden talents of the weak artists (#61, Q42, CA-7). Stored as a byte; add new talents at the end.</summary>
    public enum CrewTalent : byte
    {
        None = 0,

        /// <summary>The very fat man: the audience loves him, a hype bonus at the start of every show.</summary>
        AudienceFavourite = 1,

        /// <summary>The blind man: he rolls by smell, so his hand-rolled cigarettes come out better.</summary>
        GoldenNose = 2,

        /// <summary>The dwarf: he tires half as fast at a post.</summary>
        Tireless = 3,
    }
}
