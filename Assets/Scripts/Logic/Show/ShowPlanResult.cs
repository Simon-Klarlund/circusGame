using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>What a planned show earned: the hype of every card in timeline order, what the empty seconds cost and the total.</summary>
    public sealed class ShowPlanResult
    {
        public ShowPlanResult(IReadOnlyList<(PlannedMove Move, float Hype)> moves, int idleSeconds, float idleHype)
        {
            Moves = moves;
            IdleSeconds = idleSeconds;
            IdleHype = idleHype;
            var total = -idleHype;
            foreach (var (_, hype) in moves)
            {
                total += hype;
            }

            Hype = total;
        }

        /// <summary>Every card by start time, with the hype it earned.</summary>
        public IReadOnlyList<(PlannedMove Move, float Hype)> Moves { get; }

        /// <summary>Seconds in which nobody on stage did anything.</summary>
        public int IdleSeconds { get; }

        /// <summary>The hype those empty seconds cost (positive).</summary>
        public float IdleHype { get; }

        public float Hype { get; }
    }
}
