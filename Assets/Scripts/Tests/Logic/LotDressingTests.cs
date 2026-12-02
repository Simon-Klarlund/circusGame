using System.Collections.Generic;
using CircusGame.Lot;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class LotDressingTests
    {
        const float k_Gap = 2f;
        const float k_YardHalf = 29.5f;

        // Copies of the runtime spots (Logic can't read Vector3): name, x, z, keep-out radius.
        static readonly (string Name, float X, float Z, float Radius)[] s_KeepOut =
        {
            ("Parking field", -21f, 5f, 6.9f),
            ("Tent and ring", 0f, 12f, 12.5f),
            ("Owl house", -24f, 18f, 4f), ("Plate house", 24f, 20f, 4f), ("Teller house", -24f, -12f, 4f),
            ("Hidden plate", 24f, 15.5f, 1f),
            ("Stefan by the truck", -8.5f, -1.5f, 0f), ("Truck", -12f, -4f, 3f), ("Spawn", 0f, -6f, 0f),
            ("Drop-off bakery", -26.5f, -26.5f, 0f), ("Drop-off church", 26.5f, -26.5f, 0f), ("Drop-off bridge", 26.5f, 6f, 0f),
            ("Start button", 0f, 4.5f, 0f), ("Prep room", -11.5f, 12f, 5f),
            ("Campfire and tents", -19f, -15f, 3f), ("Tent A", -24f, -21f, 0f), ("Tent B", -17.5f, -23.5f, 0f),
            ("Entrance", -26f, -22f, 0f), ("Landlord", -22.5f, -19.5f, 0f), ("Rent sign", -29f, -19f, 0f),
            ("Judges' table", 8.5f, 7.5f, 0f), ("Ticket booth", -0.6f, -5f, 0f), ("Signpost", -6f, -26f, 0f),
            ("Poster 1", -20.5f, 22.5f, 0f), ("Poster 2", 20.5f, 25f, 0f), ("Poster 3", -20.5f, -16f, 0f),
            ("Poster 4", 12f, -22f, 0f), ("Poster 5", 14f, 27f, 0f),
            ("Barrels south-east", 24.5f, -19f, 3f), ("Workbench", 24f, 3f, 2f), ("Back room door crates", 11.5f, 25f, 3.5f),
            ("Townsperson fisherman", 10f, -20f, 0f), ("Townsperson baker", -3f, 10f, 0f), ("Townsperson accordion", 18f, -14f, 0f),
        };

        static IEnumerable<(string, LotDressingSpots.Spot)> All()
        {
            foreach (var s in LotDressingSpots.Weeds) yield return ("weed", s);
            foreach (var s in LotDressingSpots.Puddles) yield return ("puddle", s);
            yield return ("lamp", LotDressingSpots.Lamp);
        }

        [Test]
        public void DressingStaysClearOfEverythingThatMatters()
        {
            foreach (var (kind, spot) in All())
            {
                foreach (var other in s_KeepOut)
                {
                    var dx = spot.X - other.X;
                    var dz = spot.Z - other.Z;
                    var gap = (float)System.Math.Sqrt(dx * dx + dz * dz);
                    Assert.GreaterOrEqual(gap, spot.Radius + other.Radius + k_Gap, $"{kind} at ({spot.X}, {spot.Z}) vs {other.Name}");
                }
            }
        }

        [Test]
        public void DressingStaysInsideTheYard()
        {
            foreach (var (kind, spot) in All())
            {
                Assert.LessOrEqual(System.Math.Abs(spot.X) + spot.Radius, k_YardHalf, $"{kind} x {spot.X}");
                Assert.LessOrEqual(System.Math.Abs(spot.Z) + spot.Radius, k_YardHalf, $"{kind} z {spot.Z}");
            }
        }
    }
}
