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

        [Test]
        public void PosterBoardsInTownFaceTheStreetTheyStandOn()
        {
            // The town boards of LotSpots.PosterSpots (east gate, kiosk corner, market square) face the nearest centre line.
            foreach (var board in new[] { new[] { 36f, 20f }, new[] { 50f, 38f }, new[] { 84f, 98f } })
            {
                Assert.IsTrue(BrailaTownLayout.TryFaceNearestStreet(board[0], board[1], 15f, out var dx, out var dz), $"({board[0]}, {board[1]})");
                Assert.AreEqual(1f, dx * dx + dz * dz, 0.001f);
                // Stepping the way the board faces gets closer to the street.
                float Nearest(float x, float z) => System.Linq.Enumerable.Min(BrailaTownLayout.AllStreets, s => s.DistanceTo(x, z));
                Assert.Less(Nearest(board[0] + dx, board[1] + dz), Nearest(board[0], board[1]));
            }

            // East gate board: Strada Mare lies south (z = 14), so it faces -z.
            BrailaTownLayout.TryFaceNearestStreet(36f, 20f, 15f, out var gx, out var gz);
            Assert.AreEqual(0f, gx, 0.001f);
            Assert.AreEqual(-1f, gz, 0.001f);

            // The lot's boards have no street within reach and keep facing the ring.
            Assert.IsFalse(BrailaTownLayout.TryFaceNearestStreet(12f, -22f, 15f, out _, out _));
            Assert.IsFalse(BrailaTownLayout.TryFaceNearestStreet(-20.5f, -16f, 15f, out _, out _));
        }

        [Test]
        public void TheBakeryDropOffAndTheChurchMarkerStandOnWalkableOpenGround()
        {
            var blocks = BrailaTownBlocks.Generate();
            var bakery = System.Linq.Enumerable.First(blocks.Buildings, b => b.Kind == BuildingKind.Bakery);
            foreach (var name in new[] { "Drop-off 1", "Church square" })
            {
                var spot = System.Linq.Enumerable.First(BrailaTownLayout.Spots, s => s.Name == name);
                Assert.IsTrue(BrailaTownLayout.IsWalkable(spot.X, spot.Z), name);
                Assert.IsTrue(BrailaTownLayout.IsOnStreet(spot.X, spot.Z), name);
                foreach (var building in blocks.Buildings)
                {
                    Assert.IsFalse(building.Rect.Inflated(1f).Contains(spot.X, spot.Z), $"{name} is next to a {building.Kind}");
                }
            }

            // The drop-off is the bakery's street side: within 8 m of the building, and beside Rodica, not on her.
            var drop = System.Linq.Enumerable.First(BrailaTownLayout.Spots, s => s.Name == "Drop-off 1");
            var rodica = System.Linq.Enumerable.First(BrailaTownLayout.Spots, s => s.Name == "Rodica");
            Assert.Less(System.Math.Max(System.Math.Max(bakery.Rect.MinX - drop.X, drop.X - bakery.Rect.MaxX), System.Math.Max(bakery.Rect.MinZ - drop.Z, drop.Z - bakery.Rect.MaxZ)), 8f);
            Assert.Greater(System.Math.Sqrt((rodica.X - drop.X) * (rodica.X - drop.X) + (rodica.Z - drop.Z) * (rodica.Z - drop.Z)), 6f);

            // The church marker is on the open square, outside the church building.
            var square = BrailaTownLayout.Squares[1];
            var marker = System.Linq.Enumerable.First(BrailaTownLayout.Spots, s => s.Name == "Church square");
            Assert.IsTrue(marker.X >= square[0] && marker.X <= square[2] && marker.Z >= square[1] && marker.Z <= square[3]);
            var church = System.Linq.Enumerable.First(blocks.Buildings, b => b.Kind == BuildingKind.Church);
            Assert.IsFalse(church.Rect.Contains(marker.X, marker.Z));
        }

        [Test]
        public void TheArrivalRouteGoesWestFromThePortSquareThenNorthToTheLotAndIsMeasuredAlongIt()
        {
            var route = BrailaTownLayout.ArrivalRoute;
            Assert.IsTrue(BrailaTownLayout.IsInPortSquare(route[0].X, route[0].Z, 0f), "starts on the port square");
            Assert.AreEqual(route[0].Z, route[1].Z, "first leg runs west");
            Assert.Less(route[1].X, route[0].X);
            Assert.AreEqual(route[1].X, route[2].X, "second leg runs north");
            Assert.Greater(route[2].Z, route[1].Z);
            var first = route[0].X - route[1].X;
            var total = first + route[2].Z - route[1].Z;
            Assert.Less(Travel.RoadTripTuning.ArriveRoadMeters, total, "the trip ends before the gate");

            Assert.IsTrue(BrailaTownLayout.TryMeasureArrival(route[0].X, route[0].Z, 40f, out var m));
            Assert.AreEqual(0f, m, 0.01f);
            Assert.IsTrue(BrailaTownLayout.TryMeasureArrival(route[0].X - 50f, route[0].Z + 3f, 40f, out m));
            Assert.AreEqual(50f, m, 0.01f);
            Assert.IsTrue(BrailaTownLayout.TryMeasureArrival(route[1].X - 2f, route[1].Z + 30f, 40f, out m), "on the second leg");
            Assert.AreEqual(first + 30f, m, 0.01f);
            Assert.IsFalse(BrailaTownLayout.TryMeasureArrival(0f, 300f, 40f, out _), "far off the route");
            Assert.IsTrue(BrailaTownLayout.TryMeasureArrival(route[1].X - 30f, route[1].Z, 40f, out m), "overshooting the turn");
            Assert.AreEqual(first, m, 0.01f, "overshoot counts only up to the corner");

            // The whole route runs on streets, so the truck never has to cross a house.
            for (var i = 0; i + 1 < route.Length; i++)
            {
                for (var t = 0f; t <= 1f; t += 0.02f)
                {
                    var x = route[i].X + (route[i + 1].X - route[i].X) * t;
                    var z = route[i].Z + (route[i + 1].Z - route[i].Z) * t;
                    Assert.IsTrue(BrailaTownLayout.IsOnStreet(x, z) || z > BrailaTownLayout.LotSouthZ - 21f, $"off the street at {x},{z}");
                    foreach (var b in BrailaTownBlocks.Generate().Buildings)
                    {
                        Assert.Greater(b.DistanceTo(x, z), 2f, $"{b.Kind} at {b.X},{b.Z} blocks the drive at {x},{z}");
                    }
                }
            }
        }

        [Test]
        public void EveryStreetIsConnectedToTheLotByOtherStreets()
        {
            // Nodes: every street, the squares, the port square and the lot (its gates open onto the lanes round it).
            var streets = BrailaTownLayout.AllStreets;
            var reached = new bool[streets.Length];
            var frontier = new System.Collections.Generic.Queue<int>();
            for (var i = 0; i < streets.Length; i++)
            {
                if (Touches(streets[i], (x, z) => x >= -31f && x <= 31f && z >= -31f && z <= 31f))
                {
                    reached[i] = true;
                    frontier.Enqueue(i);
                }
            }

            while (frontier.Count > 0)
            {
                var a = streets[frontier.Dequeue()];
                for (var j = 0; j < streets.Length; j++)
                {
                    var b = streets[j];
                    if (!reached[j] && (Touches(a, (x, z) => b.DistanceTo(x, z) <= b.Width * 0.5f + 0.5f)
                        || (Touches(a, InSquareOrPort) && Touches(b, InSquareOrPort) && SameOpenGround(a, b))))
                    {
                        reached[j] = true;
                        frontier.Enqueue(j);
                    }
                }
            }

            var cut = new System.Collections.Generic.List<string>();
            for (var i = 0; i < streets.Length; i++)
            {
                if (!reached[i])
                {
                    cut.Add(streets[i].Name);
                }
            }

            Assert.IsEmpty(cut, "cut off: " + string.Join(", ", cut));
        }

        static bool InSquareOrPort(float x, float z) => SquareAt(x, z) >= 0;

        static int SquareAt(float x, float z)
        {
            if (BrailaTownLayout.IsInPortSquare(x, z, 0.5f))
            {
                return 99;
            }

            for (var i = 0; i < BrailaTownLayout.Squares.Length; i++)
            {
                var q = BrailaTownLayout.Squares[i];
                if (x >= q[0] - 0.5f && x <= q[2] + 0.5f && z >= q[1] - 0.5f && z <= q[3] + 0.5f)
                {
                    return i;
                }
            }

            return -1;
        }

        static bool SameOpenGround(StreetSegment a, StreetSegment b)
        {
            for (var d = 0f; d <= a.Length; d += 1f)
            {
                var (x, z, _, _) = a.At(d);
                var square = SquareAt(x, z);
                if (square >= 0 && Touches(b, (bx, bz) => SquareAt(bx, bz) == square))
                {
                    return true;
                }
            }

            return false;
        }

        // Samples the street's whole surface (centre line and both edges) every metre.
        static bool Touches(StreetSegment s, System.Func<float, float, bool> test)
        {
            for (var d = 0f; d <= s.Length + 0.5f; d += 1f)
            {
                var (x, z, tx, tz) = s.At(d);
                var h = s.Width * 0.5f;
                if (test(x, z) || test(x - tz * h, z + tx * h) || test(x + tz * h, z - tx * h))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
