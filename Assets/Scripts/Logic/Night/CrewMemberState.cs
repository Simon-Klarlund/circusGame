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

        /// <summary>0 to 100 (#34). Rises at a post at night, falls in the bunk and by day; see <see cref="CrewFatigue"/>.</summary>
        public int Fatigue => (int)FatigueLevel;

        /// <summary>The exact fatigue, so slow changes add up between whole points.</summary>
        public float FatigueLevel { get; internal set; }

        /// <summary>Fell asleep at their post from exhaustion; works again only after a player wakes them.</summary>
        public bool IsAsleep { get; internal set; }

        public bool IsFollowing => Following != NoPlayer;
    }
}
