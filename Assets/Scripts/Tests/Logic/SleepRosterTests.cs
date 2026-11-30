using CircusGame.DayNight;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class SleepRosterTests
    {
        [Test]
        public void SoloPlayerAsleepSkipsTheNight()
        {
            var roster = new SleepRoster();
            roster.Set(0, true);

            Assert.IsTrue(roster.EveryoneAsleep(new ulong[] { 0 }));
        }

        [Test]
        public void NightIsNotSkippedUntilEveryPlayerSleeps()
        {
            var roster = new SleepRoster();
            var players = new ulong[] { 0, 3 };

            roster.Set(0, true);
            Assert.IsFalse(roster.EveryoneAsleep(players));
            Assert.AreEqual(1, roster.CountAsleep(players));

            roster.Set(3, true);
            Assert.IsTrue(roster.EveryoneAsleep(players));
        }

        [Test]
        public void WakingUpAgainCancelsTheSkip()
        {
            var roster = new SleepRoster();
            var players = new ulong[] { 0, 1 };
            roster.Set(0, true);
            roster.Set(1, true);

            Assert.IsTrue(roster.Set(1, false));
            Assert.IsFalse(roster.EveryoneAsleep(players));
        }

        [Test]
        public void SetReportsOnlyRealChanges()
        {
            var roster = new SleepRoster();

            Assert.IsTrue(roster.Set(2, true));
            Assert.IsFalse(roster.Set(2, true));
            Assert.IsTrue(roster.Set(2, false));
            Assert.IsFalse(roster.Set(2, false));
        }

        [Test]
        public void LeavingPlayerNoLongerBlocksTheSkip()
        {
            var roster = new SleepRoster();
            roster.Set(0, true);

            // Player 1 was awake and leaves; the host alone is asleep.
            Assert.IsFalse(roster.EveryoneAsleep(new ulong[] { 0, 1 }));
            Assert.IsTrue(roster.EveryoneAsleep(new ulong[] { 0 }));
        }

        [Test]
        public void DisconnectedSleepersDoNotCount()
        {
            var roster = new SleepRoster();
            roster.Set(7, true);

            Assert.AreEqual(0, roster.CountAsleep(new ulong[] { 0 }));
            Assert.IsFalse(roster.EveryoneAsleep(new ulong[] { 0 }));
        }

        [Test]
        public void NobodyConnectedNeverCountsAsEveryoneAsleep()
        {
            Assert.IsFalse(new SleepRoster().EveryoneAsleep(new ulong[0]));
        }

        [Test]
        public void ClearWakesEveryone()
        {
            var roster = new SleepRoster();
            roster.Set(0, true);
            roster.Set(1, true);

            roster.Clear();

            Assert.AreEqual(0, roster.Count);
            Assert.IsFalse(roster.IsAsleep(0));
        }
    }
}
