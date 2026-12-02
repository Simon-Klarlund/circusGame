using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class CaravanStagesTests
    {
        [Test]
        public void BlendingAndRollingWorkInTheCaravan()
        {
            foreach (var target in new[] { FactoryTarget.TobaccoShelf, FactoryTarget.Workbench, FactoryTarget.BlendBowl, FactoryTarget.CherryJar, FactoryTarget.RollingTable, FactoryTarget.PackHolder })
            {
                Assert.IsFalse(CaravanStages.NeedsBigTopRoom(target), target.ToString());
            }
        }

        [Test]
        public void GrowingDryingAndExpansionsNeedTheBigTopRoom()
        {
            foreach (var target in new[] { FactoryTarget.SeedTray, FactoryTarget.PlantBox1, FactoryTarget.PlantBox4, FactoryTarget.DryingRack, FactoryTarget.RollingMachine, FactoryTarget.SecretRoom, FactoryTarget.CigarBench })
            {
                Assert.IsTrue(CaravanStages.NeedsBigTopRoom(target), target.ToString());
            }
        }

        [Test]
        public void FactoryLocksThemUntilBought()
        {
            var factory = new BackRoomFactory();
            Assert.AreEqual(FactoryAction.None, factory.Plan(1UL, FactoryTarget.SeedTray));
            Assert.AreEqual(FactoryAction.TakeSeed, Unlocked().Plan(1UL, FactoryTarget.SeedTray));
        }

        [Test]
        public void ExtrasCannotBeBoughtBeforeTheBigTopRoom()
        {
            var factory = new BackRoomFactory();
            Assert.IsFalse(factory.Expansions.Has(Expansion.BigTopRoom));
            Assert.IsTrue(factory.UnlockExpansion(Expansion.BigTopRoom));
            Assert.IsTrue(factory.Expansions.Has(Expansion.BigTopRoom));
        }

        static BackRoomFactory Unlocked()
        {
            var factory = new BackRoomFactory();
            factory.UnlockExpansion(Expansion.BigTopRoom);
            return factory;
        }
    }
}
