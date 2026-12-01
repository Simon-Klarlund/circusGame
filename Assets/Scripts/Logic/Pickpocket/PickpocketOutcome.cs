namespace CircusGame.Pickpocket
{
    /// <summary>The result of a try and the lei it gave.</summary>
    public readonly struct PickpocketOutcome
    {
        public PickpocketOutcome(PickpocketResult result, int loot)
        {
            Result = result;
            Loot = loot;
        }

        public PickpocketResult Result { get; }

        /// <summary>Dirty lei to add to the shared wallet. Zero unless <see cref="Result"/> is <see cref="PickpocketResult.Stolen"/>.</summary>
        public int Loot { get; }
    }
}
