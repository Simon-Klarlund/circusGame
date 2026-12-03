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

        /// <summary>The tent lies on its spot, spread out with all four pegs in.</summary>
        static void PegDown(LotSetup lot)
        {
            Assert.AreEqual(LotResult.Ok, lot.TryPickUp(1, LotItem.Tent));
            Assert.AreEqual(LotResult.Ok, lot.TryPutDown(1, LotPlace.TentSpot));
            Assert.IsTrue(lot.Spread(1, lot.Tuning.SpreadSeconds));
            for (var corner = 0; corner < LotSetup.PegCorners; corner++)
            {
                for (var hit = 0; hit < lot.Tuning.PegHitsNeeded; hit++)
                {
                    Assert.IsTrue(lot.TryHammerPeg(corner));
                }
            }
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
            Assert.AreEqual(LotStep.SpreadTent, lot.Step);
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
            PegDown(lot);
            Assert.AreEqual(LotStep.RaiseTent, lot.Step);
            Assert.IsFalse(lot.Raise(1, lot.Tuning.TentRaiseSeconds * 0.5f));
            Assert.AreEqual(0.5f, lot.TentProgress, 1e-4f);
            Assert.IsTrue(lot.Raise(1, lot.Tuning.TentRaiseSeconds));
            Assert.IsTrue(lot.TentUp);
            Assert.IsFalse(lot.Raise(1, 1f));
            Assert.AreEqual(LotStep.UnpackGear, lot.Step);
            Assert.AreEqual(LotItem.Ring, lot.NextOnTruck());
        }

        [Test]
        public void FoldedTentHasToBeSpreadBeforeAnythingElse()
        {
            var lot = Packed();
            lot.TryPickUp(1, LotItem.Tent);
            Assert.IsFalse(lot.Spread(4, 100f), "still in someone's arms");
            lot.TryPutDown(1, LotPlace.TentSpot);
            Assert.IsFalse(lot.TryHammerPeg(0), "pegs need the canvas spread first");
            Assert.IsFalse(lot.Raise(4, 100f));
            Assert.IsFalse(lot.Spread(1, lot.Tuning.SpreadSeconds * 0.5f));
            Assert.AreEqual(0.5f, lot.SpreadProgress, 1e-4f);
            Assert.AreEqual(LotStep.SpreadTent, lot.Step);
            Assert.IsTrue(lot.Spread(1, lot.Tuning.SpreadSeconds));
            Assert.IsFalse(lot.Spread(1, 1f), "finishes once");
            Assert.AreEqual(LotStep.DrivePegs, lot.Step);
        }

        [Test]
        public void MoreHandsSpreadFaster()
        {
            var one = Packed();
            one.TryPickUp(1, LotItem.Tent);
            one.TryPutDown(1, LotPlace.TentSpot);
            var four = Packed();
            four.TryPickUp(1, LotItem.Tent);
            four.TryPutDown(1, LotPlace.TentSpot);
            one.Spread(1, 1f);
            four.Spread(4, 1f);
            Assert.Greater(four.SpreadProgress, one.SpreadProgress);
        }

        [Test]
        public void EachCornerNeedsItsOwnKnocksAndAllFourBeforeTheRaise()
        {
            var lot = Packed();
            lot.TryPickUp(1, LotItem.Tent);
            lot.TryPutDown(1, LotPlace.TentSpot);
            lot.Spread(1, 100f);
            var needed = lot.Tuning.PegHitsNeeded;
            for (var corner = 0; corner < LotSetup.PegCorners; corner++)
            {
                Assert.AreEqual(LotStep.DrivePegs, lot.Step);
                Assert.AreEqual(corner, lot.PegsDriven);
                Assert.IsFalse(lot.Raise(4, 100f), "no raising with pegs missing");
                for (var hit = 1; hit <= needed; hit++)
                {
                    Assert.IsTrue(lot.TryHammerPeg(corner));
                    Assert.AreEqual(hit, lot.PegHits(corner));
                    Assert.AreEqual(hit / (float)needed, lot.PegDepth(corner), 1e-5f);
                }

                Assert.IsTrue(lot.PegDriven(corner));
                Assert.IsFalse(lot.TryHammerPeg(corner), "a driven peg takes no more");
            }

            Assert.AreEqual(LotStep.RaiseTent, lot.Step);
            Assert.IsFalse(lot.TryHammerPeg(0));
            Assert.IsFalse(lot.TryHammerPeg(LotSetup.PegCorners));
            Assert.IsFalse(lot.TryHammerPeg(-1));
        }

        [Test]
        public void CornersAreFourDifferentDiagonals()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (var corner = 0; corner < LotSetup.PegCorners; corner++)
            {
                LotSetup.CornerSigns(corner, out var x, out var z);
                Assert.AreEqual(1, System.Math.Abs(x));
                Assert.AreEqual(1, System.Math.Abs(z));
                seen.Add(x * 10 + z);
            }

            Assert.AreEqual(4, seen.Count);
        }

        [Test]
        public void RepackingResetsSpreadAndPegsAndAStandingLotIsPegged()
        {
            var lot = Packed();
            PegDown(lot);
            lot.Pack();
            Assert.AreEqual(0f, lot.SpreadProgress);
            Assert.AreEqual(0, lot.PegsDriven);
            Assert.AreEqual(LotStep.CarryTent, lot.Step);
            lot.CompleteAll();
            Assert.IsTrue(lot.TentSpread);
            Assert.AreEqual(LotSetup.PegCorners, lot.PegsDriven);
        }

        [Test]
        public void ClientCopyKeepsSpreadAndPegs()
        {
            var host = Packed();
            host.TryPickUp(1, LotItem.Tent);
            host.TryPutDown(1, LotPlace.TentSpot);
            host.Spread(1, 100f);
            host.TryHammerPeg(2);
            host.TryHammerPeg(2);
            var states = new LotItemState[LotSetup.ItemCount];
            var carriers = new ulong[LotSetup.ItemCount];
            for (var i = 0; i < LotSetup.ItemCount; i++)
            {
                states[i] = host.StateOf((LotItem)i);
            }

            var client = new LotSetup();
            client.SetState(true, 0f, states, carriers, host.SpreadProgress, new byte[] { 0, 0, 2, 0 });
            Assert.AreEqual(LotStep.DrivePegs, client.Step);
            Assert.AreEqual(2, client.PegHits(2));
            Assert.AreEqual(0, client.PegsDriven);
            Assert.AreEqual(host.PegDepth(2), client.PegDepth(2), 1e-5f);
        }

        [Test]
        public void ObjectivesCountPegsAndEveryActiveStepHasLockText()
        {
            Assert.AreEqual("Hammer a peg into each corner (2/4)", LotSetupTexts.Objective(LotStep.DrivePegs, 0, 6, 2));
            Assert.IsNotNull(LotSetupTexts.Objective(LotStep.SpreadTent, 0, 6));
            Assert.IsNotNull(LotSetupTexts.StartLockReason(LotStep.SpreadTent));
            Assert.IsNotNull(LotSetupTexts.StartLockReason(LotStep.DrivePegs));
            Assert.IsNull(LotSetupTexts.StartLockReason(LotStep.Done));
        }

        [Test]
        public void UnpackingAllGearFinishesTheLot()
        {
            var lot = Packed();
            PegDown(lot);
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
