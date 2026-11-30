namespace CircusGame.Night
{
    /// <summary>
    /// Where one crew member is right now: at a post, following a player, or resting at the bunks. Plain data owned by
    /// <see cref="BackRoomFactory"/>; <see cref="Progress"/> stays on the server.
    /// </summary>
    public sealed class CrewMemberState
    {
        /// <summary>No player.</summary>
        public const ulong NoPlayer = ulong.MaxValue;

        public CrewMemberState(CrewDefinition definition)
        {
            Definition = definition;
        }

        public CrewDefinition Definition { get; }

        /// <summary>The station they work, or <see cref="FactoryTarget.None"/> when not at a post.</summary>
        public FactoryTarget Post { get; internal set; }

        /// <summary>The player they follow, or <see cref="NoPlayer"/>.</summary>
        public ulong Following { get; internal set; } = NoPlayer;

        /// <summary>Seconds worked on the current job. Server only.</summary>
        public float Progress { get; internal set; }

        /// <summary>0 to 100. Always 0 until tiredness (#34) is built (spec section 6).</summary>
        public int Fatigue { get; internal set; }

        public bool IsFollowing => Following != NoPlayer;
    }
}
