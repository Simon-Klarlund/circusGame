namespace CircusGame.Abilities
{
    /// <summary>
    /// Another player the server could aim a prank at (#73): their client id, where they stand on the ground plane and
    /// whether they may be pranked at all (not jailed, not driving the truck).
    /// </summary>
    public readonly struct PrankCandidate
    {
        public PrankCandidate(ulong clientId, float x, float z, bool canBePranked = true)
        {
            ClientId = clientId;
            X = x;
            Z = z;
            CanBePranked = canBePranked;
        }

        public ulong ClientId { get; }
        public float X { get; }
        public float Z { get; }
        public bool CanBePranked { get; }
    }
}
