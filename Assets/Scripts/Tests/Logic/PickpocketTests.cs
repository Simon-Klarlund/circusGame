using CircusGame.Pickpocket;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class PickpocketTests
    {
        // A seat south of the ring, facing north (+z) towards the ring centre.
        static readonly PlanePoint s_Seat = new PlanePoint(0f, 5f);
        static readonly PlanePoint s_Ring = new PlanePoint(0f, 12f);

        [Test]
        public void ThiefBehindTheSeatIsNotSeenButOneInFrontIs()
        {
            Assert.IsFalse(PickpocketRules.IsLooking(s_Seat, s_Ring, new PlanePoint(0f, 4f)));
            Assert.IsFalse(PickpocketRules.IsLooking(s_Seat, s_Ring, new PlanePoint(1.2f, 4.6f)));
            Assert.IsTrue(PickpocketRules.IsLooking(s_Seat, s_Ring, new PlanePoint(0f, 6f)));
        }

        [Test]
        public void ReachIsAFewMetres()
        {
            Assert.IsTrue(PickpocketRules.InReach(s_Seat, new PlanePoint(0f, 4f)));
            Assert.IsFalse(PickpocketRules.InReach(s_Seat, new PlanePoint(0f, 2f)));
        }

        [Test]
        public void NoticeChanceGrowsWithTriesAndLookingAndIsCapped()
        {
            Assert.AreEqual(PickpocketTuning.BaseNoticeChance, PickpocketRules.NoticeChance(0, false), 0.0001f);
            Assert.Greater(PickpocketRules.NoticeChance(2, false), PickpocketRules.NoticeChance(1, false));
            Assert.Greater(PickpocketRules.NoticeChance(0, true), PickpocketRules.NoticeChance(0, false));
            Assert.AreEqual(PickpocketTuning.MaxNoticeChance, PickpocketRules.NoticeChance(50, true), 0.0001f);
        }

        [Test]
        public void LootStaysInTheRange()
        {
            Assert.AreEqual(PickpocketTuning.MinLoot, PickpocketRules.LootFor(0.0));
            Assert.AreEqual(PickpocketTuning.MaxLoot, PickpocketRules.LootFor(0.999999));
            Assert.AreEqual(PickpocketTuning.MaxLoot, PickpocketRules.LootFor(5.0));
            Assert.AreEqual(PickpocketTuning.MinLoot, PickpocketRules.LootFor(-1.0));
        }

        [Test]
        public void LowNoticeRollSteals()
        {
            var ledger = new PickpocketLedger();
            var outcome = ledger.Resolve(1, 3, 1, false, 0.99, 0.0);
            Assert.AreEqual(PickpocketResult.Stolen, outcome.Result);
            Assert.AreEqual(PickpocketTuning.MinLoot, outcome.Loot);
        }

        [Test]
        public void NoticedTryGivesNothingAndKeepsTheSeatFull()
        {
            var ledger = new PickpocketLedger();
            var noticed = ledger.Resolve(1, 3, 1, true, 0.0, 0.5);
            Assert.AreEqual(PickpocketResult.Noticed, noticed.Result);
            Assert.AreEqual(0, noticed.Loot);
            Assert.AreEqual(1, ledger.TriesToday(1, 1));
            Assert.IsFalse(ledger.IsRobbed(3, 1));
        }

        [Test]
        public void ARobbedSeatIsEmptyForEveryoneUntilTomorrow()
        {
            var ledger = new PickpocketLedger();
            ledger.Resolve(1, 3, 1, false, 0.99, 0.5);
            Assert.AreEqual(PickpocketResult.AlreadyRobbed, ledger.Resolve(2, 3, 1, false, 0.99, 0.5).Result);
            Assert.AreEqual(0, ledger.TriesToday(2, 1), "A blocked try costs nothing.");
            Assert.AreEqual(PickpocketResult.Stolen, ledger.Resolve(2, 3, 2, false, 0.99, 0.5).Result);
        }

        [Test]
        public void DailyCapStopsTheFifthTryAndResetsNextDay()
        {
            var ledger = new PickpocketLedger();
            for (var i = 0; i < PickpocketTuning.MaxTriesPerDay; i++)
            {
                Assert.AreEqual(PickpocketResult.Stolen, ledger.Resolve(1, i, 1, false, 0.99, 0.5).Result);
            }

            Assert.AreEqual(PickpocketResult.DailyCap, ledger.Resolve(1, 20, 1, false, 0.99, 0.5).Result);
            Assert.AreEqual(PickpocketResult.Stolen, ledger.Resolve(1, 20, 2, false, 0.99, 0.5).Result);
        }

        [Test]
        public void TriesAreCountedPerPlayer()
        {
            var ledger = new PickpocketLedger();
            ledger.Resolve(1, 0, 1, false, 0.99, 0.5);
            Assert.AreEqual(0, ledger.TriesToday(2, 1));
        }

        [Test]
        public void MaxDailyIncomeStaysSmall()
        {
            var perPlayer = PickpocketTuning.MaxTriesPerDay * PickpocketTuning.MaxLoot;
            Assert.LessOrEqual(perPlayer, 100, "Pickpocketing is a small early income, not a business.");
        }

        [Test]
        public void BearArrivesJustOutsideTheNearestYardEdgeAndWithinReach()
        {
            var thief = new PlanePoint(PoliceTuning.YardMaxX - 3f, 5f);
            var arrival = PickpocketRules.BearArrivalPoint(thief);
            Assert.AreEqual(PoliceTuning.YardMaxX + 1f, arrival.X, 0.001f);
            Assert.LessOrEqual(arrival.DistanceTo(thief), PickpocketTuning.BearArrivalDistance + 0.001f);
            Assert.IsFalse(PoliceRules.InTentYard(arrival));
        }

        [Test]
        public void BearArrivalIsPulledCloseWhenTheThiefIsFarFromTheEdge()
        {
            var thief = new PlanePoint(0f, 8f);
            var arrival = PickpocketRules.BearArrivalPoint(thief);
            Assert.LessOrEqual(arrival.DistanceTo(thief), PickpocketTuning.BearArrivalDistance + 0.001f);
        }

        [Test]
        public void SentBearChasesAWantedThiefInsideTheYardAndCatchesThem()
        {
            var thief = new PlanePoint(0f, 5f);
            var bear = new PoliceBear();
            Assert.IsTrue(bear.SendAfter(7, PickpocketRules.BearArrivalPoint(thief)));
            Assert.AreEqual(BearMode.Chasing, bear.Mode);

            var targets = new[] { new PoliceTarget(7, thief, true, false, true) };
            var caught = false;
            for (var i = 0; i < 400 && !caught; i++)
            {
                caught = bear.Tick(0.05f, targets, out var id) && id == 7;
            }

            Assert.IsTrue(caught);
        }

        [Test]
        public void SentBearGivesUpWhenTheThiefHidesInTheTruck()
        {
            var thief = new PlanePoint(0f, 5f);
            var bear = new PoliceBear();
            bear.SendAfter(7, PickpocketRules.BearArrivalPoint(thief));
            var gaveUp = false;
            bear.GaveUp += _ => gaveUp = true;

            bear.Tick(0.05f, new[] { new PoliceTarget(7, thief, true, true, true) }, out _);
            Assert.IsTrue(gaveUp);
        }

        [Test]
        public void YardStillHidesAnUnwantedPlayerWithGoods()
        {
            var inYard = new PlanePoint(0f, 5f);
            Assert.IsFalse(PoliceRules.CanNotice(new PlanePoint(0f, -5f), new PoliceTarget(1, inYard, true, false)));
            Assert.IsTrue(PoliceRules.CanNotice(new PlanePoint(0f, -5f), new PoliceTarget(1, inYard, true, false, true)));
        }

        [Test]
        public void SendAfterIsIgnoredWhileTheBearAlreadyChases()
        {
            var bear = new PoliceBear();
            Assert.IsTrue(bear.SendAfter(1, new PlanePoint(30f, 5f)));
            Assert.IsFalse(bear.SendAfter(2, new PlanePoint(30f, 5f)));
            Assert.AreEqual(1UL, bear.ChaseTargetId);
        }
    }
}
