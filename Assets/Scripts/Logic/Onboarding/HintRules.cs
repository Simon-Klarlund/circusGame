using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Show;

namespace CircusGame.Onboarding
{
    /// <summary>When each onboarding hint applies (OB-4). Engine-free so the rules are tested without Unity.</summary>
    public static class HintRules
    {
        /// <summary>The sleep hint waits for the last part of the night, so it doesn't crowd the first hints.</summary>
        public const double SleepHintSeconds = 300.0;

        /// <summary>Adds every hint that applies in <paramref name="s"/> to <paramref name="into"/>, most urgent first.</summary>
        public static void Collect(in HintSituation s, List<HintId> into)
        {
            into.Clear();
            if (!s.InGame || s.LocalJailed)
            {
                return;
            }

            if (s.BearActive && s.IsNight)
            {
                into.Add(HintId.PoliceBear);
            }

            if (s.ShowRunning)
            {
                CollectShow(s, into);
                return;
            }

            if (s.IsNight)
            {
                CollectNight(s, into);
                return;
            }

            if (s.IntroBusy)
            {
                return;
            }

            into.Add(HintId.ShowSignUp);
            into.Add(HintId.Phone);
            if (s.DayNumber >= 2)
            {
                if (s.HiredCrew > 0 && s.IsHost)
                {
                    into.Add(HintId.Wages);
                }

                if (s.HasDebt && !s.DebtFirstPaymentMade)
                {
                    into.Add(HintId.BaronDebt);
                }
            }
        }

        static void CollectShow(in HintSituation s, List<HintId> into)
        {
            switch (s.ShowPhase)
            {
                case ShowPhase.PrepRoom:
                    if (s.LocalRole == PerformerRole.Performer)
                    {
                        into.Add(HintId.PrepRoom);
                    }

                    break;
                case ShowPhase.Act:
                    if (s.LocalRole == PerformerRole.Performer)
                    {
                        into.Add(HintId.Performer);
                    }
                    else if (s.LocalRole == PerformerRole.Judge)
                    {
                        into.Add(HintId.Judge);
                    }

                    break;
                case ShowPhase.Results:
                    into.Add(HintId.ShowResults);
                    break;
            }
        }

        static void CollectNight(in HintSituation s, List<HintId> into)
        {
            if (s.Rolling)
            {
                into.Add(HintId.Rolling);
                return;
            }

            switch (s.Held)
            {
                case NightItemKind.DriedTobacco:
                case NightItemKind.Blend:
                    into.Add(HintId.Blending);
                    break;
                case NightItemKind.Pack:
                    into.Add(HintId.Selling);
                    break;
            }

            if (s.FactoryOpen)
            {
                into.Add(HintId.NightFactory);
                if (s.HiredCrew > 0)
                {
                    into.Add(HintId.Crew);
                }
            }

            if (s.SecondsLeftInPhase <= SleepHintSeconds)
            {
                into.Add(HintId.Sleep);
            }
        }
    }
}
