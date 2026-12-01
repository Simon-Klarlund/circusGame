using System;
using CircusGame.Night;
using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TruckStashTests
    {
        static NightItem Pack(Additive additive = Additive.None, int quality = 50) =>
            new NightItem(NightItemKind.Pack, additive, quality, 10);

        [Test]
        public void FirstTruckHoldsSixPacks()
        {
            var stash = new TruckStash();

            Assert.AreEqual(6, stash.Capacity);
            Assert.AreEqual(0, stash.Count);
            Assert.IsFalse(stash.IsFull);
            Assert.IsFalse(stash.IsUpgraded);
        }

        [Test]
        public void TakesPacksUntilFull()
        {
            var stash = new TruckStash();
            for (var i = 0; i < 6; i++)
            {
                Assert.IsTrue(stash.TryAdd(Pack()), $"pack {i + 1}");
            }

            Assert.IsTrue(stash.IsFull);
            Assert.IsFalse(stash.TryAdd(Pack()));
            Assert.AreEqual(6, stash.Count);
        }

        [Test]
        public void OnlyPacksGoIn()
        {
            var stash = new TruckStash();

            Assert.IsFalse(stash.TryAdd(new NightItem(NightItemKind.Cigarette, Additive.Chili, 80)));
            Assert.IsFalse(stash.TryAdd(new NightItem(NightItemKind.DriedTobacco)));
            Assert.IsFalse(stash.TryAdd(NightItem.Empty));
            Assert.AreEqual(0, stash.Count);
        }

        [Test]
        public void UpgradeGivesTenOnce()
        {
            var stash = new TruckStash();

            Assert.IsTrue(stash.TryUpgrade());
            Assert.AreEqual(10, stash.Capacity);
            Assert.IsTrue(stash.IsUpgraded);
            Assert.IsFalse(stash.TryUpgrade(), "the upgrade can only be bought once");
            Assert.AreEqual(10, stash.Capacity);
        }

        [Test]
        public void UpgradeMakesRoomInAFullCrate()
        {
            var stash = new TruckStash();
            for (var i = 0; i < 6; i++)
            {
                stash.TryAdd(Pack());
            }

            stash.TryUpgrade();

            Assert.IsFalse(stash.IsFull);
            Assert.IsTrue(stash.TryAdd(Pack()));
        }

        [Test]
        public void TakeLastReturnsTheNewestPack()
        {
            var stash = new TruckStash();
            stash.TryAdd(Pack(Additive.Cherry));
            stash.TryAdd(Pack(Additive.Chili));

            Assert.IsTrue(stash.TryTakeLast(out var pack));
            Assert.AreEqual(Additive.Chili, pack.Additive);
            Assert.AreEqual(1, stash.Count);
        }

        [Test]
        public void TakeByMatchFindsTheBlendACustomerWants()
        {
            var stash = new TruckStash();
            stash.TryAdd(Pack(Additive.Cherry, 90));
            stash.TryAdd(Pack(Additive.Chili));
            stash.TryAdd(Pack(Additive.None));

            Assert.IsTrue(stash.TryTake(p => p.Additive == Additive.Cherry, out var pack));
            Assert.AreEqual(90, pack.Quality);
            Assert.AreEqual(2, stash.Count);
            Assert.IsFalse(stash.TryTake(p => p.Additive == Additive.WizardDust, out var none));
            Assert.IsTrue(none.IsEmpty);
        }

        [Test]
        public void TakingFromAnEmptyCrateFails()
        {
            var stash = new TruckStash();

            Assert.IsFalse(stash.TryTakeLast(out var pack));
            Assert.IsTrue(pack.IsEmpty);
            Assert.IsFalse(stash.TryTakeAt(3, out _));
        }

        [Test]
        public void ChangedFiresOnEveryChange()
        {
            var stash = new TruckStash();
            var changes = 0;
            stash.Changed += () => changes++;

            stash.TryAdd(Pack());
            stash.TryTakeLast(out _);
            stash.TryUpgrade();
            stash.TryAdd(Pack());
            stash.Clear();
            Assert.AreEqual(5, changes);

            stash.TryTakeLast(out _);
            stash.TryUpgrade();
            stash.Clear();
            Assert.AreEqual(5, changes, "nothing changed, so nothing fires");
        }

        [Test]
        public void CapacityComesFromData()
        {
            var stash = new TruckStash(3, 4);

            Assert.AreEqual(3, stash.Capacity);
            stash.TryUpgrade();
            Assert.AreEqual(4, stash.Capacity);
            Assert.Throws<ArgumentOutOfRangeException>(() => new TruckStash(0));
            Assert.Throws<ArgumentNullException>(() => new TruckStash().TryTake(null, out _));
        }
    }
}
