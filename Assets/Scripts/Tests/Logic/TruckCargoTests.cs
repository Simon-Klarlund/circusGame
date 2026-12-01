using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class TruckCargoTests
    {
        [Test]
        public void HoldsGoodsUpToTheCapacity()
        {
            var cargo = new TruckCargo(2);

            Assert.IsTrue(cargo.TryAdd(CargoGood.PaperCrate));
            Assert.IsTrue(cargo.TryAdd(CargoGood.Ladder));
            Assert.IsTrue(cargo.IsFull);
            Assert.IsFalse(cargo.TryAdd(CargoGood.PaperCrate));
            Assert.AreEqual(1, cargo.CountOf(CargoGood.PaperCrate));
            Assert.AreEqual(0, cargo.SlotsFree);
        }

        [Test]
        public void RemoveOnlyWhatIsThere()
        {
            var cargo = new TruckCargo(4);
            cargo.TryAdd(CargoGood.PaperCrate);

            Assert.IsFalse(cargo.TryRemove(CargoGood.Ladder));
            Assert.IsTrue(cargo.TryRemove(CargoGood.PaperCrate));
            Assert.IsFalse(cargo.TryRemove(CargoGood.PaperCrate));
            Assert.IsFalse(cargo.TryAdd(CargoGood.None));
        }

        [Test]
        public void LaddersRideAlongAsFarAsThereIsRoom()
        {
            var cargo = new TruckCargo(2);
            cargo.TryAdd(CargoGood.PaperCrate);

            Assert.AreEqual(1, cargo.EnsureAtLeast(CargoGood.Ladder, 2));
            Assert.AreEqual(1, cargo.CountOf(CargoGood.Ladder));
            Assert.AreEqual(0, cargo.EnsureAtLeast(CargoGood.Ladder, 2));
        }

        [Test]
        public void BiggerTruckHasMoreSlotsAndKeepsTheGoods()
        {
            var levels = new TruckLevels();
            var cargo = new TruckCargo(levels.Current.CargoSlots);
            cargo.TryAdd(CargoGood.PaperCrate);

            levels.TryLevelUp();
            cargo.SetCapacity(levels.Current.CargoSlots);

            Assert.AreEqual(TruckStyleTuning.Level1CargoSlots, levels.Get(1).CargoSlots);
            Assert.AreEqual(TruckStyleTuning.Level2CargoSlots, cargo.Capacity);
            Assert.Greater(levels.Get(2).CargoSlots, levels.Get(1).CargoSlots);
            Assert.AreEqual(1, cargo.CountOf(CargoGood.PaperCrate));
        }

        [Test]
        public void ShrinkingKeepsWhatIsInside()
        {
            var cargo = new TruckCargo(4);
            cargo.EnsureAtLeast(CargoGood.PaperCrate, 3);
            cargo.SetCapacity(2);

            Assert.AreEqual(3, cargo.Count);
            Assert.IsTrue(cargo.IsFull);
            Assert.AreEqual(0, cargo.SlotsFree);
        }

        [Test]
        public void CargoIsNeverIllegalAndSeparateFromTheHiddenCrate()
        {
            var stash = new TruckStash();
            var cargo = new TruckCargo();

            Assert.IsFalse(TruckCargo.IsIllegal);
            cargo.TryAdd(CargoGood.PaperCrate);
            Assert.AreEqual(0, stash.Count);
        }

        [Test]
        public void ClientCopiesTheServerState()
        {
            var cargo = new TruckCargo();
            cargo.Load(8, 3, 2);

            Assert.AreEqual(8, cargo.Capacity);
            Assert.AreEqual(5, cargo.Count);
            Assert.AreEqual(2, cargo.CountOf(CargoGood.Ladder));
        }

        [Test]
        public void BedReachIsBesideOrBehindTheBed()
        {
            Assert.IsTrue(TruckCargo.IsNearBed(2.3f, 0f, -1f));
            Assert.IsTrue(TruckCargo.IsNearBed(0f, 0f, -5.8f));
            Assert.IsFalse(TruckCargo.IsNearBed(0f, 0f, 6f));
            Assert.IsFalse(TruckCargo.IsNearBed(9f, 0f, -1f));
        }
    }
}
