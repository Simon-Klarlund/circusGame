using CircusGame.Lot;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class LotSetupTests
    {
        static LotSetup Packed()
        {
            var lot = new LotSetup();
            lot.Pack();
            return lot;
        }

        [Test]
        public void NewLotStandsReady()
        {
            var lot = new LotSetup();
            Assert.IsFalse(lot.IsActive);
            Assert.IsTrue(lot.TentUp);
            Assert.AreEqual(LotStep.Done, lot.Step);
            Assert.IsNull(lot.NextOnTruck());
        }

        [Test]
        public void PackedLotStartsWithTheTent()
        {
            var lot = Packed();
            Assert.AreEqual(LotStep.CarryTent, lot.Step);
            Assert.AreEqual(LotItem.Tent, lot.NextOnTruck());
            Assert.AreEqual(LotResult.TentFirst, lot.TryPickUp(1, LotItem.Mirror));
        }

        [Test]
        public void OneItemAtATime()
        {
            var lot = Packed();
            Assert.AreEqual(LotResult.Ok, lot.TryPickUp(1, LotItem.Tent));
            Assert.AreEqual(LotResult.NotOnTruck, lot.TryPickUp(2, LotItem.Tent));
            Assert.AreEqual(LotItem.Tent, lot.CarriedBy(1));
            Assert.AreEqual(1UL, lot.CarrierOf(LotItem.Tent));
        }

        [Test]
        public void TentOnlyGoesOnItsSpot()
        {
            var lot = Packed();
            lot.TryPickUp(1, LotItem.Tent);
            Assert.AreEqual(LotResult.WrongPlace, lot.TryPutDown(1, LotPlace.PrepRoom));
            Assert.AreEqual(LotResult.Ok, lot.TryPutDown(1, LotPlace.TentSpot));
            Assert.AreEqual(LotStep.RaiseTent, lot.Step);
            Assert.IsNull(lot.CarriedBy(1));
        }

        [Test]
        public void MoreHandsRaiseFaster()
        {
            var lot = Packed();
            Assert.AreEqual(0f, lot.RaiseRate(0));
            Assert.Greater(lot.RaiseRate(2), lot.RaiseRate(1));
            Assert.AreEqual(lot.RaiseRate(4), lot.RaiseRate(6), 1e-6f);
            Assert.AreEqual(1f / lot.Tuning.TentRaiseSeconds, lot.RaiseRate(1), 1e-6f);
        }

        [Test]
        public void TentCantBeRaisedBeforeItIsOnTheSpot()
        {
            var lot = Packed();
            Assert.IsFalse(lot.Raise(4, 100f));
            Assert.AreEqual(0f, lot.TentProgress);
        }

        [Test]
        public void RaisingFinishesTheTentOnce()
        {
            var lot = Packed();
            lot.TryPickUp(1, LotItem.Tent);
            lot.TryPutDown(1, LotPlace.TentSpot);
            Assert.IsFalse(lot.Raise(1, lot.Tuning.TentRaiseSeconds * 0.5f));
            Assert.AreEqual(0.5f, lot.TentProgress, 1e-4f);
            Assert.IsTrue(lot.Raise(1, lot.Tuning.TentRaiseSeconds));
            Assert.IsTrue(lot.TentUp);
            Assert.IsFalse(lot.Raise(1, 1f));
            Assert.AreEqual(LotStep.UnpackGear, lot.Step);
            Assert.AreEqual(LotItem.Ring, lot.NextOnTruck());
        }

        [Test]
        public void UnpackingAllGearFinishesTheLot()
        {
            var lot = Packed();
            lot.TryPickUp(1, LotItem.Tent);
            lot.TryPutDown(1, LotPlace.TentSpot);
            lot.Raise(4, 100f);
            foreach (var item in LotSetup.Gear)
            {
                Assert.IsTrue(lot.IsActive);
                Assert.AreEqual(LotResult.Ok, lot.TryPickUp(2, item));
                Assert.AreEqual(LotResult.WrongPlace, lot.TryPutDown(2, LotPlace.TentSpot));
                var other = LotSetup.PlaceFor(item) == LotPlace.PrepRoom ? LotPlace.BigTop : LotPlace.PrepRoom;
                Assert.AreEqual(LotResult.WrongPlace, lot.TryPutDown(2, other));
                Assert.AreEqual(LotResult.Ok, lot.TryPutDown(2, LotSetup.PlaceFor(item)));
            }

            Assert.IsFalse(lot.IsActive);
            Assert.AreEqual(LotStep.Done, lot.Step);
            Assert.AreEqual(LotSetup.Gear.Length, lot.GearPlaced);
        }

        [Test]
        public void RingAndBenchesGoInTheBigTopAndTheBoothByTheEntrance()
        {
            Assert.AreEqual(LotPlace.BigTop, LotSetup.PlaceFor(LotItem.Ring));
            Assert.AreEqual(LotPlace.BigTop, LotSetup.PlaceFor(LotItem.Benches));
            Assert.AreEqual(LotPlace.Entrance, LotSetup.PlaceFor(LotItem.TicketBooth));
            Assert.AreEqual(LotPlace.PrepRoom, LotSetup.PlaceFor(LotItem.Mirror));
            Assert.AreEqual(LotSetup.ItemCount - 1, LotSetup.Gear.Length, "every item but the tent is gear");
        }

        [Test]
        public void LeavingPlayerDropsTheItemOnTheTruck()
        {
            var lot = Packed();
            lot.TryPickUp(3, LotItem.Tent);
            Assert.IsTrue(lot.DropCarried(3));
            Assert.AreEqual(LotItemState.OnTruck, lot.StateOf(LotItem.Tent));
            Assert.IsFalse(lot.DropCarried(3));
        }

        [Test]
        public void ClientCopyMatchesHost()
        {
            var host = Packed();
            host.TryPickUp(5, LotItem.Tent);
            var client = new LotSetup();
            var states = new LotItemState[LotSetup.ItemCount];
            var carriers = new ulong[LotSetup.ItemCount];
            for (var i = 0; i < LotSetup.ItemCount; i++)
            {
                states[i] = host.StateOf((LotItem)i);
                carriers[i] = host.CarrierOf((LotItem)i);
            }

            client.SetState(host.IsActive, host.TentProgress, states, carriers);
            Assert.AreEqual(LotStep.CarryTent, client.Step);
            Assert.AreEqual(LotItem.Tent, client.CarriedBy(5));
        }
    }
}
