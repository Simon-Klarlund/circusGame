using System;
using System.Collections.Generic;
using System.Linq;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The old centre's rings and radial streets (#461): arcs behave like streets everywhere the layout is asked.</summary>
    public sealed class CurvedStreetTests
    {
        static StreetSegment Quarter => StreetSegment.Arc("Quarter", 0f, 0f, 10f, 0f, 90f, 4f, StreetKind.Asphalt);

        [Test]
        public void AnArcKnowsItsEndsLengthAndPoints()
        {
            var arc = Quarter;
            Assert.IsTrue(arc.IsArc);
            Assert.IsFalse(arc.IsAxisAligned);
            Assert.AreEqual(10f, arc.X0, 0.001f);
            Assert.AreEqual(0f, arc.Z0, 0.001f);
            Assert.AreEqual(0f, arc.X1, 0.001f);
            Assert.AreEqual(10f, arc.Z1, 0.001f);
            Assert.AreEqual(10f * (float)Math.PI * 0.5f, arc.Length, 0.001f);

            var middle = arc.At(arc.Length * 0.5f);
            Assert.AreEqual(10f * (float)Math.Cos(Math.PI / 4), middle.X, 0.001f);
            Assert.AreEqual(10f * (float)Math.Sin(Math.PI / 4), middle.Z, 0.001f);
            Assert.AreEqual(1f, middle.TangentX * middle.TangentX + middle.TangentZ * middle.TangentZ, 0.001f);
            Assert.Less(middle.TangentX, 0f, "angles grow from +x towards +z, so the street turns left");
        }

        [Test]
        public void DistanceToAnArcIsMeasuredFromTheCurveNotTheChord()
        {
            var arc = Quarter;
            var diagonal = 10f * (float)Math.Cos(Math.PI / 4);
            Assert.AreEqual(0f, arc.DistanceTo(diagonal, diagonal), 0.001f, "on the curve");
            Assert.AreEqual(3f, arc.DistanceTo(diagonal * 1.3f, diagonal * 1.3f), 0.001f, "3 m outside");
            Assert.AreEqual(10f, arc.DistanceTo(0f, 0f), 0.001f, "the centre of the circle is a radius away");
            Assert.AreEqual(5f, arc.DistanceTo(15f, 0f), 0.001f, "past the end: the distance to the end point");
            Assert.AreEqual(10f, arc.DistanceTo(10f, -10f), 0.001f);
        }

        [Test]
        public void NearestPointOnAnArcTurnsAcrossTheZeroAngle()
        {
            var wrapped = StreetSegment.Arc("Across zero", 0f, 0f, 10f, 350f, 370f, 4f, StreetKind.Asphalt);
            Assert.AreEqual(0f, wrapped.DistanceTo(10f, 0f), 0.001f);
            Assert.AreEqual(2f, wrapped.DistanceTo(12f, 0f), 0.001f);
            Assert.Greater(wrapped.DistanceTo(-10f, 0f), 15f);
        }

        [Test]
        public void ArcsAreWalkableAndOnTheStreetEverywhereAlongTheirCentreLine()
        {
            foreach (var street in BrailaTownLayout.CentreStreets)
            {
                for (var d = 0f; d <= street.Length; d += 2f)
                {
                    var p = street.At(d);
                    Assert.IsTrue(BrailaTownLayout.IsWalkable(p.X, p.Z), $"{street.Name} at {p.X},{p.Z}");
                    Assert.IsTrue(BrailaTownLayout.IsOnStreet(p.X, p.Z), $"{street.Name} at {p.X},{p.Z}");
                    Assert.AreEqual(0f, street.DistanceTo(p.X, p.Z), 0.01f, street.Name);
                }
            }
        }

        [Test]
        public void ARingEdgeCountsAsStreetAndAFarPointDoesNot()
        {
            var ring2 = BrailaTownLayout.CentreStreets.First(s => s.Name == "Ring 2");
            Assert.IsTrue(BrailaTownLayout.IsOnStreet(BrailaTownLayout.FanX - ring2.Radius - ring2.Width * 0.5f + 0.2f, BrailaTownLayout.FanZ));

            // Mid-block between ring 2 and ring 3, between the boulevard and the next radial: nothing is near.
            var angle = 190.0 * Math.PI / 180.0;
            Assert.IsFalse(BrailaTownLayout.IsOnStreet((float)(BrailaTownLayout.FanX + 95.0 * Math.Cos(angle)), (float)(BrailaTownLayout.FanZ + 95.0 * Math.Sin(angle))));
        }

        [Test]
        public void ThePortSquareIsOpenGroundThatStopsAtTheQuayRoad()
        {
            Assert.IsTrue(BrailaTownLayout.IsOnStreet(BrailaTownLayout.FanX - 25f, BrailaTownLayout.FanZ + 5f));
            Assert.IsTrue(BrailaTownLayout.IsWalkable(BrailaTownLayout.FanX - 25f, BrailaTownLayout.FanZ + 5f));
            Assert.IsFalse(BrailaTownLayout.IsOnStreet(165f, BrailaTownLayout.FanZ), "the promenade east of the quay road is not part of the square");
            Assert.IsFalse(BrailaTownLayout.AllStreets.Any(s => s.Name == "Port square"));

            // No house stands on it, and the ground strip is a half disc: its edge is at the radius.
            foreach (var b in BrailaTownBlocks.Generate().Buildings)
            {
                Assert.Greater(b.DistanceTo(BrailaTownLayout.FanX, BrailaTownLayout.FanZ), BrailaTownLayout.PortSquareRadius, $"{b.Kind} at {b.X},{b.Z}");
            }

            var strip = StreetStrip.Build(BrailaTownLayout.PortSquare, 0f, BrailaTownLayout.PortSquare.Width * 0.5f, 2f);
            for (var i = 0; i < strip.VertexCount; i += 2)
            {
                var edge = (float)Math.Sqrt((strip.X[i] - BrailaTownLayout.FanX) * (strip.X[i] - BrailaTownLayout.FanX) + (strip.Z[i] - BrailaTownLayout.FanZ) * (strip.Z[i] - BrailaTownLayout.FanZ));
                Assert.AreEqual(BrailaTownLayout.PortSquareRadius, edge, 0.01f);
                Assert.LessOrEqual(strip.X[i], BrailaTownLayout.FanX + 0.01f);
            }
        }

        [Test]
        public void TheFanHasThreeRingsAndFiveRadialsAroundTheQuay()
        {
            var arcs = BrailaTownLayout.CentreStreets.Where(s => s.IsArc && s.Name.StartsWith("Ring")).ToList();
            Assert.AreEqual(3, arcs.Count, "3 to 4 concentric semicircular boulevards");
            foreach (var ring in arcs)
            {
                Assert.AreEqual(BrailaTownLayout.FanX, ring.CentreX);
                Assert.AreEqual(BrailaTownLayout.FanZ, ring.CentreZ);
                Assert.AreEqual(180f, ring.EndDeg - ring.StartDeg, 25f, "a semicircle, less the bit under the quay road");
                Assert.AreEqual(BrailaTownLayout.FanX - 4f, ring.X0, 0.01f, "ends at the quay road's west kerb, not over its cobbles");
                Assert.AreEqual(BrailaTownLayout.FanX - 4f, ring.X1, 0.01f);
            }

            var radials = BrailaTownLayout.CentreStreets.Where(s => !s.IsArc).ToList();
            Assert.That(radials.Count, Is.InRange(4, 10));
            Assert.AreEqual(1, radials.Count(s => s.Kind == StreetKind.Boulevard));
            var boulevard = radials.First(s => s.Kind == StreetKind.Boulevard);
            Assert.IsTrue(boulevard.IsAxisAligned);
            Assert.AreEqual(20f, boulevard.Width);
            foreach (var radial in radials)
            {
                // Every radial starts on the first ring (the asphalt ones at its outer kerb) and ends on the last, pointing away from the fan's centre.
                Assert.AreEqual(BrailaTownLayout.RingRadii[0] + (radial.Kind == StreetKind.Boulevard ? 0f : BrailaTownLayout.RingWidths[0] * 0.5f), Distance(radial.X0, radial.Z0, BrailaTownLayout.FanX, BrailaTownLayout.FanZ), 0.05f, radial.Name);
                Assert.AreEqual(BrailaTownLayout.RingRadii[BrailaTownLayout.RingRadii.Length - 1], Distance(radial.X1, radial.Z1, BrailaTownLayout.FanX, BrailaTownLayout.FanZ), 0.05f, radial.Name);
                Assert.Less(radial.X1, BrailaTownLayout.FanX, radial.Name + " fans out to the west");
            }
        }

        [Test]
        public void TheFanStaysSouthEastOfTheLotAndSouthOfTheOldTown()
        {
            // The lot is to double to 120 x 120 m (#496): the fan keeps clear of that and stays south of the old town's south lane (z -4).
            var bigLot = new TownRect(-64f, -64f, 64f, 64f);
            foreach (var street in BrailaTownLayout.CentreStreets.Append(BrailaTownLayout.PortSquare))
            {
                Assert.LessOrEqual(street.Bounds.MaxZ, -30f, street.Name + " stays south of the old town");
                foreach (var rect in BrailaTownBlocks.StreetRects(street))
                {
                    Assert.IsFalse(rect.Overlaps(bigLot), street.Name + " stays off the lot");
                }
            }

            Assert.Less(BrailaTownLayout.FanZ, 0f, "the lot is north-west of the fan");
            Assert.Greater(BrailaTownLayout.FanX, 0f);
        }

        [Test]
        public void EverySpotKeepsItsPlanNumbersAndStaysOffTheFan()
        {
            var expected = new (string Name, float X, float Z)[]
            {
                ("Ring centre", 0f, 12f), ("Ticket booth", -0.6f, -5f), ("Prep room centre", -11.5f, 12f), ("Back room centre", 0f, 24.75f),
                ("Caravan parked", -14f, 25f), ("Truck on arrival", -12f, -4f), ("Parking field", -21f, 5f), ("Stefan entrance", -26f, -22f),
                ("Truck night parking", 14f, 24f), ("East gate", 30f, 14f), ("Kiosk", 50f, 8f), ("Port square", 130f, -150f), ("Tavern", 110f, -10f),
                ("Police station door", 90f, 18f), ("Drop-off 1", 59f, 103f), ("Drop-off 2", 46f, 120f), ("Drop-off 3", 150f, 90f),
                ("Vasile", 164f, -162f), ("Rodica", 66f, 108f), ("Petru", 126f, -132f), ("Fortune teller", 58f, 88f),
                ("Clock tower", 100f, 128f), ("Church", 46f, 138f), ("Church square", 53f, 125f),
            };
            Assert.AreEqual(expected.Length, BrailaTownLayout.Spots.Length);
            foreach (var (name, x, z) in expected)
            {
                var spot = BrailaTownLayout.Spots.First(s => s.Name == name);
                Assert.AreEqual(x, spot.X, 0.0001f, name);
                Assert.AreEqual(z, spot.Z, 0.0001f, name);
                foreach (var street in BrailaTownLayout.CentreStreets)
                {
                    Assert.Greater(street.DistanceTo(x, z), street.Width * 0.5f, $"{name} is on {street.Name}");
                }

                // The port square itself, and the two townsfolk who stand on it (#496), are the only spots on it.
                Assert.AreEqual(name == "Port square" || name == "Petru", BrailaTownLayout.IsInPortSquare(x, z, 0f), $"{name} and the port square");
            }
        }

        [Test]
        public void TheFanIsConnectedToTheQuayRoadAndTheCircusRoad()
        {
            var network = BrailaTownLayout.CentreStreets.Concat(BrailaTownLayout.OuterStreets.Where(s => s.Name == "Quay road south"))
                .Concat(BrailaTownLayout.FarSuburbStreets.Where(s => s.Name.StartsWith("Circus"))).ToList();
            var reached = new HashSet<string> { "Quay road south" };
            var queue = new Queue<StreetSegment>();
            queue.Enqueue(network.First(s => s.Name == "Quay road south"));
            while (queue.Count > 0)
            {
                var from = queue.Dequeue();
                foreach (var other in network.Where(s => !reached.Contains(s.Name)))
                {
                    if (Touches(from, other))
                    {
                        reached.Add(other.Name);
                        queue.Enqueue(other);
                    }
                }
            }

            foreach (var street in network)
            {
                Assert.IsTrue(reached.Contains(street.Name), street.Name + " is cut off");
            }
        }

        [Test]
        public void TheFanKeepsClearOfTheRoadInAndTheWater()
        {
            foreach (var street in BrailaTownLayout.CentreStreets)
            {
                foreach (var rect in BrailaTownBlocks.StreetRects(street))
                {
                    Assert.LessOrEqual(rect.MaxX, BrailaTownLayout.QuayEdgeX, street.Name);
                    Assert.IsFalse(BrailaWater.Bodies.Any(b => b.Rect.Overlaps(rect)), street.Name);
                }
            }
        }

        [Test]
        public void PostersNearARingFaceIt()
        {
            var ring = BrailaTownLayout.CentreStreets.First(s => s.Name == "Ring 3");
            // A board on the ring's outer verge, between two radials, looks back at the ring (towards the fan's centre).
            var angle = 190.0 * Math.PI / 180.0;
            var x = (float)(BrailaTownLayout.FanX + (ring.Radius + 7f) * Math.Cos(angle));
            var z = (float)(BrailaTownLayout.FanZ + (ring.Radius + 7f) * Math.Sin(angle));
            Assert.IsTrue(BrailaTownLayout.TryFaceNearestStreet(x, z, 15f, out var dx, out var dz));
            Assert.AreEqual(1f, dx * dx + dz * dz, 0.001f);
            Assert.AreEqual((float)-Math.Cos(angle), dx, 0.02f);
            Assert.AreEqual((float)-Math.Sin(angle), dz, 0.02f);
        }

        [Test]
        public void StripsAreUpFacingAndFollowTheCurve()
        {
            var ring = BrailaTownLayout.CentreStreets.First(s => s.Name == "Ring 3");
            var strip = StreetStrip.Build(ring, 0f, ring.Width * 0.5f, 1f);
            Assert.AreEqual(strip.X.Count, strip.Z.Count);
            Assert.AreEqual(0, strip.Triangles.Count % 3);
            Assert.GreaterOrEqual(strip.Triangles.Count / 3, (int)(ring.Length / StreetStrip.StepMetres) * 2, "a few metres per step");
            for (var i = 0; i < strip.Triangles.Count; i += 3)
            {
                var a = strip.Triangles[i];
                var b = strip.Triangles[i + 1];
                var c = strip.Triangles[i + 2];
                // Unity's winding: the normal is (b - a) x (c - a); on the ground plane only its y component matters.
                var normalY = (strip.Z[b] - strip.Z[a]) * (strip.X[c] - strip.X[a]) - (strip.X[b] - strip.X[a]) * (strip.Z[c] - strip.Z[a]);
                Assert.Greater(normalY, 0f, "a triangle that faces down or is flipped");
            }

            for (var i = 0; i < strip.VertexCount; i += 2)
            {
                var right = Distance(strip.X[i], strip.Z[i], BrailaTownLayout.FanX, BrailaTownLayout.FanZ);
                var left = Distance(strip.X[i + 1], strip.Z[i + 1], BrailaTownLayout.FanX, BrailaTownLayout.FanZ);
                Assert.AreEqual(ring.Radius + ring.Width * 0.5f, right, 0.01f, "the right edge is the outer edge of a ring");
                Assert.AreEqual(ring.Radius - ring.Width * 0.5f, left, 0.01f);
            }
        }

        static float Distance(float x0, float z0, float x1, float z1) => (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));

        // Two streets touch when their bands meet: some point on one's centre line is within the sum of the half widths of the other's.
        static bool Touches(StreetSegment a, StreetSegment b)
        {
            var reach = a.Width * 0.5f + b.Width * 0.5f + 0.5f;
            for (var d = 0f; d <= a.Length; d += 1f)
            {
                var p = a.At(d);
                if (b.DistanceTo(p.X, p.Z) <= reach)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void AKerbStripLeavesOutTheStepsTheSkipRuleNames()
        {
            var street = new StreetSegment("Test", 0f, 0f, 30f, 0f, 8f, StreetKind.Asphalt);
            var whole = StreetStrip.Build(street, 3.85f, 0.15f, 2f);
            var cut = StreetStrip.Build(street, 3.85f, 0.15f, 2f, (x, z) => x > 10f && x < 20f);
            Assert.AreEqual(whole.VertexCount, cut.VertexCount);
            Assert.Less(cut.Triangles.Count, whole.Triangles.Count);
            for (var t = 0; t < cut.Triangles.Count; t++)
            {
                var x = cut.X[cut.Triangles[t]];
                Assert.IsFalse(x > 12.5f && x < 17.5f, "no kerb left in the middle of the crossing");
            }
        }

        [Test]
        public void NoRadialOrRingIsDrawnOverAnotherSurface()
        {
            // Rings and radials are drawn above every grid street (BrailaTown.CurvedStreet), so their ends must stop at a kerb, not on another
            // surface (road tour 1: the rings' asphalt on the quay's cobbles, the radials' asphalt on ring 1).
            foreach (var street in BrailaTownLayout.CentreStreets)
            {
                if (street.IsAxisAligned)
                {
                    continue;
                }

                foreach (var end in new[] { street.At(0f), street.At(street.Length) })
                {
                    foreach (var other in BrailaTownLayout.AllStreets)
                    {
                        if (other.Name != street.Name && other.Kind != street.Kind && other.Kind != StreetKind.Dirt)
                        {
                            Assert.GreaterOrEqual(other.DistanceTo(end.X, end.Z), other.Width * 0.5f - 0.05f, street.Name + " ends on " + other.Name);
                        }
                    }
                }
            }
        }

        [Test]
        public void NoStreetEndRunsOnPastTheStreetItJoins()
        {
            // BrailaTown runs a grid street's end on by EndCap where it meets another street; the cap must stay on that street and not poke out
            // beyond its far side onto the grass (the police door's dirt patch, tour 5).
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (!street.IsAxisAligned)
                {
                    continue;
                }

                var ends = new[] { (P: street.At(0f), Sign: -1f), (P: street.At(street.Length), Sign: 1f) };
                foreach (var (p, sign) in ends)
                {
                    var cap = BrailaTownLayout.EndCap(street, p.X, p.Z);
                    if (cap <= 0f)
                    {
                        continue;
                    }

                    var capX = p.X + p.TangentX * sign * (cap - 0.05f);
                    var capZ = p.Z + p.TangentZ * sign * (cap - 0.05f);
                    var covered = BrailaTownLayout.IsInPortSquare(capX, capZ, 0.1f);
                    foreach (var other in BrailaTownLayout.AllStreets)
                    {
                        covered |= other.Name != street.Name && other.DistanceTo(capX, capZ) <= other.Width * 0.5f + 0.1f;
                    }

                    foreach (var square in BrailaTownLayout.Squares)
                    {
                        covered |= capX >= square[0] - 0.1f && capX <= square[2] + 0.1f && capZ >= square[1] - 0.1f && capZ <= square[3] + 0.1f;
                    }

                    Assert.IsTrue(covered, $"{street.Name} runs on past the street it joins at {capX:0.0}, {capZ:0.0}");
                }
            }
        }
    }
}
