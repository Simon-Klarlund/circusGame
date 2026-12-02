namespace CircusGame.Progress
{
    /// <summary>One player the police bear caught, for the morning board (#389): who, and the fine in dirty lei.</summary>
    public readonly struct CaughtPlayer
    {
        public CaughtPlayer(string name, long fineLei)
        {
            Name = name;
            FineLei = fineLei;
        }

        public string Name { get; }

        public long FineLei { get; }
    }
}
