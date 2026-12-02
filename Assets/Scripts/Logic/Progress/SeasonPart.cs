namespace CircusGame.Progress
{
    /// <summary>
    /// The parts of a run that a new season either keeps or starts over (issue #10, NS-2). See <see cref="Season.Keeps"/>.
    /// New values only go at the end.
    /// </summary>
    public enum SeasonPart : byte
    {
        Debt,
        Money,
        CrewLevel,
        /// <summary>The run: reputation per town, the day number and today's show.</summary>
        Reputation,
        Cosmetics,
        TruckStyling,
        /// <summary>Each player's look, face paint and face tattoos (kept on their own machine anyway).</summary>
        CharacterLooks,
        Trophies,
        /// <summary>Truck level, hired crew, back room expansions, other bought items and abilities.</summary>
        Gear,
    }
}
