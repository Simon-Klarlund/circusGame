using System;
using CircusGame.DayNight;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class DayNightClockTests
    {
        const double k_Minute = 60;

        [Test]
        public void DefaultIsTwentyMinuteDayAndTwentyMinuteNight()
        {
            var clock = new DayNightClock();

            Assert.AreEqual(20 * k_Minute, clock.DaySeconds);
            Assert.AreEqual(20 * k_Minute, clock.NightSeconds);
            Assert.AreEqual(40 * k_Minute, clock.CycleSeconds);
        }

        [Test]
        public void SessionStartsAtTheBeginningOfDayOne()
        {
            var state = new DayNightClock().Evaluate(0);

            Assert.AreEqual(1, state.DayNumber);
            Assert.AreEqual(DayPhase.Day, state.Phase);
            Assert.AreEqual(0, state.PhaseProgress, 1e-9);
            Assert.AreEqual(20 * k_Minute, state.SecondsLeftInPhase, 1e-9);
        }

        [Test]
        public void NightStartsAfterTwentyMinutesAndBelongsToTheSameDay()
        {
            var clock = new DayNightClock();

            var lateDay = clock.Evaluate(20 * k_Minute - 1);
            var night = clock.Evaluate(20 * k_Minute);

            Assert.AreEqual(DayPhase.Day, lateDay.Phase);
            Assert.AreEqual(1, lateDay.SecondsLeftInPhase, 1e-9);
            Assert.AreEqual(DayPhase.Night, night.Phase);
            Assert.AreEqual(1, night.DayNumber);
            Assert.AreEqual(20 * k_Minute, night.SecondsLeftInPhase, 1e-9);
        }

        [Test]
        public void DayTwoStartsAfterTheFirstNight()
        {
            var state = new DayNightClock().Evaluate(40 * k_Minute);

            Assert.AreEqual(2, state.DayNumber);
            Assert.AreEqual(DayPhase.Day, state.Phase);
        }

        [Test]
        public void ProgressAndTimeLeftFollowThePhase()
        {
            var clock = new DayNightClock(100, 50);

            var midDay = clock.Evaluate(50);
            var midNight = clock.Evaluate(125);

            Assert.AreEqual(0.5, midDay.PhaseProgress, 1e-9);
            Assert.AreEqual(50, midDay.SecondsLeftInPhase, 1e-9);
            Assert.AreEqual(DayPhase.Night, midNight.Phase);
            Assert.AreEqual(0.5, midNight.PhaseProgress, 1e-9);
            Assert.AreEqual(25, midNight.SecondsLeftInPhase, 1e-9);
        }

        [Test]
        public void NegativeOrInvalidTimeCountsAsTheStart()
        {
            var clock = new DayNightClock();

            Assert.AreEqual(1, clock.Evaluate(-5).DayNumber);
            Assert.AreEqual(DayPhase.Day, clock.Evaluate(double.NaN).Phase);
        }

        [Test]
        public void SkippingTheNightLandsOnTheNextMorning()
        {
            var clock = new DayNightClock();
            var elapsed = 33 * k_Minute + 17.25;

            var skip = clock.SecondsToSkipNight(elapsed);
            var after = clock.Evaluate(elapsed + skip);

            Assert.Greater(skip, 0);
            Assert.AreEqual(2, after.DayNumber);
            Assert.AreEqual(DayPhase.Day, after.Phase);
            Assert.Less(after.PhaseProgress, 0.001);
        }

        [Test]
        public void SkippingWorksOnLaterNightsToo()
        {
            var clock = new DayNightClock();
            var elapsed = 4 * 40 * k_Minute + 39 * k_Minute + 59.9;

            var after = clock.Evaluate(elapsed + clock.SecondsToSkipNight(elapsed));

            Assert.AreEqual(6, after.DayNumber);
            Assert.AreEqual(DayPhase.Day, after.Phase);
        }

        [Test]
        public void TheDayCannotBeSkipped()
        {
            Assert.AreEqual(0, new DayNightClock().SecondsToSkipNight(5 * k_Minute));
        }

        [Test]
        public void RejectsPhasesThatAreNotLongerThanZero()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayNightClock(0, 60));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayNightClock(60, -1));
        }

        [TestCase(0, "0:00")]
        [TestCase(0.2, "0:01")]
        [TestCase(59, "0:59")]
        [TestCase(60, "1:00")]
        [TestCase(1199.5, "20:00")]
        [TestCase(-3, "0:00")]
        public void FormatsTheCountdownAsMinutesAndSeconds(double seconds, string expected)
        {
            Assert.AreEqual(expected, DayNightClock.FormatCountdown(seconds));
        }

        [Test]
        public void HoldDayDoesNothingEarlyInTheDayOrAtNight()
        {
            var clock = new DayNightClock();

            Assert.AreEqual(0, clock.SecondsToHoldDay(5 * k_Minute, 210), 1e-9);
            Assert.AreEqual(0, clock.SecondsToHoldDay(25 * k_Minute, 210), 1e-9);
            Assert.AreEqual(0, clock.SecondsToHoldDay(19 * k_Minute, 0), 1e-9);
        }

        [Test]
        public void HoldDayPutsTheClockBackAboveTheHoldPoint()
        {
            var clock = new DayNightClock();
            var elapsed = 20 * k_Minute - 200; // 200 s left, hold point 210

            var back = clock.SecondsToHoldDay(elapsed, 210, 10);
            var held = clock.Evaluate(elapsed - back);

            Assert.AreEqual(DayPhase.Day, held.Phase);
            Assert.AreEqual(220, held.SecondsLeftInPhase, 1e-9);
        }

        [Test]
        public void HeldClockNeverReachesNight()
        {
            var clock = new DayNightClock();
            var elapsed = 19 * k_Minute;
            for (var i = 0; i < 20000; i++)
            {
                elapsed += 0.1;
                elapsed -= clock.SecondsToHoldDay(elapsed, 210, 10);
                Assert.AreEqual(DayPhase.Day, clock.Evaluate(elapsed).Phase);
            }
        }
    }
}
