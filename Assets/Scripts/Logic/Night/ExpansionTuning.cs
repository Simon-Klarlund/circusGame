namespace CircusGame.Night
{
    /// <summary>
    /// Every number of the three back room expansions (#38, UD-1 to UD-6): the rolling machine, the bigger drying rack
    /// and the secret room. All [guess, tune after playtest].
    /// </summary>
    public static class ExpansionTuning
    {
        /// <summary>Quality of a machine-rolled cigarette never goes below or above these (steady, but no masterpieces).</summary>
        public const int MachineMinQuality = 50;
        public const int MachineMaxQuality = 75;

        /// <summary>The machine always sprinkles a decent amount and rolls at this share of calm tempo (0 to 1).</summary>
        public const float MachineAmount = 0.575f;
        public const float MachineTempo = 0.5f;

        /// <summary>Seconds before a player can press the machine again (the minigame takes about 12 s).</summary>
        public const float MachineCooldownSeconds = 2f;

        /// <summary>A crew member at the machine finishes a cigarette in this share of their normal job time.</summary>
        public const float MachineCrewJobFactor = 0.5f;

        /// <summary>Hooks on the drying rack with the extra row (from <see cref="GrowTuning.DryingHooks"/>).</summary>
        public const int BiggerRackHooks = 10;

        /// <summary>Bundles dry this much faster on the bigger rack (1.25 means 25 % faster).</summary>
        public const float BiggerRackDrySpeed = 1.25f;

        /// <summary>Packs the secret room holds.</summary>
        public const int SecretRoomPacks = 4;

        /// <summary>The police fine in percent of the dirty money once the crew has a secret room (instead of the normal 20).</summary>
        public const int SecretRoomFinePercent = 15;

        /// <summary>Prices in clean lei (the phone shop only takes clean money, M4-2).</summary>
        public const long MachinePrice = 450;
        public const long BiggerRackPrice = 220;
        public const long SecretRoomPrice = 350;

        /// <summary>The real back room behind the tent (LOT-7): the caravan is the back room until the crew buys it.</summary>
        public const long BigTopRoomPrice = 600;
    }
}
