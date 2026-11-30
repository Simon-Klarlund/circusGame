namespace CircusGame.Show
{
    /// <summary>The phases of a show. The server decides the phase; everyone sees the same one.</summary>
    public enum ShowPhase : byte
    {
        /// <summary>Walking around the yard. The host can start a show.</summary>
        Lobby,
        /// <summary>Performers pick tools in the prep room behind the ring.</summary>
        PrepRoom,
        /// <summary>Lights down, drum roll, Stefan walks into the ring.</summary>
        Entre,
        /// <summary>Stefan's act, beat by beat.</summary>
        Act,
        /// <summary>The audience's final reaction.</summary>
        Finale,
        /// <summary>The result board is showing.</summary>
        Results,
    }
}
