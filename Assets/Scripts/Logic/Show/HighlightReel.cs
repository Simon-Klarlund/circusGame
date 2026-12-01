using System;
using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// Picks the clips of the highlight reel from the act's moments (#21, RP-4, RP-5). Moments by the same performer
    /// close together become one clip (a flip and its landing), a stunt and a fail in one clip is a "so close". The reel
    /// always tries to show the best stunt and the best fail, then fills up with the next best clips that don't overlap,
    /// at most <see cref="ReplayTuning.MaxClips"/>, and plays them in the order they happened.
    /// </summary>
    public static class HighlightReel
    {
        sealed class Event
        {
            public ulong Actor;
            public double First;
            public double Last;
            public float Score;
            public bool HasStunt;
            public ShowMoment BestStunt;
            public bool HasFail;
            public ShowMoment BestFail;

            public bool IsSoClose => HasStunt && HasFail;
            public float TotalScore => IsSoClose ? Score * ReplayTuning.SoCloseBonus : Score;
            public double WindowStart => First - ReplayTuning.PreSeconds;
            public double WindowEnd => Last + ReplayTuning.PostSeconds;

            /// <summary>The fail is the punchline of a "so close"; otherwise the bigger moment leads.</summary>
            public ShowMoment Headline => HasFail ? BestFail : BestStunt;

            public void Add(ShowMoment moment)
            {
                Last = Math.Max(Last, moment.Time);
                Score += moment.Score;
                if (moment.Kind == MomentKind.Fail)
                {
                    if (!HasFail || moment.Score > BestFail.Score)
                    {
                        BestFail = moment;
                    }

                    HasFail = true;
                }
                else
                {
                    if (!HasStunt || moment.Score > BestStunt.Score)
                    {
                        BestStunt = moment;
                    }

                    HasStunt = true;
                }
            }

            public bool Overlaps(Event other) => WindowStart < other.WindowEnd && other.WindowStart < WindowEnd;
        }

        /// <summary>How funny a fail is for the reel, in the same units as a stunt's hype (RP-5). Big falls lead.</summary>
        public static float FailWeight(FailType fail)
        {
            switch (fail)
            {
                case FailType.LadderFell: return 9f;
                case FailType.StageCollapsed: return 9f;
                case FailType.LandedBadly: return 7f;
                case FailType.FellDown: return 6f;
                case FailType.HitByProp: return 6f;
                case FailType.MissedBeard: return 5f;
                case FailType.BowedWrong: return 5f;
                case FailType.Coughed: return 4f;
                case FailType.LadderNotPlaced: return 2f;
                default: return 3f;
            }
        }

        /// <summary>True if a moment can be in the reel at all: every fail, and stunts worth enough hype.</summary>
        public static bool Qualifies(ShowMoment moment) =>
            moment.Kind == MomentKind.Fail || moment.Score >= ReplayTuning.MinStuntScore;

        /// <summary>Fills <paramref name="results"/> with the reel's clips in time order. Empty when nothing qualifies.</summary>
        public static void Pick(IReadOnlyList<ShowMoment> moments, List<HighlightClip> results)
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();
            if (moments == null || moments.Count == 0)
            {
                return;
            }

            var sorted = new List<ShowMoment>(moments.Count);
            foreach (var moment in moments)
            {
                if (Qualifies(moment))
                {
                    sorted.Add(moment);
                }
            }

            // A stable sort by time, so equal times keep the order the host saw them in.
            var order = new List<int>(sorted.Count);
            for (var i = 0; i < sorted.Count; i++)
            {
                order.Add(i);
            }

            order.Sort((a, b) =>
            {
                var byTime = sorted[a].Time.CompareTo(sorted[b].Time);
                return byTime != 0 ? byTime : a.CompareTo(b);
            });

            var events = Group(order, sorted);
            var chosen = new List<Event>();

            var bestStunt = Best(events, chosen, e => e.HasStunt && !e.HasFail);
            if (bestStunt != null)
            {
                chosen.Add(bestStunt);
            }

            var bestFail = Best(events, chosen, e => e.HasFail && !e.HasStunt);
            if (bestFail != null)
            {
                chosen.Add(bestFail);
            }

            while (chosen.Count < ReplayTuning.MaxClips)
            {
                var next = Best(events, chosen, e => true);
                if (next == null)
                {
                    break;
                }

                chosen.Add(next);
            }

            chosen.Sort((a, b) => a.First.CompareTo(b.First));
            foreach (var e in chosen)
            {
                var tag = ReferenceEquals(e, bestStunt) ? ClipTag.BestStunt
                    : ReferenceEquals(e, bestFail) ? ClipTag.BestFail
                    : e.IsSoClose ? ClipTag.SoClose
                    : e.HasFail ? ClipTag.Fail
                    : ClipTag.Stunt;
                var headline = e.Headline;
                results.Add(new HighlightClip(tag, e.Actor, e.WindowStart, e.WindowEnd, headline.Time, e.HasStunt,
                    e.HasStunt ? e.BestStunt.Trick : default, e.HasFail, e.HasFail ? e.BestFail.Fail : default, e.TotalScore,
                    headline.FocusX, headline.FocusY, headline.FocusZ));
            }
        }

        static List<Event> Group(List<int> order, List<ShowMoment> moments)
        {
            var events = new List<Event>();
            foreach (var index in order)
            {
                var moment = moments[index];
                Event target = null;
                for (var i = events.Count - 1; i >= 0; i--)
                {
                    var e = events[i];
                    // Different performers interleave, so look past other actors' events for this actor's last one.
                    if (e.Actor == moment.Actor && moment.Time - e.Last <= ReplayTuning.MergeSeconds &&
                        moment.Time - e.First <= ReplayTuning.MaxEventSeconds)
                    {
                        target = e;
                        break;
                    }
                }

                if (target == null)
                {
                    target = new Event { Actor = moment.Actor, First = moment.Time, Last = moment.Time };
                    events.Add(target);
                }

                target.Add(moment);
            }

            return events;
        }

        /// <summary>The highest-scoring event that matches and overlaps nothing chosen; the earlier one wins a tie.</summary>
        static Event Best(List<Event> events, List<Event> chosen, Func<Event, bool> match)
        {
            Event best = null;
            foreach (var e in events)
            {
                if (!match(e) || chosen.Contains(e) || OverlapsAny(e, chosen))
                {
                    continue;
                }

                if (best == null || e.TotalScore > best.TotalScore)
                {
                    best = e;
                }
            }

            return best;
        }

        static bool OverlapsAny(Event e, List<Event> chosen)
        {
            foreach (var other in chosen)
            {
                if (e.Overlaps(other))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
