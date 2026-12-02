namespace CircusGame.Lot
{
    /// <summary>Every number for setting up the empty lot (CH-6, CH-12).</summary>
    public sealed class LotSetupTuning
    {
        /// <summary>Seconds one player needs to raise the tent alone.</summary>
        public float TentRaiseSeconds = 30f;

        /// <summary>How much each extra helper adds to the raising speed (0.6 = four players are 2.8 times as fast).</summary>
        public float HelperShare = 0.6f;

        /// <summary>Helpers beyond this count add nothing.</summary>
        public int MaxWorkers = 4;

        /// <summary>How far from the tent spot (the ring's centre) a player may stand and still put the tent down or help raise it.</summary>
        public float TentSpotRadius = 8f;

        /// <summary>How far from the middle of the truck bed a player may stand to take or return an item.</summary>
        public float TruckBedReach = 3.6f;

        /// <summary>How far from the ring's centre the ring and benches may be put down: inside the tent poles, short of the parked truck.</summary>
        public float BigTopReach = 12.5f;

        /// <summary>How far from its spot outside the entrance the ticket booth may be put down.</summary>
        public float BoothReach = 3.5f;

        public static LotSetupTuning Default => new LotSetupTuning();
    }
}
