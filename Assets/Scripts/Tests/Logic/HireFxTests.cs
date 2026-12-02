using CircusGame.Hire;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class HireFxTests
    {
        [Test]
        public void ParkFieldStaysThenFades()
        {
            Assert.AreEqual(1f, HireFx.ParkVisible(HirePhase.Pending, 99f));
            Assert.AreEqual(1f, HireFx.ParkVisible(HirePhase.Walking, 0f), 1e-4f);
            Assert.AreEqual(0f, HireFx.ParkVisible(HirePhase.Walking, HireTuning.ParkFadeSeconds));
            Assert.That(HireFx.ParkGlow(0.4f), Is.InRange(0.4f, 1f));
        }

        [Test]
        public void StefanHopsTwiceThenStandsStill()
        {
            Assert.AreEqual(0f, HireFx.HopHeight(0f), 1e-4f);
            Assert.AreEqual(HireTuning.HopHeight, HireFx.HopHeight(HireTuning.HopSeconds * 0.25f), 1e-4f);
            Assert.AreEqual(0f, HireFx.HopHeight(HireTuning.HopSeconds * 0.5f), 1e-3f);
            Assert.AreEqual(0f, HireFx.HopHeight(HireTuning.HopSeconds));
        }
    }
}
