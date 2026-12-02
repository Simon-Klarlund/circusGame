using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class BrailaTownLayoutTests
    {
        [Test]
        public void EverySpotIsInsideTheWalkableTown()
        {
            foreach (var spot in BrailaTownLayout.Spots)
            {
                Assert.IsTrue(BrailaTownLayout.IsWalkable(spot.X, spot.Z), spot.Name);
            }
        }

        [Test]
        public void StreetSpotsStandOnAStreetOrSquare()
        {
            foreach (var spot in BrailaTownLayout.Spots)
            {
                if (spot.OnStreet)
                {
                    Assert.IsTrue(BrailaTownLayout.IsOnStreet(spot.X, spot.Z), spot.Name);
                }
            }
        }

        [Test]
        public void StreetsAndSquaresStayInsideTheTown()
        {
            foreach (var street in BrailaTownLayout.Streets)
            {
                Assert.IsTrue(BrailaTownLayout.IsWalkable(street.X0, street.Z0), street.Name);
                Assert.IsTrue(BrailaTownLayout.IsWalkable(street.X1, street.Z1), street.Name);
            }

            foreach (var square in BrailaTownLayout.Squares)
            {
                Assert.IsTrue(BrailaTownLayout.IsWalkable(square[0], square[1]));
                Assert.IsTrue(BrailaTownLayout.IsWalkable(square[2], square[3]));
            }
        }

        [Test]
        public void TheLotSpotsKeepTheirPlanNumbers()
        {
            AssertSpot("Ring centre", 0f, 12f);
            AssertSpot("Ticket booth", -0.6f, -5f);
            AssertSpot("Prep room centre", -11.5f, 12f);
            AssertSpot("Back room centre", 0f, 24.75f);
            AssertSpot("Caravan parked", -14f, 25f);
            AssertSpot("Truck on arrival", -12f, -4f);
            AssertSpot("Parking field", -21f, 5f);
            AssertSpot("Truck night parking", 14f, 24f);
            AssertSpot("East gate", 30f, 14f);
        }

        [Test]
        public void TheEastGateOpensOntoTheMainRoad()
        {
            Assert.AreEqual(BrailaTownLayout.EastGateZ, BrailaTownLayout.Streets[0].Z0, 0.001f);
            Assert.AreEqual(BrailaTownLayout.EastGateX, BrailaTownLayout.Streets[0].X0, 0.001f);
        }

        static void AssertSpot(string name, float x, float z)
        {
            foreach (var spot in BrailaTownLayout.Spots)
            {
                if (spot.Name == name)
                {
                    Assert.AreEqual(x, spot.X, 0.001f, name);
                    Assert.AreEqual(z, spot.Z, 0.001f, name);
                    return;
                }
            }

            Assert.Fail("missing spot " + name);
        }
    }
}
