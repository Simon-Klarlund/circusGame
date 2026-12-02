using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TruckCabTests
    {
        [Test]
        public void OnlyThePassengerWorksTheRadio()
        {
            Assert.IsFalse(TruckCab.CanControl(TruckSeats.DriverSeat));
            Assert.IsTrue(TruckCab.CanControl(TruckCab.PassengerSeat));
            Assert.IsFalse(TruckCab.CanControl(2), "bed seats");
            Assert.IsFalse(TruckCab.CanControl(-1), "not in the truck");
        }

        [Test]
        public void TheDialGoesRoundToOff()
        {
            var cab = new TruckCab();
            for (var i = 1; i <= TruckCab.RadioChannels; i++)
            {
                cab.NextChannel();
                Assert.AreEqual(i, cab.Channel);
            }

            cab.NextChannel();
            Assert.AreEqual(0, cab.Channel);
        }

        [Test]
        public void StateSurvivesThePackedByte()
        {
            var cab = new TruckCab();
            cab.NextChannel();
            cab.NextChannel();
            cab.ToggleWindows();

            var copy = new TruckCab();
            copy.Unpack(cab.Packed);
            Assert.AreEqual(2, copy.Channel);
            Assert.IsTrue(copy.WindowsUp);

            copy.Unpack(0x7F);
            Assert.AreEqual(TruckCab.RadioChannels, copy.Channel, "unknown stations clamp");
            Assert.IsFalse(copy.WindowsUp);
        }
    }
}
