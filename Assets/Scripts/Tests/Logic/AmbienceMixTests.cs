using CircusGame.Audio;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class AmbienceMixTests
    {
        [Test]
        public void MiddleOfDay_IsAllDay()
        {
            var (day, night) = AmbienceMix.Levels(false, 0.5);
            Assert.AreEqual(1f, day, 1e-4f);
            Assert.AreEqual(0f, night, 1e-4f);
        }

        [Test]
        public void MiddleOfNight_IsAllNight()
        {
            var (day, night) = AmbienceMix.Levels(true, 0.5);
            Assert.AreEqual(0f, day, 1e-4f);
            Assert.AreEqual(1f, night, 1e-4f);
        }

        [Test]
        public void DuskAndDawn_AreHalfAndHalf()
        {
            var (dayEnd, nightStart) = AmbienceMix.Levels(false, 1.0);
            Assert.AreEqual(0.5f, dayEnd, 1e-4f);
            Assert.AreEqual(0.5f, nightStart, 1e-4f);
            var (dayStart, nightEnd) = AmbienceMix.Levels(true, 1.0);
            Assert.AreEqual(0.5f, dayStart, 1e-4f);
            Assert.AreEqual(0.5f, nightEnd, 1e-4f);
        }

        [Test]
        public void LevelsAlwaysAddUpToOne()
        {
            for (var p = 0.0; p <= 1.0; p += 0.05)
            {
                var (day, night) = AmbienceMix.Levels(p > 0.7, p);
                Assert.AreEqual(1f, day + night, 1e-4f);
            }
        }

        [Test]
        public void OneShotDelay_StaysInRange()
        {
            Assert.AreEqual(AudioTuning.AmbienceOneShotMin, AmbienceMix.NextOneShotDelay(-1f));
            Assert.AreEqual(AudioTuning.AmbienceOneShotMax, AmbienceMix.NextOneShotDelay(2f));
        }
    }
}
