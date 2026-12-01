using System;
using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TruckSeatsTests
    {
        [Test]
        public void NewTruckIsEmpty()
        {
            var seats = new TruckSeats(4);

            Assert.AreEqual(4, seats.Count);
            Assert.IsFalse(seats.HasDriver);
            for (var seat = 0; seat < seats.Count; seat++)
            {
                Assert.AreEqual(TruckSeats.Empty, seats[seat]);
            }
        }

        [Test]
        public void PlayerAtTheCabGetsTheWheel()
        {
            var seats = new TruckSeats(4);

            Assert.IsTrue(seats.TryTake(7, preferDriver: true, out var seat));
            Assert.AreEqual(TruckSeats.DriverSeat, seat);
            Assert.IsTrue(seats.HasDriver);
            Assert.AreEqual(7ul, seats[TruckSeats.DriverSeat]);
        }

        [Test]
        public void PlayerAtTheBedGetsABedSeat()
        {
            var seats = new TruckSeats(4);

            Assert.IsTrue(seats.TryTake(7, preferDriver: false, out var seat));
            Assert.AreEqual(1, seat);
            Assert.IsFalse(seats.HasDriver);
        }

        [Test]
        public void TakenWheelFallsBackToTheBed()
        {
            var seats = new TruckSeats(4);
            seats.TryTake(1, true, out _);

            Assert.IsTrue(seats.TryTake(2, true, out var seat));
            Assert.AreEqual(1, seat);
            Assert.AreEqual(1ul, seats[TruckSeats.DriverSeat]);
        }

        [Test]
        public void FullBedFallsBackToTheWheel()
        {
            var seats = new TruckSeats(4);
            seats.TryTake(1, false, out _);
            seats.TryTake(2, false, out _);
            seats.TryTake(3, false, out _);

            Assert.IsTrue(seats.TryTake(4, false, out var seat));
            Assert.AreEqual(TruckSeats.DriverSeat, seat);
        }

        [Test]
        public void FifthPlayerDoesNotFit()
        {
            var seats = new TruckSeats(4);
            for (ulong client = 0; client < 4; client++)
            {
                Assert.IsTrue(seats.TryTake(client, client == 0, out _));
            }

            Assert.IsFalse(seats.TryTake(4, true, out var seat));
            Assert.AreEqual(-1, seat);
        }

        [Test]
        public void SeatedPlayerCannotTakeASecondSeat()
        {
            var seats = new TruckSeats(4);
            seats.TryTake(5, false, out _);

            Assert.IsFalse(seats.TryTake(5, true, out _));
            Assert.IsFalse(seats.HasDriver);
            Assert.AreEqual(1, seats.SeatOf(5));
        }

        [Test]
        public void ReleaseFreesTheSeatForSomeoneElse()
        {
            var seats = new TruckSeats(4);
            seats.TryTake(5, true, out _);

            Assert.IsTrue(seats.Release(5, out var freed));
            Assert.AreEqual(TruckSeats.DriverSeat, freed);
            Assert.IsFalse(seats.HasDriver);
            Assert.AreEqual(-1, seats.SeatOf(5));

            Assert.IsTrue(seats.TryTake(6, true, out var seat));
            Assert.AreEqual(TruckSeats.DriverSeat, seat);
        }

        [Test]
        public void ReleasingSomeoneWhoIsNotSeatedDoesNothing()
        {
            var seats = new TruckSeats(4);
            seats.TryTake(1, true, out _);

            Assert.IsFalse(seats.Release(9, out var seat));
            Assert.AreEqual(-1, seat);
            Assert.IsFalse(seats.Release(TruckSeats.Empty, out _));
            Assert.IsTrue(seats.HasDriver);
        }

        [Test]
        public void ClientZeroIsAValidPlayer()
        {
            // The host is client 0, so 0 must not be mistaken for a free seat.
            var seats = new TruckSeats(4);

            Assert.IsTrue(seats.TryTake(0, true, out _));
            Assert.IsTrue(seats.HasDriver);
            Assert.AreEqual(0, seats.SeatOf(0));
        }

        [Test]
        public void RejectsBadArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TruckSeats(0));
            Assert.Throws<ArgumentException>(() => new TruckSeats(4).TryTake(TruckSeats.Empty, true, out _));
        }

        [Test]
        public void TwoCabSeatsFillCabFromTheFrontAndBedFromTheBack()
        {
            var seats = new TruckSeats(4, 2);
            Assert.IsTrue(seats.TryTake(10, true, out var first));
            Assert.AreEqual(TruckSeats.DriverSeat, first);
            Assert.IsTrue(seats.TryTake(11, true, out var second));
            Assert.AreEqual(1, second, "the second player at the cab gets the passenger seat");
            Assert.IsTrue(seats.TryTake(12, false, out var third));
            Assert.AreEqual(2, third, "a player at the bed gets a bed seat");
            Assert.IsTrue(seats.TryTake(13, true, out var fourth));
            Assert.AreEqual(3, fourth, "a full cab still leaves a bed seat");
            Assert.IsFalse(seats.TryTake(14, false, out _));
            Assert.IsTrue(seats.IsCabSeat(1));
            Assert.IsFalse(seats.IsCabSeat(2));
        }

        [Test]
        public void BedFullSendsBedRiderToCabPassengerBeforeTheWheel()
        {
            var seats = new TruckSeats(4, 2);
            seats.TryTake(1, false, out _);
            seats.TryTake(2, false, out _);
            Assert.IsTrue(seats.TryTake(3, false, out var seat));
            Assert.AreEqual(1, seat);
            Assert.IsTrue(seats.TryTake(4, false, out seat));
            Assert.AreEqual(TruckSeats.DriverSeat, seat);
        }

        [Test]
        public void CabSeatsMustFit()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TruckSeats(2, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TruckSeats(2, 0));
        }
    }
}
