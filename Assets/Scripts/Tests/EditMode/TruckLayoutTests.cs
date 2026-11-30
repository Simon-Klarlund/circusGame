using CircusGame.Vehicles;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    public class TruckLayoutTests
    {
        [Test]
        public void ThereIsASeatForEveryPlayer()
        {
            Assert.AreEqual(CircusGame.Networking.NetworkDefaults.MaxPlayers, TruckLayout.SeatCount);
        }

        [Test]
        public void EverySeatIsInsideTheTruck()
        {
            for (var seat = 0; seat < TruckLayout.SeatCount; seat++)
            {
                var position = TruckLayout.SeatPosition(seat);
                Assert.That(Mathf.Abs(position.x), Is.LessThan(TruckLayout.BodyHalfExtents.x), $"seat {seat}");
                Assert.That(Mathf.Abs(position.z), Is.LessThan(TruckLayout.BodyHalfExtents.z), $"seat {seat}");
            }
        }

        [Test]
        public void DriverSitsInTheCabAndRidersOnTheBed()
        {
            Assert.IsTrue(TruckLayout.PrefersDriver(TruckLayout.SeatPosition(TruckSeats.DriverSeat)));
            for (var seat = 1; seat < TruckLayout.SeatCount; seat++)
            {
                Assert.IsFalse(TruckLayout.PrefersDriver(TruckLayout.SeatPosition(seat)), $"seat {seat}");
            }
        }

        [Test]
        public void EveryExitIsOutsideTheTruckOnTheGround()
        {
            for (var seat = 0; seat < TruckLayout.SeatCount; seat++)
            {
                var exits = TruckLayout.ExitPositions(seat);
                Assert.That(exits.Length, Is.GreaterThan(0));
                foreach (var exit in exits)
                {
                    var outside = Mathf.Abs(exit.x) > TruckLayout.BodyHalfExtents.x || Mathf.Abs(exit.z) > TruckLayout.BodyHalfExtents.z;
                    Assert.IsTrue(outside, $"seat {seat} exit {exit}");
                    Assert.AreEqual(0f, exit.y, $"seat {seat} exit {exit}");
                    Assert.IsTrue(TruckLayout.IsInEnterRange(exit), "you can get back in from where you got out");
                }
            }
        }

        [Test]
        public void BedRidersJumpOffOnTheirOwnSide()
        {
            Assert.That(TruckLayout.ExitPositions(1)[0].x, Is.LessThan(0f));
            Assert.That(TruckLayout.ExitPositions(2)[0].x, Is.GreaterThan(0f));
        }

        [Test]
        public void EnterRangeCoversStandingNextToTheTruckButNotFarAway()
        {
            Assert.IsTrue(TruckLayout.IsInEnterRange(new Vector3(-2.5f, 0f, 3f)), "by the driver's door");
            Assert.IsTrue(TruckLayout.IsInEnterRange(new Vector3(0f, 0f, -5.5f)), "behind the tailgate");
            Assert.IsFalse(TruckLayout.IsInEnterRange(new Vector3(-6f, 0f, 0f)), "too far to the side");
            Assert.IsFalse(TruckLayout.IsInEnterRange(new Vector3(0f, 0f, 9f)), "too far in front");
            Assert.IsFalse(TruckLayout.IsInEnterRange(new Vector3(0f, 8f, 0f)), "on a roof above it");
        }
    }
}
