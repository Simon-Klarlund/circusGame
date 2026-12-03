using System;
using System.Collections.Generic;
using CircusGame.Art;
using CircusGame.Character;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The inside of the truck cab (#452): it stays inside the grey-box cab, in budget, out of the driver's view, and its moving parts do the right thing.</summary>
    public sealed class CabInteriorTests
    {
        const float Eps = 1e-3f;

        static void Sane(string name, MeshData m)
        {
            m.RecalculateNormals();
            Assert.Greater(m.TriangleCount, 0, name);
            var p = m.Positions;
            var n = m.Normals;
            foreach (var value in p)
            {
                Assert.IsFalse(float.IsNaN(value) || float.IsInfinity(value), name);
            }

            foreach (var index in m.Triangles)
            {
                Assert.That(index, Is.InRange(0, m.VertexCount - 1), name);
            }

            foreach (var shade in m.Shades)
            {
                Assert.That(shade, Is.InRange(0f, 1f), name);
            }

            foreach (var tint in m.Tints)
            {
                Assert.That(tint, Is.InRange(0f, 1f), name);
            }

            for (var i = 0; i < m.VertexCount; i++)
            {
                var length = Math.Sqrt(n[i * 3] * n[i * 3] + n[i * 3 + 1] * n[i * 3 + 1] + n[i * 3 + 2] * n[i * 3 + 2]);
                Assert.AreEqual(1.0, length, 0.01, name + " normal length");
            }
        }

        static void Bounds(MeshData m, out float minX, out float maxX, out float minY, out float maxY, out float minZ, out float maxZ)
        {
            minX = minY = minZ = float.MaxValue;
            maxX = maxY = maxZ = float.MinValue;
            for (var i = 0; i < m.VertexCount; i++)
            {
                minX = Math.Min(minX, m.X(i));
                maxX = Math.Max(maxX, m.X(i));
                minY = Math.Min(minY, m.Y(i));
                maxY = Math.Max(maxY, m.Y(i));
                minZ = Math.Min(minZ, m.Z(i));
                maxZ = Math.Max(maxZ, m.Z(i));
            }
        }

        [Test]
        public void EveryPartIsSaneAndTheTotalIsAboutTwoToFourThousandTriangles()
        {
            var parts = new Dictionary<string, MeshData>
            {
                ["interior"] = CabInteriorMeshes.Build(),
                ["wheel"] = CabInteriorMeshes.Wheel(),
                ["speedo needle"] = CabInteriorMeshes.Needle(CabInteriorMeshes.SpeedoNeedleLength, 0.012f, Rgb.White),
                ["small needle"] = CabInteriorMeshes.Needle(CabInteriorMeshes.SmallNeedleLength, 0.006f, Rgb.White),
                ["charm"] = CabInteriorMeshes.Charm(),
            };
            var total = 0;
            foreach (var pair in parts)
            {
                Sane(pair.Key, pair.Value);
                total += pair.Value.TriangleCount;
            }

            Assert.That(total, Is.InRange(2000, 4200), "triangles in the whole cab interior");
        }

        [Test]
        public void TheInteriorNeverLeavesTheGreyBoxCabSoTheTruckModelKeepsItsSize()
        {
            // TruckSkin's model bounds (height 2.45, width 2 to 3, front 4.2 to 4.4) belong to "Truck model"; the interior is a separate object
            // inside the cab's room, so it cannot change them. This keeps it inside that room.
            var m = CabInteriorMeshes.Build();
            Bounds(m, out var minX, out var maxX, out var minY, out var maxY, out var minZ, out var maxZ);
            Assert.GreaterOrEqual(minX, CabInteriorMeshes.CabMinX - Eps);
            Assert.LessOrEqual(maxX, CabInteriorMeshes.CabMaxX + Eps);
            Assert.GreaterOrEqual(minY, CabInteriorMeshes.CabMinY - Eps);
            Assert.LessOrEqual(maxY, CabInteriorMeshes.CabMaxY + Eps);
            Assert.GreaterOrEqual(minZ, CabInteriorMeshes.CabMinZ - Eps);
            Assert.LessOrEqual(maxZ, CabInteriorMeshes.CabMaxZ + Eps);
            Assert.Less(CabInteriorMeshes.CabMaxY, 2.45f, "under the art model's roof");
            Assert.Less(CabInteriorMeshes.CabMaxZ, 4.2f, "behind the art model's front");
        }

        [Test]
        public void NothingStandsInTheDriversViewAheadOfTheSeat()
        {
            // The eye is at about (-0.5, 2.05, 2.9) (#422). Between 1.72 and 2.19 m high, in front of the doors, only the windscreen and the road are seen.
            var m = CabInteriorMeshes.Build();
            for (var i = 0; i < m.VertexCount; i++)
            {
                if (m.Z(i) > 3.2f)
                {
                    Assert.That(m.Y(i) < 1.72f || m.Y(i) > 2.19f, $"vertex {i} at y {m.Y(i)}, z {m.Z(i)} is in the line of sight");
                }
            }
        }

        [Test]
        public void TheWheelTopStaysWellBelowTheEyeLine()
        {
            // Tilt of -55 degrees about x (TruckBody.SteeringWheelTilt): the wheel's local z axis is (0, 0.819, 0.574).
            var top = CabInteriorMeshes.WheelRadius + 0.012f;
            var y = CabInteriorMeshes.WheelCentre.Y + top * 0.819f;
            var z = CabInteriorMeshes.WheelCentre.Z + top * 0.574f;
            var degrees = Math.Atan2(y - 2.05, z - 2.9) * 180.0 / Math.PI;
            Assert.Less(degrees, -20.0, "the top of the rim is more than 20 degrees below the horizon seen from the driver's eye");
        }

        [Test]
        public void TheWheelIsFlatRoundTheYAxisAndAsBigAsAsked()
        {
            var m = CabInteriorMeshes.Wheel();
            Bounds(m, out var minX, out var maxX, out var minY, out var maxY, out var minZ, out var maxZ);
            Assert.AreEqual(CabInteriorMeshes.WheelRadius + 0.012f, maxX, 0.002f);
            Assert.AreEqual(-(CabInteriorMeshes.WheelRadius + 0.012f), minX, 0.002f);
            Assert.AreEqual(maxZ, -minZ, 0.01f);
            Assert.That(minY, Is.InRange(-0.07f, -0.04f), "the hub dips away from the driver");
            Assert.That(maxY, Is.InRange(0.012f, 0.03f), "the horn button stands towards the driver");
        }

        [Test]
        public void TheNeedlePointsUpFromItsHubAndTheCharmHangsBelowItsTie()
        {
            var needle = CabInteriorMeshes.Needle(0.1f, 0.012f, Rgb.White);
            Bounds(needle, out _, out _, out var minY, out var maxY, out _, out var maxZ);
            Assert.AreEqual(0.1f, maxY, Eps);
            Assert.AreEqual(-0.018f, minY, Eps, "the hub cap, 1.5 x the needle's width");
            Assert.Greater(maxZ, 0f, "faces +z, the dial's out");

            var charm = CabInteriorMeshes.Charm();
            Bounds(charm, out var minX, out var maxX, out var cMinY, out var cMaxY, out var minZ, out var maxZ2);
            Assert.LessOrEqual(cMaxY, 0.01f);
            Assert.GreaterOrEqual(cMinY, -0.25f);
            Assert.That(maxX - minX, Is.LessThan(0.12f));
            Assert.That(maxZ2 - minZ, Is.LessThan(0.12f));
        }

        [Test]
        public void TheGaugesSitOnTheDashInsideTheCab()
        {
            foreach (var hub in new[] { CabInteriorMeshes.SpeedoHub, CabInteriorMeshes.FuelHub, CabInteriorMeshes.TemperatureHub, CabInteriorMeshes.CharmAttach })
            {
                Assert.That(hub.X, Is.InRange(CabInteriorMeshes.CabMinX, CabInteriorMeshes.CabMaxX));
                Assert.That(hub.Y, Is.InRange(CabInteriorMeshes.CabMinY, CabInteriorMeshes.CabMaxY));
                Assert.That(hub.Z, Is.InRange(CabInteriorMeshes.CabMinZ, CabInteriorMeshes.CabMaxZ));
            }

            Assert.AreEqual(-0.5f, CabInteriorMeshes.SpeedoHub.X, Eps, "straight ahead of the driver");
            Assert.That(CabInteriorMeshes.SpeedoHub.Y, Is.InRange(1.5f, 1.7f));
        }

        [Test]
        public void FramesReadLeftToRightForThePersonInTheCab()
        {
            // Unity is left-handed: the viewer's right is Out x Up. Lettering on these frames must run along it.
            foreach (var f in new[]
            {
                CabInteriorMeshes.DashFront, CabInteriorMeshes.SpeedoFrame, CabShapes.DoorInside(-1, 1.1f), CabShapes.DoorInside(1, 1.1f),
                CabShapes.Tilted(new Pt(0f, 1f, 1f), 40f),
            })
            {
                var right = new Pt(f.Out.Y * f.Up.Z - f.Out.Z * f.Up.Y, f.Out.Z * f.Up.X - f.Out.X * f.Up.Z, f.Out.X * f.Up.Y - f.Out.Y * f.Up.X);
                Assert.AreEqual(f.Right.X, right.X, Eps);
                Assert.AreEqual(f.Right.Y, right.Y, Eps);
                Assert.AreEqual(f.Right.Z, right.Z, Eps);
            }

            Assert.AreEqual(1f, CabInteriorMeshes.DashFront.Right.X, Eps, "the driver looks along +z, so +x is to their right");
            Assert.AreEqual(-1f, CabInteriorMeshes.DashFront.Out.Z, Eps, "the dash front looks back at the driver");
        }

        [Test]
        public void TheDashTextFacesTheDriver()
        {
            var m = new MeshData();
            Decals.Text(m, CabInteriorMeshes.DashFront, "KM/H", 0f, 1.3f, 0.002f, 0.01f, 1f);
            m.RecalculateNormals();
            var normals = m.Normals;
            for (var i = 0; i < m.VertexCount; i++)
            {
                Assert.Less(normals[i * 3 + 2], -0.99f, "lettering on the dash looks back along -z");
            }
        }

        [Test]
        public void TorusHasSegmentsTimesSidesTimesTwoTrianglesAndIsRoundTheAxis()
        {
            var m = new MeshData();
            CabShapes.Torus(m, new Pt(1f, 2f, 3f), 0.2f, 0.01f, 12, 6, 1f);
            Assert.AreEqual(12 * 6 * 2, m.TriangleCount);
            for (var i = 0; i < m.VertexCount; i++)
            {
                var r = Math.Sqrt((m.X(i) - 1.0) * (m.X(i) - 1.0) + (m.Z(i) - 3.0) * (m.Z(i) - 3.0));
                Assert.That(r, Is.InRange(0.1899, 0.2111));
                Assert.That(m.Y(i), Is.InRange(2.0 - 0.0102, 2.0 + 0.0102));
            }
        }

        [Test]
        public void QuiltLinesRunBothDiagonalsInsideTheRectangleAndMakeDiamonds()
        {
            var lines = CabShapes.QuiltLines(-1f, 1f, 0f, 0.6f, 0.2f);
            Assert.Greater(lines.Count, 10);
            var up = 0;
            var down = 0;
            foreach (var s in lines)
            {
                foreach (var u in new[] { s.U0, s.U1 })
                {
                    Assert.That(u, Is.InRange(-1.0001f, 1.0001f));
                }

                foreach (var v in new[] { s.V0, s.V1 })
                {
                    Assert.That(v, Is.InRange(-0.0001f, 0.6001f));
                }

                Assert.AreEqual(Math.Abs(s.U1 - s.U0), Math.Abs(s.V1 - s.V0), 1e-4f, "45 degrees");
                if (s.V1 > s.V0)
                {
                    up++;
                }
                else
                {
                    down++;
                }
            }

            Assert.AreEqual(up, down, 1, "as many each way");
            Assert.IsEmpty(CabShapes.QuiltLines(0f, 1f, 0f, 1f, 0f));
            var m = new MeshData();
            Assert.AreEqual(lines.Count, CabShapes.Stitches(m, WallFrame.World, -1f, 1f, 0f, 0.6f, 0.2f, 0.001f, 0.008f, 1f));
            Assert.AreEqual(lines.Count * 2, m.TriangleCount);
        }

        [Test]
        public void WornPatchesStayInTheirRectangleAndAreTheSameEveryTime()
        {
            MeshData Make()
            {
                var m = new MeshData();
                CabShapes.Patches(m, WallFrame.World, 0f, 1f, 0f, 0.5f, 6, 0.08f, 0.004f, Rgb.Steel, Rgb.Rust, 7u);
                return m;
            }

            var a = Make();
            var b = Make();
            Assert.AreEqual(6 * 8, a.TriangleCount, "two hexagons of 4 triangles per spot");
            Bounds(a, out var minX, out var maxX, out var minY, out var maxY, out _, out _);
            Assert.GreaterOrEqual(minX, -Eps);
            Assert.LessOrEqual(maxX, 1f + Eps);
            Assert.GreaterOrEqual(minY, -Eps);
            Assert.LessOrEqual(maxY, 0.5f + Eps);
            CollectionAssert.AreEqual(a.Positions, b.Positions);
        }

        [Test]
        public void TheNeedleTurnsAcrossItsScaleAndTheSpeedometerReadsKilometresPerHour()
        {
            Assert.AreEqual(-55f, CabGaugeMath.NeedleDegrees(0f, CabGaugeMath.SpeedoHalfSweep), Eps);
            Assert.AreEqual(0f, CabGaugeMath.NeedleDegrees(0.5f, CabGaugeMath.SpeedoHalfSweep), Eps);
            Assert.AreEqual(55f, CabGaugeMath.NeedleDegrees(1f, CabGaugeMath.SpeedoHalfSweep), Eps);
            Assert.AreEqual(55f, CabGaugeMath.NeedleDegrees(7f, CabGaugeMath.SpeedoHalfSweep), Eps, "clamped");
            Assert.AreEqual(0.5f, CabGaugeMath.SpeedFraction(30f / 3.6f), Eps, "30 km/h is half of 60");
            Assert.AreEqual(CabGaugeMath.SpeedFraction(5f), CabGaugeMath.SpeedFraction(-5f), Eps, "reversing reads the same");
            Assert.Less(CabGaugeMath.SpeedFraction(11f * 1.25f), 1f, "the level 2 truck's top speed is on the scale");
        }

        [Test]
        public void SpeedIsReadFromMovementAndTeleportsAreIgnored()
        {
            Assert.AreEqual(5f, CabGaugeMath.EstimateSpeed(0.5f, 0.1f, 0f), Eps);
            Assert.AreEqual(3f, CabGaugeMath.EstimateSpeed(4000f, 0.02f, 3f), Eps, "a jump of 4 km in a frame is the road trip, not driving");
            Assert.AreEqual(3f, CabGaugeMath.EstimateSpeed(1f, 0f, 3f), Eps, "no time passed");
        }

        [Test]
        public void FollowEasesWithoutOvershootAndSpringSettlesOnItsTarget()
        {
            var v = 0f;
            for (var i = 0; i < 20; i++)
            {
                v = CabGaugeMath.Follow(v, 1f, 0.05f, 6f);
                Assert.LessOrEqual(v, 1f);
            }

            Assert.That(v, Is.InRange(0.99f, 1f));
            Assert.AreEqual(0f, CabGaugeMath.Follow(0f, 1f, 1f, 0f), Eps, "rate 0 does not move");

            var spring = new SwingSpring();
            for (var i = 0; i < 400; i++)
            {
                spring.Step(10f, 0.016f, 60f, 5f);
                Assert.IsFalse(float.IsNaN(spring.Value));
            }

            Assert.AreEqual(10f, spring.Value, 0.05f);
            spring.Step(0f, 5f, 60f, 5f);
            Assert.IsFalse(float.IsNaN(spring.Value), "a huge step stays stable");
            Assert.Less(Math.Abs(spring.Value), 50f);
        }
    }
}
