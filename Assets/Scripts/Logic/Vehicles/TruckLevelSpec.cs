namespace CircusGame.Vehicles
{
    /// <summary>What one truck level gives (#76). All numbers are guesses to tune after playtest (#84).</summary>
    public readonly struct TruckLevelSpec
    {
        public TruckLevelSpec(int level, int stashCapacity, int upgradedStashCapacity, float topSpeedScale,
            int cargoSlots = TruckStyleTuning.Level1CargoSlots)
        {
            Level = level;
            StashCapacity = stashCapacity;
            UpgradedStashCapacity = upgradedStashCapacity;
            TopSpeedScale = topSpeedScale;
            CargoSlots = cargoSlots;
        }

        /// <summary>1 is Stefan's rusty truck you start with.</summary>
        public int Level { get; }

        /// <summary>Packs the hidden crate holds at this level (#77).</summary>
        public int StashCapacity { get; }

        /// <summary>Packs once "Bigger hidden crate" has been bought (M4-11).</summary>
        public int UpgradedStashCapacity { get; }

        /// <summary>Multiplies the truck's top speed forwards and backwards.</summary>
        public float TopSpeedScale { get; }

        /// <summary>Slots in the open cargo area for legal goods (#79, TR-5).</summary>
        public int CargoSlots { get; }
    }
}
