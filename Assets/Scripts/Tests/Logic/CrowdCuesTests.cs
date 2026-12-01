using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class CrowdCuesTests
    {
        [Test]
        public void WaveOnlyWhenCrossingTheOvationBandOnce()
        {
            Assert.IsTrue(CrowdCues.ShouldWave(84f, 86f, false));
            Assert.IsFalse(CrowdCues.ShouldWave(84f, 86f, true));
            Assert.IsFalse(CrowdCues.ShouldWave(86f, 90f, false));
            Assert.IsFalse(CrowdCues.ShouldWave(70f, 80f, false));
        }

        [Test]
        public void NastyFallsMakeSomeoneFaint()
        {
            Assert.IsTrue(CrowdCues.Faints(FailType.StageCollapsed));
            Assert.IsTrue(CrowdCues.Faints(FailType.LandedBadly));
            Assert.IsFalse(CrowdCues.Faints(FailType.Coughed));
            Assert.IsFalse(CrowdCues.Faints(FailType.BowedWrong));
        }

        [Test]
        public void EncoreNeedsAGreatSuccessfulShow()
        {
            Assert.IsTrue(CrowdCues.ShouldEncore(true, 4));
            Assert.IsTrue(CrowdCues.ShouldEncore(true, 5));
            Assert.IsFalse(CrowdCues.ShouldEncore(true, 3));
            Assert.IsFalse(CrowdCues.ShouldEncore(false, 5));
        }

        [Test]
        public void ChantCountsInEnglish()
        {
            Assert.IsFalse(CrowdCues.Chants(1));
            Assert.IsTrue(CrowdCues.Chants(2));
            Assert.AreEqual("One! Two! Three!", CrowdCues.ChantLine(3));
            Assert.AreEqual("12!", CrowdCues.ChantLine(12));
            Assert.AreEqual(string.Empty, CrowdCues.ChantLine(0));
        }

        [Test]
        public void CombosGetWhistles()
        {
            Assert.IsTrue(CrowdCues.Whistles(TrickType.Cannonball));
            Assert.IsFalse(CrowdCues.Whistles(TrickType.Flip));
        }
    }
}
