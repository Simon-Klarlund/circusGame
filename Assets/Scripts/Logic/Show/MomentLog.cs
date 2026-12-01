using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// The host's list of the act's stunts and fails (#21, RP-1). It keeps at most <see cref="ReplayTuning.MaxMoments"/>;
    /// when full, a new moment pushes out the weakest one if it is worth more, so a long act can't crowd out the best.
    /// Stunts too small for the reel are not kept at all.
    /// </summary>
    public sealed class MomentLog
    {
        readonly List<ShowMoment> m_Moments = new List<ShowMoment>();

        public IReadOnlyList<ShowMoment> Moments => m_Moments;
        public int Count => m_Moments.Count;

        public void Clear() => m_Moments.Clear();

        /// <summary>Adds a moment. False if it is too small for the reel or weaker than everything in a full log.</summary>
        public bool Add(ShowMoment moment)
        {
            if (!HighlightReel.Qualifies(moment))
            {
                return false;
            }

            if (m_Moments.Count < ReplayTuning.MaxMoments)
            {
                m_Moments.Add(moment);
                return true;
            }

            var weakest = 0;
            for (var i = 1; i < m_Moments.Count; i++)
            {
                if (m_Moments[i].Score < m_Moments[weakest].Score)
                {
                    weakest = i;
                }
            }

            if (m_Moments[weakest].Score >= moment.Score)
            {
                return false;
            }

            m_Moments.RemoveAt(weakest);
            m_Moments.Add(moment);
            return true;
        }
    }
}
