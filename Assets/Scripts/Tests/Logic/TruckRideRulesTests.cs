using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TruckRideRulesTests
    {
        [Test]
        public void ABeerLeavesACanToThrowOnce()
        {
            var rules = new TruckRideRules();
            Assert.IsFalse(rules.TryThrow(1), "nothing to throw yet");
            Assert.IsTrue(rules.TryDrink(1, 0));
            Assert.IsTrue(rules.HasCan(1));
            Assert.IsFalse(rules.TryDrink(1, 100), "hands full until the can is gone");
            Assert.IsTrue(rules.TryThrow(1));
            Assert.IsFalse(rules.TryThrow(1));
        }

        [Test]
        public void BeersAndSmokesTakeTheirTime()
        {
            var rules = new TruckRideRules();
            rules.TryDrink(1, 0);
            rules.TryThrow(1);
            Assert.IsFalse(rules.TryDrink(1, TruckRideRules.BeerSeconds - 0.1));
            Assert.IsTrue(rules.TryDrink(1, TruckRideRules.BeerSeconds));

            Assert.IsTrue(rules.TrySmoke(1, 0));
            Assert.IsFalse(rules.TrySmoke(1, TruckRideRules.SmokeSeconds - 0.1));
            Assert.IsTrue(rules.TrySmoke(1, TruckRideRules.SmokeSeconds));
        }

        [Test]
        public void ACanHitsACarOnlyInsideItsBox()
        {
            Assert.IsTrue(TruckRideRules.HitsCar(0f, 1f, 0f));
            Assert.IsTrue(TruckRideRules.HitsCar(1f, 0.5f, -2f));
            Assert.IsFalse(TruckRideRules.HitsCar(2f, 1f, 0f), "beside it");
            Assert.IsFalse(TruckRideRules.HitsCar(0f, 3f, 0f), "above it");
            Assert.IsFalse(TruckRideRules.HitsCar(0f, 1f, 3f), "ahead of it");
            Assert.IsFalse(TruckRideRules.HitsCar(0f, -0.5f, 0f), "under the road");
        }

        [Test]
        public void RidersAreSeparateAndForgetDropsTheCan()
        {
            var rules = new TruckRideRules();
            rules.TryDrink(1, 0);
            Assert.IsFalse(rules.HasCan(2));
            Assert.IsTrue(rules.TryDrink(2, 0));
            rules.Forget(1);
            Assert.IsFalse(rules.HasCan(1));
            Assert.IsTrue(rules.HasCan(2));
        }
    }
}
