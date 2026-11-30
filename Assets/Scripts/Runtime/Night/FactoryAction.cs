namespace CircusGame.Night
{
    /// <summary>What pressing the interact key on a <see cref="FactoryTarget"/> would do right now.</summary>
    public enum FactoryAction
    {
        /// <summary>Nothing can happen; see <see cref="BackRoomFactory.ExplainNoAction"/> for why.</summary>
        None = 0,
        TakeTobacco,
        ReturnTobacco,
        PutOnWorkbench,
        TakeFromWorkbench,
    }
}
