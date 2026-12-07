using System.Collections.Generic;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// The paper on the planning bench (SP-1, SP-2): one lane per freak on the show's 30-second timeline. A card fits when it stays inside the
    /// show, does not overlap that freak's other cards and the freak still has the energy for it (SP-3). Freaks in different lanes may
    /// perform at the same time. The server owns the real plan; players only ask it to place or remove cards.
    /// </summary>
    public sealed class ShowPlan
    {
        readonly Dictionary<CrewId, int> m_Energy = new Dictionary<CrewId, int>();
        readonly List<CrewId> m_Freaks = new List<CrewId>();
        readonly List<PlannedMove> m_Moves = new List<PlannedMove>();

        /// <summary>One lane per freak, each with the energy that freak brings to this show (<see cref="ShowPlanTuning.EnergyFor"/>).</summary>
        public ShowPlan(IEnumerable<(CrewId Freak, int Energy)> lanes)
        {
            foreach (var (freak, energy) in lanes)
            {
                if (!m_Energy.ContainsKey(freak))
                {
                    m_Freaks.Add(freak);
                }

                m_Energy[freak] = energy;
            }
        }

        public IReadOnlyList<CrewId> Freaks => m_Freaks;

        /// <summary>Every placed card, in the order they were placed.</summary>
        public IReadOnlyList<PlannedMove> Moves => m_Moves;

        public int EnergyOf(CrewId freak) => m_Energy.TryGetValue(freak, out var energy) ? energy : 0;

        public int EnergyUsed(CrewId freak)
        {
            var used = 0;
            foreach (var placed in m_Moves)
            {
                if (placed.Freak == freak)
                {
                    used += placed.Move.Energy;
                }
            }

            return used;
        }

        public int EnergyLeft(CrewId freak) => EnergyOf(freak) - EnergyUsed(freak);

        /// <summary>Puts <paramref name="freak"/>'s card <paramref name="moveId"/> at second <paramref name="start"/>. On false, <paramref name="reason"/> says why (English).</summary>
        public bool TryPlace(CrewId freak, string moveId, int start, out string reason, int packQuality = StageBlendEffects.DefaultPackQuality)
        {
            reason = Check(freak, moveId, start);
            if (reason != null)
            {
                return false;
            }

            m_Moves.Add(new PlannedMove(freak, ShowMoves.Find(freak, moveId), start, packQuality));
            return true;
        }

        /// <summary>Why the card can't go there (English), or null when it fits. Clients ask it before they send a request.</summary>
        public string Check(CrewId freak, string moveId, int start)
        {
            var move = ShowMoves.Find(freak, moveId);
            if (!m_Energy.ContainsKey(freak) || move == null)
            {
                return "That freak can't do that.";
            }

            var placed = new PlannedMove(freak, move, start);
            if (start < 0 || placed.End > ShowPlanTuning.ShowSeconds)
            {
                return "It doesn't fit in the show.";
            }

            foreach (var other in m_Moves)
            {
                if (other.Freak == freak && other.Overlaps(placed))
                {
                    return "They're already busy then.";
                }
            }

            return move.Energy > EnergyLeft(freak) ? "Not enough energy left." : null;
        }

        /// <summary>Takes away <paramref name="freak"/>'s card that covers second <paramref name="second"/>. False when there is none.</summary>
        public bool RemoveAt(CrewId freak, int second)
        {
            for (var i = 0; i < m_Moves.Count; i++)
            {
                if (m_Moves[i].Freak == freak && second >= m_Moves[i].Start && second < m_Moves[i].End)
                {
                    m_Moves.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>The card of <paramref name="freak"/> running at <paramref name="second"/>, if any.</summary>
        public bool TryGetAt(CrewId freak, float second, out PlannedMove move)
        {
            foreach (var placed in m_Moves)
            {
                if (placed.Freak == freak && second >= placed.Start && second < placed.End)
                {
                    move = placed;
                    return true;
                }
            }

            move = default;
            return false;
        }

        public void Clear() => m_Moves.Clear();
    }
}
