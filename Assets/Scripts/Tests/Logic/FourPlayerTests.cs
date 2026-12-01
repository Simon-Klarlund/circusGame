using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Networking;
using CircusGame.Night;
using CircusGame.Show;
using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>
    /// The game is for 1 to 4 players (issue #96). These tests run the engine-free rules with a full crew of four,
    /// including players who leave in the middle of something. The manual checklist is docs/multiplayer-testing.md.
    /// </summary>
    public class FourPlayerTests
    {
        static readonly ulong[] k_Crew = { 0, 1, 2, 3 };

        [Test]
        public void FourPlayersGetFourDifferentSlotsAndAFifthIsTurnedAway()
        {
            var slots = new PlayerSlots(NetworkDefaults.MaxPlayers);
            var seen = new HashSet<int>();

            foreach (var client in k_Crew)
            {
                Assert.IsTrue(slots.TryAssign(client, out var slot));
                Assert.IsTrue(seen.Add(slot), "Two players got the same slot.");
            }

            Assert.AreEqual(4, NetworkDefaults.MaxPlayers);
            Assert.IsFalse(slots.TryAssign(4, out _));
        }

        [Test]
        public void ALeaverFreesExactlyTheirOwnSlotForTheNextJoiner()
        {
            var slots = new PlayerSlots(4);
            foreach (var client in k_Crew)
            {
                slots.TryAssign(client, out _);
            }

            slots.TryGetSlot(2, out var freed);
            slots.Release(2);

            Assert.IsTrue(slots.TryAssign(9, out var reused));
            Assert.AreEqual(freed, reused);
            Assert.IsFalse(slots.TryAssign(10, out _));
        }

        [Test]
        public void FourPlayersFillTheTruckWithOneDriverAndThreeOnTheBed()
        {
            var seats = new TruckSeats(4);

            Assert.IsTrue(seats.TryTake(0, true, out var driver));
            Assert.AreEqual(TruckSeats.DriverSeat, driver);
            for (ulong client = 1; client < 4; client++)
            {
                Assert.IsTrue(seats.TryTake(client, true, out var seat), "The cab is taken, so the rider goes on the bed.");
                Assert.AreNotEqual(TruckSeats.DriverSeat, seat);
            }

            Assert.IsFalse(seats.TryTake(4, false, out _));
        }

        [Test]
        public void TheDriverLeavingMidDriveKeepsTheRidersAndFreesTheWheel()
        {
            var seats = new TruckSeats(4);
            foreach (var client in k_Crew)
            {
                seats.TryTake(client, client == 0, out _);
            }

            Assert.IsTrue(seats.Release(0, out var seat));
            Assert.AreEqual(TruckSeats.DriverSeat, seat);
            Assert.IsFalse(seats.HasDriver);
            Assert.AreEqual(1, seats.SeatOf(1));
            Assert.IsTrue(seats.TryTake(7, true, out var newSeat));
            Assert.AreEqual(TruckSeats.DriverSeat, newSeat);
        }

        [Test]
        public void TheFourthSleeperSkipsTheNightAndALateJoinerStopsIt()
        {
            var roster = new SleepRoster();
            roster.Set(0, true);
            roster.Set(1, true);
            roster.Set(2, true);
            Assert.IsFalse(roster.EveryoneAsleep(k_Crew));
            Assert.AreEqual(3, roster.CountAsleep(k_Crew));

            roster.Set(3, true);
            Assert.IsTrue(roster.EveryoneAsleep(k_Crew));

            // Someone joins before the skip happens: they are awake, so not everyone sleeps.
            Assert.IsFalse(roster.EveryoneAsleep(new ulong[] { 0, 1, 2, 3, 4 }));
        }

        [Test]
        public void TheOnlyPlayerAwakeLeavingLetsTheOtherThreeSleepIn()
        {
            var roster = new SleepRoster();
            roster.Set(0, true);
            roster.Set(1, true);
            roster.Set(2, true);

            roster.Remove(3);

            Assert.IsTrue(roster.EveryoneAsleep(new ulong[] { 0, 1, 2 }));
        }

        [Test]
        public void TheThirdPlayerCannotPickPerformerInTheLobby()
        {
            var role = ShowRules.ToggleRole(PerformerRole.None, PerformerRole.Performer, ShowRules.MaxPerformers, out var full);

            Assert.IsTrue(full);
            Assert.AreEqual(PerformerRole.None, role);
        }

        [Test]
        public void OneChosenJudgeAndThreeUndecidedGiveTwoPerformersAndTwoJudges()
        {
            var roles = ShowRules.AssignStartRoles(new[]
            {
                PerformerRole.Judge, PerformerRole.None, PerformerRole.None, PerformerRole.None,
            });

            CollectionAssert.AreEqual(
                new[] { PerformerRole.Judge, PerformerRole.Performer, PerformerRole.Performer, PerformerRole.Judge }, roles);
        }

        [Test]
        public void ThreeJudgesAndOnePerformerIsAValidShow()
        {
            var roles = ShowRules.AssignStartRoles(new[]
            {
                PerformerRole.Judge, PerformerRole.Judge, PerformerRole.Performer, PerformerRole.Judge,
            });

            CollectionAssert.AreEqual(
                new[] { PerformerRole.Judge, PerformerRole.Judge, PerformerRole.Performer, PerformerRole.Judge }, roles);
        }

        [Test]
        public void EachOfFourPlayersLeadsAtMostOneCrewMemberAndTheFourthLeadsNone()
        {
            var factory = new BackRoomFactory();
            factory.Roster.HireAll();
            var crewTargets = new[] { FactoryTarget.CrewStefan, FactoryTarget.CrewMouse, FactoryTarget.CrewBlindMan };

            for (var i = 0; i < crewTargets.Length; i++)
            {
                Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Crew[i], crewTargets[i]));
            }

            // Everyone is taken, and a player who already leads one cannot take a second.
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Crew[3], FactoryTarget.CrewStefan));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Crew[0], FactoryTarget.CrewMouse));
            Assert.IsNull(factory.CrewFollowing(k_Crew[3]));
        }

        [Test]
        public void ALeaverReleasesOnlyTheirOwnFollowerAndTheirHeldItemLandsOnTheWorkbench()
        {
            var factory = new BackRoomFactory();
            factory.Interact(0, FactoryTarget.CrewStefan);
            factory.Interact(1, FactoryTarget.CrewMouse);
            factory.Interact(2, FactoryTarget.TobaccoShelf);
            Assert.IsFalse(factory.GetHeld(2).IsEmpty);
            var workbenchBefore = factory.Workbench.Count;

            factory.RemovePlayer(1);
            factory.RemovePlayer(2);

            Assert.IsTrue(factory.Crew[(int)CrewId.Stefan].IsFollowing);
            Assert.IsFalse(factory.Crew[(int)CrewId.Mouse].IsFollowing);
            Assert.IsTrue(factory.GetHeld(2).IsEmpty);
            Assert.AreEqual(workbenchBefore + 1, factory.Workbench.Count);
        }
    }
}
