using System;
using CircusGame.Night;
using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TruckLevelsTests
    {
        [Test]
        public void StartsAtLevelOneWithTheRustyTrucksCrate()
        {
            var levels = new TruckLevels();

            Assert.AreEqual(1, levels.Level);
            Assert.AreEqual(TruckStash.DefaultCapacity, levels.Current.StashCapacity);
            Assert.AreEqual(TruckStash.DefaultUpgradedCapacity, levels.Current.UpgradedStashCapacity);
            Assert.AreEqual(1f, levels.Current.TopSpeedScale);
            Assert.IsFalse(levels.CanLeaveBraila);
        }

        [Test]
        public void LevelTwoLetsYouLeaveBraila()
        {
            var levels = new TruckLevels();
            var changes = 0;
            levels.Changed += () => changes++;

            Assert.IsTrue(levels.TryLevelUp());
            Assert.AreEqual(2, levels.Level);
            Assert.IsTrue(levels.CanLeaveBraila);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void LevelTwoCarriesMoreAndDrivesFaster()
        {
            var levels = new TruckLevels();
            var one = levels.Current;
            levels.TryLevelUp();
            var two = levels.Current;

            Assert.That(two.StashCapacity, Is.GreaterThan(one.StashCapacity));
            Assert.That(two.UpgradedStashCapacity, Is.GreaterThan(one.UpgradedStashCapacity));
            Assert.That(two.TopSpeedScale, Is.GreaterThan(one.TopSpeedScale));
        }

        [Test]
        public void LevelTwoIsTheTopInTheDemo()
        {
            var levels = new TruckLevels();
            levels.TryLevelUp();

            Assert.IsTrue(levels.IsMaxLevel);
            Assert.IsFalse(levels.TryLevelUp());
            Assert.AreEqual(2, levels.Level);
        }

        [Test]
        public void GetClampsToTheTable()
        {
            var levels = new TruckLevels();

            Assert.AreEqual(1, levels.Get(0).Level);
            Assert.AreEqual(2, levels.Get(9).Level);
        }

        [Test]
        public void NeedsAtLeastOneLevel()
        {
            Assert.Throws<ArgumentException>(() => new TruckLevels(new TruckLevelSpec[0]));
            Assert.Throws<ArgumentException>(() => new TruckLevels(null));
        }

        [Test]
        public void ABiggerTruckKeepsTheCrateUpgradeAndThePacks()
        {
            var stash = new TruckStash();
            stash.TryUpgrade();
            for (var i = 0; i < 10; i++)
            {
                stash.TryAdd(new NightItem(NightItemKind.Pack, Additive.None, 50, 10));
            }

            var two = TruckLevels.DemoLevels[1];
            stash.SetCapacities(two.StashCapacity, two.UpgradedStashCapacity);

            Assert.AreEqual(16, stash.Capacity);
            Assert.AreEqual(10, stash.Count);
            Assert.IsTrue(stash.IsUpgraded);
        }

        [Test]
        public void UpgradingTheCrateOnALevelTwoTruckGivesTheLevelTwoSize()
        {
            var stash = new TruckStash();
            var two = TruckLevels.DemoLevels[1];
            stash.SetCapacities(two.StashCapacity, two.UpgradedStashCapacity);

            Assert.AreEqual(12, stash.Capacity);
            stash.TryUpgrade();
            Assert.AreEqual(16, stash.Capacity);
        }
    }
}
