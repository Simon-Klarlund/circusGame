using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class RollQualityTests
    {
        [Test]
        public void APerfectRollOfAGoodBlendIsTopQuality()
        {
            var quality = RollQuality.Compute(90, 0.6f, 1f);

            Assert.AreEqual(98, quality);
            Assert.IsTrue(RollQuality.IsTopQuality(quality));
        }

        [Test]
        public void ASloppyRollFallsApart()
        {
            var quality = RollQuality.Compute(40, 0.2f, 0.1f);

            Assert.Less(quality, RollQuality.FallsApartBelow);
            Assert.IsTrue(RollQuality.FallsApart(quality));
        }

        [Test]
        public void TheBoundariesAre30And70()
        {
            Assert.IsTrue(RollQuality.FallsApart(29));
            Assert.IsFalse(RollQuality.FallsApart(30));
            Assert.IsFalse(RollQuality.IsTopQuality(69));
            Assert.IsTrue(RollQuality.IsTopQuality(70));
        }

        [Test]
        public void QualityStaysBetweenZeroAndHundred()
        {
            Assert.AreEqual(100, RollQuality.Compute(500, 0.6f, 5f));
            Assert.AreEqual(0, RollQuality.Compute(-50, 0f, -1f));
        }

        [Test]
        public void AmountScorePeaksInTheIdealRange()
        {
            Assert.AreEqual(0f, RollQuality.AmountScore(0.1f));
            Assert.AreEqual(1f, RollQuality.AmountScore(0.5f));
            Assert.AreEqual(0f, RollQuality.AmountScore(0.9f));
            Assert.Greater(RollQuality.AmountScore(0.4f), 0f);
            Assert.Less(RollQuality.AmountScore(0.4f), 1f);
        }
    }
}
