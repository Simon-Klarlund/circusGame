using CircusGame.Hire;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class ParkingZoneTests
    {
        [Test]
        public void CentreIsInside()
        {
            Assert.IsTrue(ParkingZone.Contains(10f, 5f, 10f, 5f, 20f));
        }

        [Test]
        public void LengthAndWidthFollowTheYaw()
        {
            // Turned 90 degrees the long side runs along x.
            Assert.IsTrue(ParkingZone.Contains(4.5f, 0f, 0f, 0f, 90f));
            Assert.IsFalse(ParkingZone.Contains(0f, 4.5f, 0f, 0f, 90f));
            // Not turned the long side runs along z.
            Assert.IsTrue(ParkingZone.Contains(0f, 4.5f, 0f, 0f, 0f));
            Assert.IsFalse(ParkingZone.Contains(4.5f, 0f, 0f, 0f, 0f));
        }

        [Test]
        public void FarAwayIsOutside()
        {
            Assert.IsFalse(ParkingZone.Contains(30f, 30f, 0f, 0f, 20f));
        }
    }
}
