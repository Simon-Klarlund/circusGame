namespace CircusGame.Lot
{
    /// <summary>Every number for setting up the empty lot (CH-6, CH-12).</summary>
    public sealed class LotSetupTuning
    {
        /// <summary>Seconds one player needs to raise the tent alone.</summary>
        public float TentRaiseSeconds = 30f;

        /// <summary>Seconds one player needs to spread the folded tent out on the ground (#451); helpers speed it up like the raise.</summary>
        public float SpreadSeconds = 6f;

        /// <summary>Good knocks on the beat that drive one corner peg all the way in (#451).</summary>
        public int PegHitsNeeded = 4;

        /// <summary>How far each corner peg stands from the tent spot along both axes (the corners of a square inside the pole ring).</summary>
        public float PegCornerOffset = 9.9f;

        /// <summary>How close to a corner peg a player must stand to hammer it.</summary>
        public float PegReach = 3f;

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

        /// <summary>Posters a new game hands the crew (LOT-8).</summary>
        public int PostersPerGame = 3;

        /// <summary>Extra share of seats filled per hung poster, at every show in this town (SH-1, LOT-8b).</summary>
        public double PosterFillBonus = 0.05;

        /// <summary>How close to a poster spot a player must stand to hang one.</summary>
        public float PosterReach = 2.5f;

        public static LotSetupTuning Default => new LotSetupTuning();
    }
}
