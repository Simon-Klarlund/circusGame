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

        /// <summary>Let go of what you carry: dried tobacco back on the shelf, anything else onto the workbench.</summary>
        Drop,

        PutTobaccoInBowl,
        ScoopAdditive,
        TakeBlend,
        PutBlendOnRollingTable,
        TakeBlendFromRollingTable,

        /// <summary>Starts the rolling minigame on this machine. Changes nothing on the host by itself.</summary>
        StartRolling,
        PutCigaretteInHolder,
        TakePack,

        /// <summary>Hand the pack you carry to a drop-off customer for dirty money.</summary>
        SellPack,

        /// <summary>A crew member starts following you (also takes them off their post).</summary>
        CallCrew,

        /// <summary>The crew member following you goes back to rest at the bunks.</summary>
        DismissCrew,

        /// <summary>The crew member following you starts working this station.</summary>
        AssignCrew,

        /// <summary>Wake a crew member who fell asleep at their post.</summary>
        WakeCrew,
    }
}
