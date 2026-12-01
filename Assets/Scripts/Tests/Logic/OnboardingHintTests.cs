using System;
using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Onboarding;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class OnboardingHintTests
    {
        static HintTracker ShowingFirst(HintId id)
        {
            var tracker = new HintTracker();
            tracker.Request(id);
            tracker.Tick(0.01f);
            return tracker;
        }

        static void RunFor(HintTracker tracker, float seconds, HintId keepRequesting = HintId.None)
        {
            const float step = 0.25f;
            for (var t = 0f; t < seconds; t += step)
            {
                if (keepRequesting != HintId.None)
                {
                    tracker.Request(keepRequesting);
                }

                tracker.Tick(step);
            }
        }

        static List<HintId> Collect(HintSituation situation)
        {
            var hints = new List<HintId>();
            HintRules.Collect(situation, hints);
            return hints;
        }

        static HintSituation Day(int day = 1) => new HintSituation { InGame = true, DayNumber = day, SecondsLeftInPhase = 1000 };

        static HintSituation Night(int day = 1) =>
            new HintSituation { InGame = true, DayNumber = day, IsNight = true, FactoryOpen = true, SecondsLeftInPhase = 1000 };

        [Test]
        public void EveryHintHasText()
        {
            foreach (HintId id in Enum.GetValues(typeof(HintId)))
            {
                var text = HintCatalog.Get(id);
                if (id == HintId.None)
                {
                    Assert.IsNull(text);
                    continue;
                }

                Assert.IsNotNull(text, id.ToString());
                Assert.IsFalse(string.IsNullOrWhiteSpace(text.Title), id.ToString());
                Assert.IsFalse(string.IsNullOrWhiteSpace(text.Body), id.ToString());
            }
        }

        [Test]
        public void RequestedHintShowsAfterATick()
        {
            var tracker = new HintTracker();
            Assert.IsTrue(tracker.Request(HintId.Phone));
            Assert.AreEqual(HintId.None, tracker.Current);
            tracker.Tick(0.01f);
            Assert.AreEqual(HintId.Phone, tracker.Current);
            Assert.AreEqual(HintId.Phone, tracker.Visible);
        }

        [Test]
        public void DismissMarksSeenAndItNeverComesBack()
        {
            var tracker = ShowingFirst(HintId.Phone);
            Assert.IsTrue(tracker.Dismiss());
            Assert.IsTrue(tracker.IsSeen(HintId.Phone));
            Assert.AreEqual(HintId.None, tracker.Current);
            Assert.IsFalse(tracker.Request(HintId.Phone));
            RunFor(tracker, 10f);
            Assert.AreEqual(HintId.None, tracker.Current);
        }

        [Test]
        public void CardRunsOutAndCountsAsSeen()
        {
            var tracker = ShowingFirst(HintId.Sleep);
            RunFor(tracker, HintTuning.ShowSeconds + 0.5f);
            Assert.AreEqual(HintId.None, tracker.Current);
            Assert.IsTrue(tracker.IsSeen(HintId.Sleep));
        }

        [Test]
        public void NextHintWaitsForTheGap()
        {
            var tracker = ShowingFirst(HintId.NightFactory);
            tracker.Request(HintId.Crew);
            tracker.Dismiss();
            tracker.Request(HintId.Crew);
            tracker.Tick(0.5f);
            Assert.AreEqual(HintId.None, tracker.Current, "still in the gap");
            RunFor(tracker, HintTuning.GapSeconds + 0.5f, HintId.Crew);
            Assert.AreEqual(HintId.Crew, tracker.Current);
        }

        [Test]
        public void QueuedHintIsDroppedWhenItsMomentPasses()
        {
            var tracker = ShowingFirst(HintId.NightFactory);
            tracker.Request(HintId.Judge);
            RunFor(tracker, HintTuning.StaleSeconds + 1f, HintId.NightFactory);
            Assert.AreEqual(0, tracker.QueuedCount);
            Assert.IsFalse(tracker.IsSeen(HintId.Judge), "dropped, not seen, so it can come back");
        }

        [Test]
        public void PausedHidesTheCardAndStopsItsTimer()
        {
            var tracker = ShowingFirst(HintId.Phone);
            tracker.Paused = true;
            Assert.AreEqual(HintId.None, tracker.Visible);
            Assert.IsFalse(tracker.Dismiss(), "can't dismiss what isn't visible");
            RunFor(tracker, HintTuning.ShowSeconds * 2f, HintId.Phone);
            Assert.AreEqual(HintId.Phone, tracker.Current);
            Assert.IsFalse(tracker.IsSeen(HintId.Phone));
            tracker.Paused = false;
            Assert.AreEqual(HintId.Phone, tracker.Visible);
        }

        [Test]
        public void DisablingClearsEverythingAndIgnoresRequests()
        {
            var tracker = ShowingFirst(HintId.Phone);
            tracker.Request(HintId.ShowSignUp);
            var changes = 0;
            tracker.Changed += () => changes++;
            tracker.SetEnabled(false);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(HintId.None, tracker.Current);
            Assert.AreEqual(0, tracker.QueuedCount);
            Assert.IsFalse(tracker.Request(HintId.ShowSignUp));
        }

        [Test]
        public void ResetSeenTurnsHintsBackOn()
        {
            var tracker = ShowingFirst(HintId.Phone);
            tracker.Dismiss();
            tracker.SetEnabled(false);
            tracker.ResetSeen();
            Assert.IsTrue(tracker.Enabled);
            Assert.IsFalse(tracker.IsSeen(HintId.Phone));
            Assert.IsTrue(tracker.Request(HintId.Phone));
        }

        [Test]
        public void SeenSetRoundTripsAndSkipsJunk()
        {
            var tracker = ShowingFirst(HintId.Rolling);
            tracker.Dismiss();
            tracker.Request(HintId.Phone);
            RunFor(tracker, HintTuning.GapSeconds + 0.5f, HintId.Phone);
            tracker.Dismiss();
            Assert.AreEqual("1,9", tracker.SaveSeen());

            var loaded = new HintTracker(true, " 9, 1,abc,,0,999,-3 ");
            Assert.IsTrue(loaded.IsSeen(HintId.Rolling));
            Assert.IsTrue(loaded.IsSeen(HintId.Phone));
            Assert.AreEqual("1,9", loaded.SaveSeen());
        }

        [Test]
        public void TickIgnoresBadTime()
        {
            var tracker = ShowingFirst(HintId.Phone);
            tracker.Tick(float.NaN);
            tracker.Tick(float.PositiveInfinity);
            tracker.Tick(-5f);
            Assert.AreEqual(0f, tracker.Progress, 0.01f);
        }

        [Test]
        public void NothingOutsideAGameOrInJail()
        {
            CollectionAssert.IsEmpty(Collect(new HintSituation()));
            var jailed = Night();
            jailed.LocalJailed = true;
            CollectionAssert.IsEmpty(Collect(jailed));
        }

        [Test]
        public void DayHintsWaitForTheIntro()
        {
            var day = Day();
            day.IntroBusy = true;
            CollectionAssert.IsEmpty(Collect(day));
            day.IntroBusy = false;
            CollectionAssert.AreEqual(new[] { HintId.ShowSignUp, HintId.Phone }, Collect(day));
        }

        [Test]
        public void DebtAndWagesFromDayTwo()
        {
            var day = Day(2);
            day.HasDebt = true;
            day.HiredCrew = 1;
            day.IsHost = true;
            var hints = Collect(day);
            CollectionAssert.Contains(hints, HintId.Wages);
            CollectionAssert.Contains(hints, HintId.BaronDebt);

            day.IsHost = false;
            day.DebtFirstPaymentMade = true;
            hints = Collect(day);
            CollectionAssert.DoesNotContain(hints, HintId.Wages);
            CollectionAssert.DoesNotContain(hints, HintId.BaronDebt);

            var first = Day(1);
            first.HasDebt = true;
            CollectionAssert.DoesNotContain(Collect(first), HintId.BaronDebt);
        }

        [Test]
        public void ShowHintsFollowPhaseAndRole()
        {
            var show = Day();
            show.ShowRunning = true;
            show.ShowPhase = ShowPhase.PrepRoom;
            show.LocalRole = PerformerRole.Performer;
            CollectionAssert.AreEqual(new[] { HintId.PrepRoom }, Collect(show));

            show.ShowPhase = ShowPhase.Act;
            CollectionAssert.AreEqual(new[] { HintId.Performer }, Collect(show));
            show.LocalRole = PerformerRole.Judge;
            CollectionAssert.AreEqual(new[] { HintId.Judge }, Collect(show));
            show.LocalRole = PerformerRole.None;
            CollectionAssert.IsEmpty(Collect(show));

            show.ShowPhase = ShowPhase.Results;
            CollectionAssert.AreEqual(new[] { HintId.ShowResults }, Collect(show));
        }

        [Test]
        public void NightHintsFollowWhatYouHold()
        {
            var night = Night();
            night.HiredCrew = 1;
            CollectionAssert.AreEqual(new[] { HintId.NightFactory, HintId.Crew }, Collect(night));

            night.Held = NightItemKind.Blend;
            Assert.AreEqual(HintId.Blending, Collect(night)[0]);
            night.Held = NightItemKind.Pack;
            Assert.AreEqual(HintId.Selling, Collect(night)[0]);

            night.Rolling = true;
            CollectionAssert.AreEqual(new[] { HintId.Rolling }, Collect(night));
        }

        [Test]
        public void SleepAndBearHints()
        {
            var night = Night();
            CollectionAssert.DoesNotContain(Collect(night), HintId.Sleep);
            night.SecondsLeftInPhase = HintRules.SleepHintSeconds - 1;
            CollectionAssert.Contains(Collect(night), HintId.Sleep);

            night.BearActive = true;
            Assert.AreEqual(HintId.PoliceBear, Collect(night)[0]);
            var day = Day();
            day.BearActive = true;
            CollectionAssert.DoesNotContain(Collect(day), HintId.PoliceBear);
        }
    }
}
