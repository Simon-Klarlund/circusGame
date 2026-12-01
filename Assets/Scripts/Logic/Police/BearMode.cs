namespace CircusGame.Police
{
    /// <summary>What the police bear is doing. Sent as a byte on the network.</summary>
    public enum BearMode : byte
    {
        Patrolling = 0,
        Chasing = 1,
    }
}
