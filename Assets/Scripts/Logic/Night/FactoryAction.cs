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

        /// <summary>Take a seed from the seed tray (#37).</summary>
        TakeSeed,
        PlantSeed,
        WaterPlant,
        HarvestPlant,

        /// <summary>Hang one bundle of fresh leaves on a free hook of the drying rack.</summary>
        HangLeaves,

        /// <summary>Take a finished bundle from the drying rack as dried tobacco.</summary>
        TakeDried,

        /// <summary>Roll one cigarette at once with the rolling machine (#38).</summary>
        MachineRoll,

        /// <summary>Hide the pack you carry in the secret room, or take the last hidden one out (#38).</summary>
        StashPack,
        TakeStashedPack,

        /// <summary>Lay a home-grown dried leaf on the cigar bench (#46).</summary>
        PutLeafOnCigarBench,

        /// <summary>One wrap turn on the leaf on the cigar bench; the last turn puts the cigar in the press.</summary>
        WrapCigar,

        /// <summary>Take the finished cigar out of the press.</summary>
        TakeCigar,

        /// <summary>Hand the cigar you carry to a drop-off customer for dirty money.</summary>
        SellCigar,
    }
}
