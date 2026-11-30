using CircusGame.Stage;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class TrampolineBounceTests
    {
        [Test]
        public void FirstBounceUsesTheBaseSpeed()
        {
            var bounce = new TrampolineBounce();
            Assert.AreEqual(bounce.BaseSpeed, bounce.SpeedFor(0, false), 1e-4f);
        }

        [Test]
        public void ChainedBouncesGoHigherUpToTheCap()
        {
            var bounce = new TrampolineBounce();
            var previous = 0f;
            for (var chain = 0; chain <= bounce.MaxChain; chain++)
            {
                var speed = bounce.SpeedFor(chain, false);
                Assert.GreaterOrEqual(speed, previous);
                previous = speed;
            }

            Assert.AreEqual(bounce.MaxSpeed, bounce.SpeedFor(bounce.MaxChain, false), 1e-4f);
            Assert.AreEqual(bounce.MaxSpeed, bounce.SpeedFor(100, true), 1e-4f);
        }

        [Test]
        public void PumpingAddsABonus()
        {
            var bounce = new TrampolineBounce();
            Assert.AreEqual(bounce.SpeedFor(0, false) + bounce.PumpBonus, bounce.SpeedFor(0, true), 1e-4f);
        }

        [Test]
        public void NegativeChainCountsAsZero()
        {
            var bounce = new TrampolineBounce();
            Assert.AreEqual(bounce.SpeedFor(0, false), bounce.SpeedFor(-3, false), 1e-4f);
        }

        [Test]
        public void ChainGrowsOnTrampolineAndResetsElsewhere()
        {
            Assert.AreEqual(1, TrampolineBounce.NextChain(0, true));
            Assert.AreEqual(4, TrampolineBounce.NextChain(3, true));
            Assert.AreEqual(0, TrampolineBounce.NextChain(3, false));
        }

        [Test]
        public void HeightsAreSensible()
        {
            var bounce = new TrampolineBounce();
            // Player gravity is 20 m/s²: first bounce about 2 m, top bounce under 5 m (stage is 12 m high).
            Assert.AreEqual(2.0f, TrampolineBounce.HeightFor(bounce.BaseSpeed, 20f), 0.05f);
            Assert.Less(TrampolineBounce.HeightFor(bounce.MaxSpeed, 20f), 5f);
            Assert.AreEqual(0f, TrampolineBounce.HeightFor(10f, 0f));
        }
    }
}
