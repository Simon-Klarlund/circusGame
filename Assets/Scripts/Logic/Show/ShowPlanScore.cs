using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// Plays a <see cref="ShowPlan"/> on paper (SP-4): each card earns its hype, less for a move the crowd already saw this show, more while
    /// another freak performs at the same time, and a smoke card by its pack's quality; every second with an empty stage costs hype. The
    /// server runs this for the result and the freaks act it out in the same order.
    /// </summary>
    public static class ShowPlanScore
    {
        public static ShowPlanResult Run(ShowPlan plan, StageBlendEffects blends = null)
        {
            blends = blends ?? new StageBlendEffects();
            var ordered = new List<PlannedMove>(plan.Moves);
            ordered.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Freak.CompareTo(b.Freak));

            var seen = new Dictionary<(Night.CrewId, string), int>();
            var scored = new List<(PlannedMove, float)>();
            foreach (var placed in ordered)
            {
                var key = (placed.Freak, placed.Move.Id);
                seen.TryGetValue(key, out var times);
                seen[key] = times + 1;
                var hype = placed.Move.Hype * Pow(ShowPlanTuning.RepeatFactor, times);
                if (ordered.Exists(other => other.Freak != placed.Freak && other.Overlaps(placed)))
                {
                    hype *= ShowPlanTuning.DuoFactor;
                }

                if (placed.Move.IsSmoke)
                {
                    hype *= blends.IsBadBatch(placed.PackQuality) ? ShowPlanTuning.BadBatchFactor
                        : blends.IsTopQuality(placed.PackQuality) ? ShowPlanTuning.TopPackFactor
                        : blends.IsPoorQuality(placed.PackQuality) ? ShowPlanTuning.PoorPackFactor : 1f;
                }

                scored.Add((placed, hype));
            }

            var idle = 0;
            for (var second = 0; second < ShowPlanTuning.ShowSeconds; second++)
            {
                if (!ordered.Exists(m => second >= m.Start && second < m.End))
                {
                    idle++;
                }
            }

            return new ShowPlanResult(scored, idle, idle * ShowPlanTuning.IdleHypePerSecond);
        }

        static float Pow(float value, int times)
        {
            var result = 1f;
            for (var i = 0; i < times; i++)
            {
                result *= value;
            }

            return result;
        }
    }
}
