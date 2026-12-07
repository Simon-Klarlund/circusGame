using System.Collections.Generic;
using CircusGame.Night;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The planned show (SP-1 to SP-5): when the host starts it, the paper on the planning bench is copied (smoke cards take their packs off
    /// the show shelf), scored once by <see cref="ShowPlanScore"/>, and the 30-second act plays it card by card: each card's hype lands
    /// when it starts, and every second with an empty stage costs hype. The freaks act it out; no player performs.
    /// </summary>
    public sealed partial class ShowDirector
    {
        ShowPlan m_ShowPlan;
        ShowPlanResult m_PlanResult;
        int m_PlanNext;
        int m_IdleCharged;

        /// <summary>Seconds into the act, on every machine (from the synced phase end).</summary>
        public float ActSecond => m_Phase.Value == ShowPhase.Act
            ? Mathf.Clamp(ShowPlanTuning.ShowSeconds - SecondsLeft, 0f, ShowPlanTuning.ShowSeconds)
            : 0f;

        /// <summary>Server: copies the bench's paper for this show. False (with an announcement) when there is nothing to play.</summary>
        bool TrySnapshotPlan()
        {
            var bench = ShowPlanNetwork.Current;
            var paper = bench != null ? bench.Plan : null;
            if (paper == null || paper.Moves.Count == 0)
            {
                AnnounceRpc("The paper is empty. Plan the show at the planning bench in the prep room first.");
                return false;
            }

            var lanes = new List<(CrewId, int)>();
            foreach (var freak in paper.Freaks)
            {
                lanes.Add((freak, paper.EnergyOf(freak)));
            }

            var cards = new List<PlannedMove>(paper.Moves);
            cards.Sort((a, b) => a.Start.CompareTo(b.Start));
            var shelf = ShowShelfNetwork.Current != null ? ShowShelfNetwork.Current.Shelf : null;
            m_ShowPlan = new ShowPlan(lanes);
            foreach (var card in cards)
            {
                var quality = StageBlendEffects.DefaultPackQuality;
                if (card.Move.IsSmoke)
                {
                    if (shelf == null || !shelf.TryTakeLast(out var pack))
                    {
                        AnnounceRpc($"No pack left on the shelf: {CrewDefinition.Get(card.Freak).Name} skips the smoke.");
                        continue;
                    }

                    quality = pack.Quality;
                }

                m_ShowPlan.TryPlace(card.Freak, card.Move.Id, card.Start, out _, quality);
            }

            m_PlanResult = ShowPlanScore.Run(m_ShowPlan, Blends);
            m_PlanNext = 0;
            m_IdleCharged = 0;
            return true;
        }

        void UpdatePlannedAct()
        {
            var second = ActSecond;
            var done = Now >= m_PhaseEndsAt.Value;
            var cards = m_PlanResult.Moves;
            while (m_PlanNext < cards.Count && (done || cards[m_PlanNext].Move.Start <= second))
            {
                PlayCard(cards[m_PlanNext].Move, cards[m_PlanNext].Hype);
                m_PlanNext++;
            }

            var whole = done ? ShowPlanTuning.ShowSeconds : (int)second;
            for (; m_IdleCharged < whole; m_IdleCharged++)
            {
                if (!StageBusyAt(m_IdleCharged))
                {
                    m_Model.ApplyDisturbance(ShowPlanTuning.IdleHypePerSecond);
                }
            }

            m_StefanPose.Value = m_ShowPlan.TryGetAt(CrewId.Stefan, second, out var hers) ? PoseFor(hers.Move) : StefanPose.Idle;
            if (done)
            {
                BeginFinale();
            }
        }

        bool StageBusyAt(int second)
        {
            foreach (var card in m_ShowPlan.Moves)
            {
                if (second >= card.Start && second < card.End)
                {
                    return true;
                }
            }

            return false;
        }

        void PlayCard(PlannedMove card, float hype)
        {
            hype *= m_Audience.InShow ? TownTaste.For(m_Audience.ShowTown).Multiplier(card.Move.Family, m_Audience.Tuning) : 1f;
            m_Model.ApplyBonus(hype);
            if (hype >= 1f) // the show test: a feed full of "+0 hype" bows buried the real moves
            {
                AnnounceRpc($"{CrewDefinition.Get(card.Freak).Name}: {card.Move.Name} (+{hype:0} hype)");
                ReactionRpc(hype >= 12f ? CrowdReaction.Cheer : hype >= 4f ? CrowdReaction.Applause : CrowdReaction.Ooh);
            }
            if (!card.Move.IsSmoke)
            {
                return;
            }

            var origin = card.Freak == CrewId.Stefan ? m_StefanPosition.Value
                : ShowPlanNetwork.TryGetRingSpot(card.Freak, out var spot, out _) ? spot : ShowArena.RingCenter;
            origin += Vector3.up * 1.6f;
            SmokeRingRpc(origin, (ShowArena.AudienceCenter - origin).normalized, Additive.None, card.PackQuality);
        }

        static StefanPose PoseFor(ShowMove move)
        {
            switch (move.Id)
            {
                case "comb":
                case "braid":
                    return StefanPose.BeardDown;
                case "bow":
                    return StefanPose.Bow;
                case "smoke":
                    return StefanPose.Idle;
                default:
                    return StefanPose.ArmsUp;
            }
        }

        /// <summary>The card that earned the most, for the result board.</summary>
        string BestCard()
        {
            var best = "none";
            var bestHype = float.MinValue;
            foreach (var (card, hype) in m_PlanResult != null ? m_PlanResult.Moves : new List<(PlannedMove, float)>())
            {
                if (hype > bestHype)
                {
                    bestHype = hype;
                    best = $"{CrewDefinition.Get(card.Freak).Name}: {card.Move.Name}";
                }
            }

            return best;
        }

        string PlanBreakdown() => m_PlanResult == null ? string.Empty
            : $"The plan: {m_PlanResult.Hype + m_PlanResult.IdleHype:+0} hype from {m_PlanResult.Moves.Count} cards, " +
              $"-{m_PlanResult.IdleHype:0} for {m_PlanResult.IdleSeconds} s of empty stage.";
    }
}
