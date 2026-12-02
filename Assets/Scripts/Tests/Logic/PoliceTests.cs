using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class PoliceTests
    {
        static readonly PlanePoint s_Street = new PlanePoint(24f, -24f);

        static PoliceTarget Target(ulong id, PlanePoint at, bool illegal = true, bool seated = false) =>
            new PoliceTarget(id, at, illegal, seated);

        static DayNightState Night(int day) => new DayNightState(day, DayPhase.Night, 0.3, 100);

        static DayNightState Day(int day, double progress) => new DayNightState(day, DayPhase.Day, progress, 100);

        static PoliceBear BearAt(PlanePoint spot) => new PoliceBear(new[] { spot, new PlanePoint(spot.X + 10f, spot.Z) });

        [Test]
        public void TobaccoGoodsAreIllegalButPaperIsNot()
        {
            Assert.IsTrue(PoliceRules.IsIllegal(new NightItem(NightItemKind.Pack, count: 10)));
            Assert.IsTrue(PoliceRules.IsIllegal(new NightItem(NightItemKind.DriedTobacco)));
            Assert.IsFalse(PoliceRules.IsIllegal(new NightItem(NightItemKind.RollingPaper)));
            Assert.IsFalse(PoliceRules.IsIllegal(NightItem.Empty));
        }

        [Test]
        public void TheBearNoticesOnlyPlayersOnFootWithGoodsOutsideTheYardInRange()
        {
            var bear = s_Street;
            Assert.IsTrue(PoliceRules.CanNotice(bear, Target(1, new PlanePoint(24f, -15f))));
            Assert.IsFalse(PoliceRules.CanNotice(bear, Target(1, new PlanePoint(24f, -15f), illegal: false)));
            Assert.IsFalse(PoliceRules.CanNotice(bear, Target(1, new PlanePoint(24f, -15f), seated: true)));
            Assert.IsFalse(PoliceRules.CanNotice(bear, Target(1, new PlanePoint(24f, 0f))), "out of sight range");
            Assert.IsFalse(PoliceRules.CanNotice(new PlanePoint(21f, -13f), Target(1, new PlanePoint(19f, -13f))), "inside the yard");
        }

        [Test]
        public void FineIsTwentyPercentOfDirtyMoneyRoundedDown()
        {
            Assert.AreEqual(0, PoliceRules.FineFor(0));
            Assert.AreEqual(0, PoliceRules.FineFor(4));
            Assert.AreEqual(20, PoliceRules.FineFor(100));
            Assert.AreEqual(41, PoliceRules.FineFor(207));
            Assert.AreEqual(200, PoliceRules.PenaltyFor(new NightItem(NightItemKind.Pack, count: 10), 1000).Fine);
        }

        [Test]
        public void ReleaseIsNoonOfTheNextDayWhenCaughtAtNight()
        {
            Assert.AreEqual(3, PoliceRules.ReleaseDay(Night(2)));
            Assert.IsFalse(PoliceRules.IsReleaseDue(Night(2), 3));
            Assert.IsFalse(PoliceRules.IsReleaseDue(Day(3, 0.49), 3));
            Assert.IsTrue(PoliceRules.IsReleaseDue(Day(3, 0.5), 3));
            Assert.IsTrue(PoliceRules.IsReleaseDue(Night(3), 3));
            Assert.IsTrue(PoliceRules.IsReleaseDue(Day(4, 0.0), 3));
        }

        [Test]
        public void CaughtInTheMorningBeforeNoonIsReleasedTheSameNoon()
        {
            Assert.AreEqual(2, PoliceRules.ReleaseDay(Day(2, 0.2)));
            Assert.AreEqual(3, PoliceRules.ReleaseDay(Day(2, 0.7)));
        }

        [Test]
        public void RosterJailsReleasesAtNoonAndOnlyOnce()
        {
            var roster = new JailRoster();
            Assert.IsTrue(roster.Jail(7, Night(1)));
            Assert.IsFalse(roster.Jail(7, Night(1)));
            Assert.IsTrue(roster.IsJailed(7));

            Assert.AreEqual(0, roster.ReleaseDue(Day(2, 0.4)).Count);
            var released = roster.ReleaseDue(Day(2, 0.5));
            Assert.AreEqual(1, released.Count);
            Assert.AreEqual(7UL, released[0]);
            Assert.IsFalse(roster.IsJailed(7));
        }

        [Test]
        public void StaticReadFollowsTheBoundRoster()
        {
            var roster = new JailRoster();
            roster.Jail(3, Night(1));
            Assert.IsFalse(PoliceJail.IsJailed(3));

            PoliceJail.Bind(roster);
            try
            {
                Assert.IsTrue(PoliceJail.IsJailed(3));
                Assert.IsFalse(PoliceJail.IsJailed(4));
            }
            finally
            {
                PoliceJail.Bind(null);
            }

            Assert.IsFalse(PoliceJail.IsJailed(3));
        }

        [Test]
        public void BailTakesDirtyMoneyAndReleasesTheFriend()
        {
            var roster = new JailRoster();
            roster.Jail(2, Night(1));
            var wallet = new SharedWallet(new WalletBalance(250, 500));

            Assert.AreEqual(BailResult.Released, BailRules.TryPay(roster, wallet, 1, 2));

            Assert.IsFalse(roster.IsJailed(2));
            Assert.AreEqual(250 - PoliceTuning.BailPrice, wallet.Dirty);
            Assert.AreEqual(500, wallet.Clean);
        }

        [Test]
        public void BailIsRefusedWhenItCannotWork()
        {
            var roster = new JailRoster();
            roster.Jail(2, Night(1));
            roster.Jail(3, Night(1));
            var poor = new SharedWallet(new WalletBalance(PoliceTuning.BailPrice - 1, 9999));

            Assert.AreEqual(BailResult.NotEnoughMoney, BailRules.TryPay(roster, poor, 1, 2));
            Assert.AreEqual(BailResult.CannotBailSelf, BailRules.TryPay(roster, poor, 2, 2));
            Assert.AreEqual(BailResult.PayerIsJailed, BailRules.TryPay(roster, poor, 3, 2));
            Assert.AreEqual(BailResult.NotJailed, BailRules.TryPay(roster, poor, 1, 5));
            Assert.AreEqual(BailResult.NoWallet, BailRules.TryPay(roster, null, 1, 2));
            Assert.IsTrue(roster.IsJailed(2));
            Assert.AreEqual(PoliceTuning.BailPrice - 1, poor.Dirty);
        }

        [Test]
        public void BearPatrolsAlongItsRoute()
        {
            var bear = new PoliceBear();
            var start = bear.Position;
            var none = new List<PoliceTarget>();

            for (var i = 0; i < 20; i++)
            {
                Assert.IsFalse(bear.Tick(0.5f, none, out _));
            }

            Assert.AreEqual(BearMode.Patrolling, bear.Mode);
            Assert.Greater(bear.Position.DistanceTo(start), 20f);
        }

        static float NearestOnBeat(PlanePoint spot)
        {
            var route = PoliceTuning.PatrolRoute;
            var best = float.MaxValue;
            for (var i = 0; i < route.Length; i++)
            {
                var from = route[i];
                var to = route[(i + 1) % route.Length];
                for (var step = 0; step <= 100; step++)
                {
                    var t = step / 100f;
                    var p = new PlanePoint(from.X + (to.X - from.X) * t, from.Z + (to.Z - from.Z) * t);
                    best = System.Math.Min(best, p.DistanceTo(spot));
                }
            }

            return best;
        }

        [Test]
        public void TheBeatCoversTheBakeryAndNeverTheBridge()
        {
            Assert.Less(NearestOnBeat(new PlanePoint(59f, 103f)), PoliceTuning.SightRange, "bakery: close, on the beat");
            Assert.Greater(NearestOnBeat(new PlanePoint(150f, 90f)), PoliceTuning.SightRange * 2f, "bridge: safe");
        }

        [Test]
        public void TheBeatStartsAtTheStationDoorAndStaysOnStreets()
        {
            var route = PoliceTuning.PatrolRoute;
            Assert.AreEqual(PoliceTuning.StationDoor, route[0]);
            Assert.AreEqual(PoliceTuning.StationDoor, new PoliceBear().Position);

            // Walk every leg in 1 m steps (the bear walks straight between points): never off a street, never in the station.
            for (var i = 0; i < route.Length; i++)
            {
                var from = route[i];
                var to = route[(i + 1) % route.Length];
                var steps = (int)System.Math.Ceiling(from.DistanceTo(to));
                for (var step = 0; step <= steps; step++)
                {
                    var t = steps == 0 ? 0f : step / (float)steps;
                    var x = from.X + (to.X - from.X) * t;
                    var z = from.Z + (to.Z - from.Z) * t;
                    Assert.IsTrue(CircusGame.World.BrailaTownLayout.IsOnStreet(x, z), $"leg {i} at ({x}, {z}) is off the streets");
                    Assert.IsFalse(InStation(x, z), $"leg {i} at ({x}, {z}) walks through the station");
                }
            }
        }

        static bool InStation(float x, float z) =>
            x >= PoliceTuning.StationMinX && x <= PoliceTuning.StationMaxX && z >= PoliceTuning.StationMinZ && z <= PoliceTuning.StationMaxZ;

        [Test]
        public void TheCellIsInsideTheStationAndTheDoorIsOnTheStreet()
        {
            var cell = PoliceTuning.CellCentre;
            var margin = 2.8f; // cell walls reach 2.5 m + thickness from the centre
            Assert.IsTrue(InStation(cell.X - margin, cell.Z - margin) && InStation(cell.X + margin, cell.Z + margin), "cell box fits in the station");
            foreach (var spot in new[] { CellmateTuning.OldTimerSpot, CellmateTuning.TattooArtistSpot })
            {
                Assert.IsTrue(InStation(cell.X + spot.X, cell.Z + spot.Z), "cellmate stands inside the station");
            }

            Assert.IsTrue(CircusGame.World.BrailaTownLayout.IsOnStreet(PoliceTuning.StationDoor.X, PoliceTuning.StationDoor.Z), "release spot is on the road");
            Assert.IsFalse(InStation(PoliceTuning.StationDoor.X, PoliceTuning.StationDoor.Z));
            Assert.IsFalse(PoliceRules.InTentYard(PoliceTuning.StationDoor), "the bear can see people at the door");
        }

        [Test]
        public void BearChasesAndCatchesAPlayerWhoStandsStill()
        {
            var bear = BearAt(s_Street);
            var noticed = new List<ulong>();
            bear.Noticed += noticed.Add;
            var targets = new List<PoliceTarget> { Target(5, new PlanePoint(24f, -16f)) };

            ulong caught = 0;
            var gotCaught = false;
            for (var i = 0; i < 100 && !gotCaught; i++)
            {
                gotCaught = bear.Tick(0.1f, targets, out caught);
            }

            Assert.IsTrue(gotCaught);
            Assert.AreEqual(5UL, caught);
            CollectionAssert.AreEqual(new ulong[] { 5 }, noticed);
            Assert.AreEqual(BearMode.Patrolling, bear.Mode);
        }

        [Test]
        public void BearGivesUpWhenThePlayerDropsTheGoods()
        {
            var bear = BearAt(s_Street);
            var gaveUp = new List<ulong>();
            bear.GaveUp += gaveUp.Add;
            var withGoods = new List<PoliceTarget> { Target(5, new PlanePoint(24f, -12f)) };
            bear.Tick(0.1f, withGoods, out _);
            Assert.AreEqual(BearMode.Chasing, bear.Mode);

            var dropped = new List<PoliceTarget> { Target(5, new PlanePoint(24f, -12f), illegal: false) };
            bear.Tick(0.1f, dropped, out var caught);

            Assert.AreEqual(BearMode.Patrolling, bear.Mode);
            CollectionAssert.AreEqual(new ulong[] { 5 }, gaveUp);
            Assert.AreEqual(0UL, caught);
        }

        [Test]
        public void SprintingAwayOutrunsTheBearUntilItGivesUp()
        {
            var bear = BearAt(s_Street);
            var position = new PlanePoint(24f, -14f);
            var caught = false;
            for (var i = 0; i < 400 && !caught; i++)
            {
                // The player sprints south-west at 6.5 m/s, faster than the bear's chase pace.
                position = new PlanePoint(position.X - 0.065f * 0.5f, position.Z + 0.065f);
                caught = bear.Tick(0.01f, new List<PoliceTarget> { Target(1, position) }, out _);
            }

            Assert.IsFalse(caught);
        }

        [Test]
        public void BearIgnoresEveryoneBrieflyAfterGivingUp()
        {
            var bear = BearAt(s_Street);
            var near = new List<PoliceTarget> { Target(1, new PlanePoint(24f, -12f)) };
            bear.Tick(0.1f, near, out _);
            bear.Tick(0.1f, new List<PoliceTarget> { Target(1, new PlanePoint(24f, -12f), illegal: false) }, out _);

            bear.Tick(0.1f, near, out _);

            Assert.AreEqual(BearMode.Patrolling, bear.Mode);
        }
    }
}
