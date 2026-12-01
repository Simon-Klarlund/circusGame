using System;
using System.Collections.Generic;

namespace CircusGame.Coupling
{
    /// <summary>
    /// The grey-box reputation of one town (docs/milestone-4.md, section 5, M4-6): 1.0 to 5.0 stars. After each show it
    /// is the average of the audience stars of the last 3 shows, so one bad show pulls it down without ruining
    /// everything. A day without a show takes 0.5 off. It sets how many come (<see cref="TicketSales"/>) and the
    /// audience's start hype. There is one per town on the tour (#104, <see cref="TownReputation"/>).
    /// </summary>
    public sealed class ReputationModel
    {
        readonly CouplingTuning m_Tuning;
        readonly List<int> m_RecentStars = new List<int>();
        double m_Reputation;

        public ReputationModel(CouplingTuning tuning)
        {
            m_Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            m_Reputation = ClampReputation(tuning.StartReputation);
        }

        /// <summary>Current reputation, 1.0 to 5.0.</summary>
        public double Reputation => m_Reputation;

        /// <summary>The reputation as whole stars for the HUD (rounded, 1 to 5).</summary>
        public int Stars => WholeStars(m_Reputation);

        /// <summary>Stars of the most recent shows, oldest first (at most <see cref="CouplingTuning.ReputationShowWindow"/>).</summary>
        public IReadOnlyList<int> RecentStars => m_RecentStars;

        /// <summary>Records a show's audience stars (1 to 5) and sets the reputation to the average of the last shows.</summary>
        public void RecordShow(int stars)
        {
            var clamped = (int)Math.Max(m_Tuning.MinReputation, Math.Min(m_Tuning.MaxReputation, stars));
            m_RecentStars.Add(clamped);
            var window = Math.Max(1, m_Tuning.ReputationShowWindow);
            while (m_RecentStars.Count > window)
            {
                m_RecentStars.RemoveAt(0);
            }

            var sum = 0.0;
            foreach (var value in m_RecentStars)
            {
                sum += value;
            }

            m_Reputation = ClampReputation(sum / m_RecentStars.Count);
        }

        /// <summary>A day ended without a show: the town forgets a little.</summary>
        public void DayWithoutShow()
        {
            m_Reputation = ClampReputation(m_Reputation - m_Tuning.NoShowReputationDrop);
        }

        /// <summary>Sets the value straight (a client copying the server). The history stays on the server.</summary>
        public void Restore(double reputation)
        {
            m_RecentStars.Clear();
            m_Reputation = ClampReputation(reputation);
        }

        /// <summary>The reputation the next show plays at: posters from the phone shop add a star, never above 5.</summary>
        public double ForNextShow(bool hasPosters) =>
            ClampReputation(m_Reputation + (hasPosters ? m_Tuning.PosterReputationBonus : 0.0));

        /// <summary>The audience's start hype at this reputation: 30 + 2 per star above 1. A known freakshow gets a warmer welcome.</summary>
        public static float StartHype(double reputation, CouplingTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            var clamped = Math.Max(tuning.MinReputation, Math.Min(tuning.MaxReputation, reputation));
            return tuning.BaseStartHype + tuning.StartHypePerStar * (float)(clamped - tuning.MinReputation);
        }

        /// <summary>Whole stars for drawing: rounded half up, 1 to 5.</summary>
        public static int WholeStars(double reputation) =>
            (int)Math.Max(1, Math.Min(5, Math.Round(reputation, MidpointRounding.AwayFromZero)));

        double ClampReputation(double value) => Math.Max(m_Tuning.MinReputation, Math.Min(m_Tuning.MaxReputation, value));
    }
}
