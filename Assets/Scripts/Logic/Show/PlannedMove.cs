using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>A card placed on the timeline: who does which move, starting at which second. A smoke card also carries the pack's quality.</summary>
    public readonly struct PlannedMove
    {
        public PlannedMove(CrewId freak, ShowMove move, int start, int packQuality = StageBlendEffects.DefaultPackQuality)
        {
            Freak = freak;
            Move = move;
            Start = start;
            PackQuality = packQuality;
        }

        public CrewId Freak { get; }
        public ShowMove Move { get; }
        public int Start { get; }
        public int End => Start + Move.Seconds;
        public int PackQuality { get; }

        public bool Overlaps(PlannedMove other) => Start < other.End && other.Start < End;
    }
}
