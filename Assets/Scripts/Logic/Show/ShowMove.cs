namespace CircusGame.Show
{
    /// <summary>
    /// One card on the planning bench (SP-1): a move a freak can do in the show, how many seconds of the timeline it fills, how much of
    /// the freak's energy it costs and how much hype it earns. Plain data; the moves are <see cref="ShowMoves"/>.
    /// </summary>
    public sealed class ShowMove
    {
        public ShowMove(string id, string name, int seconds, int energy, float hype, TrickFamily family, bool isSmoke = false)
        {
            Id = id;
            Name = name;
            Seconds = seconds;
            Energy = energy;
            Hype = hype;
            Family = family;
            IsSmoke = isSmoke;
        }

        /// <summary>Unique among one freak's moves; the plan stores it.</summary>
        public string Id { get; }

        /// <summary>Player-facing name on the card (English, CH-1).</summary>
        public string Name { get; }

        public int Seconds { get; }
        public int Energy { get; }
        public float Hype { get; }

        /// <summary>For the towns' tastes (<see cref="TownTaste"/>).</summary>
        public TrickFamily Family { get; }

        /// <summary>The freak smokes one of the crew's packs on stage (SP-5): the pack's quality changes the hype.</summary>
        public bool IsSmoke { get; }
    }
}
