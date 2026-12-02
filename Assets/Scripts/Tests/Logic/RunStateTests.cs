using CircusGame.Coupling;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class RunStateTests
    {
        static RunState NewRun()
        {
            var run = new RunState(new CouplingTuning());
            run.StartDay(1);
            return run;
        }

        [Test]
        public void StartsOnDayOneWithNoShow()
        {
            var run = NewRun();
            Assert.AreEqual(1, run.DayNumber);
            Assert.IsFalse(run.ShowPlayedToday);
            Assert.AreEqual(1.0, run.Reputation, 1e-9);
            Assert.IsFalse(run.LaunderOpen);
        }

        [Test]
        public void OnlyOneShowADay()
        {
            var run = NewRun();
            Assert.IsTrue(run.TryRecordShow(3, true, 0, false));
            Assert.IsFalse(run.TryRecordShow(5, true, 0, false));
            Assert.AreEqual(3, run.ShowStars);
            Assert.AreEqual(ShowStartLock.AlreadyPlayed, run.StartLock(true, 900));
        }

        [Test]
        public void ShowSellsTicketsAtTheReputationItPlayedAt()
        {
            var run = NewRun();
            run.TryRecordShow(5, true, 0, false);

            // Played at 1 star: 9 of 24 seats, 90 lei, cap 180. The 5 stars count for tomorrow.
            Assert.AreEqual(24, run.Seats);
            Assert.AreEqual(9, run.Audience);
            Assert.AreEqual(90, run.TicketSalesLei);
            Assert.AreEqual(180, run.LaunderCap);
            Assert.AreEqual(5.0, run.Reputation, 1e-9);
        }

        [Test]
        public void FailedShowHasTheLowerCap()
        {
            var run = NewRun();
            run.TryRecordShow(1, false, 0, false);
            Assert.AreEqual(90, run.LaunderCap);
        }

        [Test]
        public void BenchesAndPostersSellMore()
        {
            var run = NewRun();
            run.TryRecordShow(3, true, 1, true);

            // Posters: played at 2 stars (55 %) on 30 seats = 16 people.
            Assert.AreEqual(30, run.Seats);
            Assert.AreEqual(16, run.Audience);
            Assert.AreEqual(160, run.TicketSalesLei);
        }

        [Test]
        public void ThePreShowCrowdIsTheAudienceCappedBySeats()
        {
            var run = NewRun();
            run.TryRecordShow(1, false, 0, false, 0.0, 7);
            Assert.AreEqual(7, run.Audience);
            Assert.AreEqual(70, run.TicketSalesLei);

            var packed = NewRun();
            packed.TryRecordShow(1, false, 0, false, 0.0, 500);
            Assert.AreEqual(packed.Seats, packed.Audience);
        }

        [Test]
        public void NewDayResetsTheShowAndTheCap()
        {
            var run = NewRun();
            run.TryRecordShow(4, true, 0, false);
            Assert.IsTrue(run.StartDay(2));

            Assert.AreEqual(2, run.DayNumber);
            Assert.IsFalse(run.ShowPlayedToday);
            Assert.AreEqual(0, run.TicketSalesLei);
            Assert.AreEqual(0, run.LaunderCap);
            Assert.AreEqual(4.0, run.Reputation, 1e-9);
            Assert.AreEqual(ShowStartLock.Open, run.StartLock(true, 900));
        }

        [Test]
        public void SameOrEarlierDayChangesNothing()
        {
            var run = NewRun();
            run.TryRecordShow(4, true, 0, false);
            Assert.IsFalse(run.StartDay(1));
            Assert.IsTrue(run.ShowPlayedToday);
        }

        [Test]
        public void DayWithoutShowCostsReputation()
        {
            var run = NewRun();
            run.TryRecordShow(4, true, 0, false);
            run.StartDay(2);
            run.StartDay(3);
            Assert.AreEqual(3.5, run.Reputation, 1e-9);
        }

        [Test]
        public void SkippedDaysCostReputationToo()
        {
            var run = NewRun();
            run.TryRecordShow(5, true, 0, false);
            run.StartDay(2);
            run.StartDay(4);

            // Day 2 and day 3 had no show.
            Assert.AreEqual(4.0, run.Reputation, 1e-9);
        }

        [Test]
        public void LaunderingUsesTheCapOnce()
        {
            var run = NewRun();
            run.TryRecordShow(3, true, 0, false);
            Assert.AreEqual(180, run.LaunderCap);

            Assert.AreEqual(100, run.Launder(100, 500));
            Assert.AreEqual(100, run.LaunderedToday);

            // The unused 80 lei of cap are lost.
            Assert.IsFalse(run.LaunderOpen);
            Assert.AreEqual(0, run.Launder(80, 500));
        }

        [Test]
        public void LaunderingNeverTakesMoreThanTheDirtyMoney()
        {
            var run = NewRun();
            run.TryRecordShow(3, true, 0, false);
            Assert.AreEqual(45, run.Launder(180, 45));
        }

        [Test]
        public void NightLosesTheUnusedCap()
        {
            var run = NewRun();
            run.TryRecordShow(3, true, 0, false);
            run.CloseLaunderWindow();
            Assert.IsFalse(run.LaunderOpen);
            Assert.AreEqual(0, run.Launder(100, 500));
        }

        [Test]
        public void StartShowLocksAtNightAndInTheLastThreeMinutes()
        {
            var run = NewRun();
            Assert.AreEqual(ShowStartLock.Open, run.StartLock(true, 181));
            Assert.AreEqual(ShowStartLock.TooLate, run.StartLock(true, 180));
            Assert.AreEqual(ShowStartLock.TooLate, run.StartLock(true, 10));
            Assert.AreEqual(ShowStartLock.Night, run.StartLock(false, 900));
        }

        [Test]
        public void SnapshotRoundTrips()
        {
            var run = NewRun();
            run.TryRecordShow(4, false, 2, false);
            var copy = new RunState(new CouplingTuning());
            copy.Restore(run.Snapshot());

            Assert.AreEqual(run.DayNumber, copy.DayNumber);
            Assert.AreEqual(run.ShowPlayedToday, copy.ShowPlayedToday);
            Assert.AreEqual(run.Reputation, copy.Reputation, 1e-9);
            Assert.AreEqual(run.TicketSalesLei, copy.TicketSalesLei);
            Assert.AreEqual(run.Audience, copy.Audience);
            Assert.AreEqual(run.Seats, copy.Seats);
            Assert.AreEqual(run.ShowSuccess, copy.ShowSuccess);
            Assert.AreEqual(run.ShowStars, copy.ShowStars);
            Assert.AreEqual(run.LaunderCap, copy.LaunderCap);
            Assert.AreEqual(run.LaunderedToday, copy.LaunderedToday);
        }

        [Test]
        public void LockTextsAreEnglishAndOpenHasNone()
        {
            Assert.IsNull(CouplingTexts.StartLockReason(ShowStartLock.Open));
            StringAssert.Contains("Today's show is done", CouplingTexts.StartLockReason(ShowStartLock.AlreadyPlayed));
        }

        [Test]
        public void FirstShowHoldsTheDayOnlyOnDayOneUntilAShowIsPlayed()
        {
            var run = NewRun();
            Assert.IsTrue(run.HoldsDayForFirstShow(true));
            Assert.IsFalse(run.HoldsDayForFirstShow(false));
            Assert.Greater(run.Tuning.FirstShowHoldSecondsBeforeNight, run.Tuning.ShowLockSecondsBeforeNight);

            run.TryRecordShow(3, true, 0, false);
            Assert.IsFalse(run.HoldsDayForFirstShow(true));

            run.StartDay(2);
            Assert.IsFalse(run.HoldsDayForFirstShow(true));
        }
    }
}
