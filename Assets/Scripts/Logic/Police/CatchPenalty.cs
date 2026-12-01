using CircusGame.Night;

namespace CircusGame.Police
{
    /// <summary>What being caught costs: the thing in your hands and a fine from the dirty money (M3-5, #53).</summary>
    public readonly struct CatchPenalty
    {
        public CatchPenalty(NightItem lostItem, long fine)
        {
            LostItem = lostItem;
            Fine = fine;
        }

        /// <summary>What the player carried and loses. Empty if nothing.</summary>
        public NightItem LostItem { get; }

        /// <summary>Dirty lei taken from the shared wallet.</summary>
        public long Fine { get; }
    }
}
