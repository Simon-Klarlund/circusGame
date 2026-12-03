using System.Linq;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class BrailaExpansionTests
    {
        [Test]
        public void TheNewBoxesStayOnLandAndAwayFromTheOldTownAndTheLot()
        {
            var oldTown = new TownRect(-30f, -30f, 170f, 145f);
            foreach (var box in new[] { BrailaExpansion.CentreBox, BrailaExpansion.PortBox, BrailaExpansion.FarSuburbBox })
            {
                Assert.IsTrue(BrailaWater.IsLand(box.MinX, box.MinZ) && BrailaWater.IsLand(box.MaxX, box.MaxZ));
                Assert.IsFalse(box.Overlaps(oldTown));
            }
        }

        [Test]
        public void PropsStandOnLandOrBobInTheDanubeAndNeverOnARoad()
        {
            foreach (var prop in BrailaExpansion.Props())
            {
                var afloat = prop.Kind == PortPropKind.Boat || prop.Kind == PortPropKind.Pontoon;
                var bridge = prop.Kind == PortPropKind.SuspensionBridge;
                Assert.Greater(prop.Scale, 0f);
                if (bridge)
                {
                    Assert.IsTrue(BrailaWater.IsOpenWater(prop.X, prop.Z), "the bridge crosses the water");
                }
                else if (afloat)
                {
                    Assert.IsTrue(BrailaWater.IsOpenWater(prop.X, prop.Z), $"{prop.Kind} at {prop.X},{prop.Z} is not in the water");
                }
                else
                {
                    Assert.IsTrue(BrailaWater.IsLand(prop.X, prop.Z), $"{prop.Kind} at {prop.X},{prop.Z}");
                    // The boulevard's lamps and beds stand on its kerb and verge, which the street margin counts as road.
                    Assert.IsTrue(prop.X < 130f || !BrailaTownLayout.IsOnStreet(prop.X, prop.Z), $"{prop.Kind} at {prop.X},{prop.Z} is on a road");
                }
            }

            Assert.AreEqual(BrailaExpansion.CraneZ.Length, BrailaExpansion.Props().Count(p => p.Kind == PortPropKind.Crane));
        }

        [Test]
        public void RoundaboutsAndFlowerBedsStayOnTheBoulevardAndOffTheTreesAndLamps()
        {
            var props = BrailaExpansion.Props();
            var roundabouts = props.Where(p => p.Kind == PortPropKind.Roundabout).ToList();
            Assert.AreEqual(BrailaExpansion.RoundaboutX.Length, roundabouts.Count);
            foreach (var r in roundabouts)
            {
                Assert.AreEqual(BrailaExpansion.BoulevardZ, r.Z);
                Assert.IsTrue(BrailaExpansion.CentreBox.Contains(r.X, r.Z));
                var fromFan = BrailaTownLayout.FanX - r.X;
                Assert.IsTrue(BrailaTownLayout.RingRadii.Any(radius => System.Math.Abs(radius - fromFan) < 0.01f), "on a crossing of the boulevard and a ring");
                foreach (var tree in BrailaExpansion.TreeLines().SelectMany(l => l.Trees))
                {
                    var dx = tree.X - r.X;
                    var dz = tree.Z - r.Z;
                    Assert.Greater(dx * dx + dz * dz, PortMeshes.RoundaboutRadius * PortMeshes.RoundaboutRadius, $"tree at {tree.X},{tree.Z} inside a roundabout");
                }
            }

            var beds = props.Where(p => p.Kind == PortPropKind.FlowerBed).ToList();
            Assert.GreaterOrEqual(beds.Count, 3);
            foreach (var bed in beds)
            {
                Assert.That(bed.Z, Is.InRange(BrailaExpansion.BoulevardZ - 6f, BrailaExpansion.BoulevardZ + 6f));
                foreach (var r in roundabouts)
                {
                    var dx = bed.X - r.X;
                    var dz = bed.Z - r.Z;
                    Assert.Greater(dx * dx + dz * dz, (PortMeshes.RoundaboutRadius + 2f) * (PortMeshes.RoundaboutRadius + 2f), $"bed at {bed.X},{bed.Z} touches a roundabout");
                }

                foreach (var tree in BrailaExpansion.TreeLines().SelectMany(l => l.Trees))
                {
                    Assert.Greater((tree.X - bed.X) * (tree.X - bed.X) + (tree.Z - bed.Z) * (tree.Z - bed.Z), 2.2f * 2.2f, $"bed at {bed.X},{bed.Z} on a tree");
                }
            }
        }

        [Test]
        public void AvenueTreesStandOnLandOffTheRoads()
        {
            var lines = BrailaExpansion.TreeLines();
            Assert.GreaterOrEqual(lines.Sum(l => l.Trees.Count), 20);
            foreach (var tree in lines.SelectMany(l => l.Trees))
            {
                Assert.IsTrue(BrailaWater.IsLand(tree.X, tree.Z));
                // The boulevard's rows grow on its verge by design; the promenade's must keep off every road.
                Assert.IsTrue(tree.X < 130f || !BrailaTownLayout.IsOnStreet(tree.X, tree.Z), $"tree on a road at {tree.X},{tree.Z}");
                if (tree.X < 130f)
                {
                    // The boulevard's trees keep out of the rings' way: a tree is never on a ring.
                    foreach (var ring in BrailaTownLayout.CentreStreets.Where(street => street.IsArc))
                    {
                        Assert.Greater(ring.DistanceTo(tree.X, tree.Z), ring.Width * 0.5f, $"tree on {ring.Name} at {tree.X},{tree.Z}");
                    }
                }
            }
        }

        [Test]
        public void PavingStaysInsideTheBoulevard()
        {
            var strips = BrailaExpansion.BoulevardPaving();
            Assert.Greater(strips.Count, 6);
            foreach (var strip in strips)
            {
                Assert.That(strip.Colour, Is.InRange(0, BrailaExpansion.PavingColours - 1));
                Assert.GreaterOrEqual(strip.Rect.MinZ, BrailaExpansion.BoulevardZ - 10f);
                Assert.LessOrEqual(strip.Rect.MaxZ, BrailaExpansion.BoulevardZ + 10f);
                Assert.GreaterOrEqual(strip.Rect.MinX, BrailaExpansion.BoulevardMinX);
                Assert.LessOrEqual(strip.Rect.MaxX, BrailaExpansion.BoulevardMaxX);
            }
        }
    }
}
