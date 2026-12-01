using System;
using System.Collections.Generic;
using CircusGame.World;

namespace CircusGame.Coupling
{
    /// <summary>
    /// Reputation per town on the tour (#104, RY-1 to RY-4): every town has its own 1 to 5 stars
    /// (<see cref="ReputationModel"/>), and a show only moves the town the crew is in. A new town doesn't start from
    /// zero: word of mouth carries part of the last town's reputation ahead of the truck (RY-2). Coming back to a town
    /// finds its old reputation. The server owns the real one inside <see cref="RunState"/>; clients copy it with
    /// <see cref="Restore"/>.
    /// </summary>
    public sealed class TownReputation
    {
        readonly CouplingTuning m_Tuning;
        readonly Dictionary<string, ReputationModel> m_Towns = new Dictionary<string, ReputationModel>();
        readonly List<string> m_Visited = new List<string>();

        public TownReputation(CouplingTuning tuning, string firstTownId = TourRoute.BrailaId)
        {
            m_Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            if (string.IsNullOrEmpty(firstTownId))
            {
                throw new ArgumentException("The first town needs an id.", nameof(firstTownId));
            }

            Add(firstTownId, m_Tuning.StartReputation);
            CurrentTownId = firstTownId;
        }

        /// <summary>The town the crew plays in now.</summary>
        public string CurrentTownId { get; private set; }

        /// <summary>The current town's reputation model.</summary>
        public ReputationModel Current => m_Towns[CurrentTownId];

        /// <summary>Every town the crew has been to, in the order they first arrived.</summary>
        public IReadOnlyList<string> Visited => m_Visited;

        /// <summary>A town's reputation, or false for a town the crew hasn't been to.</summary>
        public bool TryGet(string townId, out double reputation)
        {
            if (townId != null && m_Towns.TryGetValue(townId, out var model))
            {
                reputation = model.Reputation;
                return true;
            }

            reputation = 0.0;
            return false;
        }

        /// <summary>
        /// The reputation a new town starts at when the crew arrives from a town with <paramref name="leavingReputation"/>:
        /// the start value plus <see cref="CouplingTuning.WordOfMouthShare"/> of the difference, rounded to tenths. A bad
        /// name travels too, but never below the minimum.
        /// </summary>
        public static double StartFor(double leavingReputation, CouplingTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            var start = tuning.StartReputation + tuning.WordOfMouthShare * (leavingReputation - tuning.StartReputation);
            start = Math.Round(start, 1, MidpointRounding.AwayFromZero);
            return Math.Max(tuning.MinReputation, Math.Min(tuning.MaxReputation, start));
        }

        /// <summary>
        /// The crew arrives in a town. A new town starts with word of mouth from the town they left (RY-2); a town they
        /// have been to keeps its own reputation (RY-3). Returns false and changes nothing for an empty id or the town
        /// they are already in.
        /// </summary>
        public bool ArriveIn(string townId)
        {
            if (string.IsNullOrEmpty(townId) || townId == CurrentTownId)
            {
                return false;
            }

            if (!m_Towns.ContainsKey(townId))
            {
                Add(townId, StartFor(Current.Reputation, m_Tuning));
            }

            CurrentTownId = townId;
            return true;
        }

        /// <summary>
        /// Overwrites one town with the server's word (a client copying the server) and, when <paramref name="isCurrent"/>,
        /// makes it the current town. Returns false for an empty id.
        /// </summary>
        public bool Restore(string townId, double reputation, bool isCurrent)
        {
            if (string.IsNullOrEmpty(townId))
            {
                return false;
            }

            if (!m_Towns.TryGetValue(townId, out var model))
            {
                model = Add(townId, reputation);
            }

            model.Restore(reputation);
            if (isCurrent)
            {
                CurrentTownId = townId;
            }

            return true;
        }

        ReputationModel Add(string townId, double reputation)
        {
            var model = new ReputationModel(m_Tuning);
            model.Restore(reputation);
            m_Towns[townId] = model;
            m_Visited.Add(townId);
            return model;
        }
    }
}
