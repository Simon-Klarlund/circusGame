using System;
using System.Collections.Generic;
using System.Linq;
using CircusGame.Police;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class BrailaCountrysideTests
    {
        static readonly TownRect s_Area = new TownRect(BrailaTownLayout.AreaMinX, BrailaTownLayout.AreaMinZ, BrailaTownLayout.QuayEdgeX, BrailaTownLayout.AreaMaxZ);

        [Test]
        public void TheAreaIsAboutOneKilometreSquare()
        {
            Assert.AreEqual(1000f, BrailaTownLayout.AreaMaxX - BrailaTownLayout.AreaMinX, 1f);
            Assert.AreEqual(1000f, BrailaTownLayout.AreaMaxZ - BrailaTownLayout.AreaMinZ, 1f);
        }

        [Test]
        public void TheOldTownStaysWhereItWasInsideTheArea()
        {
            Assert.AreEqual(-30f, BrailaTownLayout.MinX);
            Assert.AreEqual(170f, BrailaTownLayout.MaxX);
            Assert.AreEqual(168f, BrailaTownLayout.QuayEdgeX);
            foreach (var spot in BrailaTownLayout.Spots)
            {
                Assert.IsTrue(BrailaTownLayout.IsWalkable(spot.X, spot.Z), spot.Name);
                Assert.IsTrue(spot.X >= BrailaTownLayout.MinX && spot.X <= BrailaTownLayout.MaxX && spot.Z >= BrailaTownLayout.MinZ && spot.Z <= BrailaTownLayout.MaxZ, spot.Name);
            }
        }

        [Test]
        public void EveryRoadStaysInsideTheAreaAndOutOfTheRiver()
        {
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                var rect = BrailaTownBlocks.StreetRect(street);
                Assert.IsTrue(Inside(s_Area, rect), street.Name);
                Assert.LessOrEqual(rect.MaxX, BrailaTownLayout.QuayEdgeX, street.Name);
            }
        }

        [Test]
        public void RoadsKeepClearOfTheRoadInAndTheRidges()
        {
            var roadIn = new TownRect(BrailaTownLayout.RoadInX - BrailaTownLayout.RoadInHalfWidth, BrailaTownLayout.AreaMinZ - 100f,
                BrailaTownLayout.RoadInX + BrailaTownLayout.RoadInHalfWidth, BrailaTownLayout.MinZ);
            foreach (var street in BrailaTownLayout.OuterStreets)
            {
                Assert.IsFalse(BrailaTownBlocks.StreetRect(street).Overlaps(roadIn), street.Name);
                foreach (var ridge in BrailaCountryside.Ridges())
                {
                    Assert.Greater(street.DistanceTo(ridge.X, ridge.Z), ridge.Radius + 2f, $"{street.Name} runs into a ridge at {ridge.X},{ridge.Z}");
                }
            }
        }

        [Test]
        public void FarmsStandInsideTheAreaOffTheRoadsAndApart()
        {
            var farms = BrailaCountryside.FarmBuildings();
            Assert.AreEqual(32, farms.Count);
            var roads = BrailaTownLayout.AllStreets.Select(BrailaTownBlocks.StreetRect).ToList();
            for (var i = 0; i < farms.Count; i++)
            {
                var rect = farms[i].Rect;
                Assert.IsTrue(Inside(BrailaCountryside.Inner, rect), $"farm building {i}");
                Assert.IsFalse(roads.Any(r => rect.Inflated(1f).Overlaps(r)), $"farm building {i} is on a road");
                Assert.IsFalse(rect.Overlaps(BrailaCountryside.RoadInCorridor), $"farm building {i} is on the road in");
                Assert.IsFalse(rect.Overlaps(new TownRect(-32f, -32f, 170f, 172f)), $"farm building {i} is in the town");
                for (var j = i + 1; j < farms.Count; j++)
                {
                    Assert.IsFalse(rect.Overlaps(farms[j].Rect), $"farm buildings {i} and {j}");
                }
            }
        }

        [Test]
        public void FieldsAndGrovesAreInsideOffTheRoadsAndNotInTheRiver()
        {
            var content = BrailaCountryside.Generate();
            Assert.GreaterOrEqual(content.Fields.Count, 2);
            Assert.GreaterOrEqual(content.Forests.Count, 2);
            var blockers = BrailaCountryside.Blockers();
            foreach (var field in content.Fields)
            {
                Assert.IsTrue(Inside(BrailaCountryside.Inner, field.Rect));
                Assert.IsFalse(blockers.Any(b => field.Rect.Overlaps(b)), $"field at {field.Rect.MinX},{field.Rect.MinZ}");
            }

            foreach (var forest in content.Forests)
            {
                var box = new TownRect(forest.X - forest.Radius, forest.Z - forest.Radius, forest.X + forest.Radius, forest.Z + forest.Radius);
                Assert.IsTrue(Inside(BrailaCountryside.Inner, box));
                Assert.IsFalse(blockers.Any(b => box.Overlaps(b)), $"grove at {forest.X},{forest.Z}");
                Assert.Greater(forest.Trees.Count, 20);
                foreach (var tree in forest.Trees)
                {
                    Assert.IsTrue(BrailaTownLayout.IsWalkable(tree.X, tree.Z));
                    Assert.IsFalse(BrailaTownLayout.IsOnStreet(tree.X, tree.Z), $"tree on a road at {tree.X},{tree.Z}");
                }
            }
        }

        [Test]
        public void BankTreesStayOnTheBankOutsideTheTownStretch()
        {
            var patches = BrailaCountryside.BankTrees();
            Assert.GreaterOrEqual(patches.Sum(p => p.Trees.Count), 50);
            foreach (var tree in patches.SelectMany(p => p.Trees))
            {
                Assert.Less(tree.X, BrailaTownLayout.QuayEdgeX);
                Assert.Greater(tree.X, 150f + 3f);
                Assert.IsFalse(tree.Z > BrailaTownLayout.MinZ - 5f && tree.Z < BrailaTownLayout.MaxZ + 5f);
            }
        }

        [Test]
        public void TheRidgesFormAClosedRingExceptTheRoadGap()
        {
            var ridges = BrailaCountryside.Ridges();
            var west = BrailaTownLayout.AreaMinX + BrailaCountryside.RidgeInset;
            var south = BrailaTownLayout.AreaMinZ + BrailaCountryside.RidgeInset;
            var north = BrailaTownLayout.AreaMaxZ - BrailaCountryside.RidgeInset;
            var east = BrailaTownLayout.QuayEdgeX;
            for (var t = 0f; t <= north - south; t += 1f)
            {
                Assert.IsTrue(Covered(ridges, west, south + t), $"hole in the west edge at z {south + t}");
            }

            for (var x = west; x <= east; x += 1f)
            {
                Assert.IsTrue(Covered(ridges, x, north), $"hole in the north edge at x {x}");
                if (x < BrailaCountryside.RoadGapMinX || x > BrailaCountryside.RoadGapMaxX)
                {
                    Assert.IsTrue(Covered(ridges, x, south), $"hole in the south edge at x {x}");
                }
            }

            // The bank (the east side) is a collider along the whole river side, ending in the corner ridges.
            Assert.IsTrue(Covered(ridges, east, north));
            Assert.IsTrue(Covered(ridges, east, south));
        }

        [Test]
        public void TheRoadInPassesThroughTheGapAndTheGapIsAsWideAsTheBarrier()
        {
            var ridges = BrailaCountryside.Ridges();
            for (var z = BrailaTownLayout.AreaMinZ - 60f; z <= BrailaTownLayout.AreaMinZ + 60f; z += 2f)
            {
                for (var x = BrailaTownLayout.RoadInX - BrailaTownLayout.RoadInHalfWidth; x <= BrailaTownLayout.RoadInX + BrailaTownLayout.RoadInHalfWidth; x += 1f)
                {
                    Assert.IsFalse(Covered(ridges, x, z), $"a ridge blocks the road in at {x},{z}");
                }
            }

            Assert.AreEqual(24f, BrailaCountryside.RoadGapMaxX - BrailaCountryside.RoadGapMinX, 0.001f);
            Assert.AreEqual(BrailaTownLayout.AreaMinZ + BrailaCountryside.RidgeInset, BrailaCountryside.RoadBlockZ, 0.001f);
        }

        [Test]
        public void RidgesAreSteepEnoughNotToBeWalkedUp()
        {
            // The player's controller climbs 50 degrees; every ridge's foot (up to 40 % of its height) must be steeper.
            foreach (var ridge in BrailaCountryside.Ridges())
            {
                var dRadius = (BrailaCountryside.RidgeRadii[0] - BrailaCountryside.RidgeRadii[1]) * ridge.Radius;
                var dHeight = (BrailaCountryside.RidgeHeights[1] - BrailaCountryside.RidgeHeights[0]) * ridge.Height;
                Assert.Greater(Math.Atan2(dHeight, dRadius) * 180.0 / Math.PI, 60.0);
                var dRadius2 = (BrailaCountryside.RidgeRadii[1] - BrailaCountryside.RidgeRadii[2]) * ridge.Radius;
                var dHeight2 = (BrailaCountryside.RidgeHeights[2] - BrailaCountryside.RidgeHeights[1]) * ridge.Height;
                Assert.Greater(Math.Atan2(dHeight2, dRadius2) * 180.0 / Math.PI, 50.0);
                Assert.AreEqual(0f, BrailaCountryside.RidgeHeightAt(ridge, ridge.Radius), 0.001f);
                Assert.AreEqual(ridge.Height, BrailaCountryside.RidgeHeightAt(ridge, 0f), 0.001f);
            }
        }

        [Test]
        public void ThePoliceBearStaysInTown()
        {
            foreach (var point in PoliceTuning.PatrolRoute)
            {
                Assert.IsTrue(point.X >= BrailaTownLayout.MinX && point.X <= BrailaTownLayout.MaxX && point.Z >= BrailaTownLayout.MinZ && point.Z <= BrailaTownLayout.MaxZ);
            }
        }

        static bool Covered(List<FarSite> ridges, float x, float z)
        {
            foreach (var ridge in ridges)
            {
                var dx = x - ridge.X;
                var dz = z - ridge.Z;
                if (dx * dx + dz * dz <= ridge.Radius * ridge.Radius + 0.01f)
                {
                    return true;
                }
            }

            return false;
        }

        static bool Inside(TownRect outer, TownRect inner) =>
            inner.MinX >= outer.MinX && inner.MaxX <= outer.MaxX && inner.MinZ >= outer.MinZ && inner.MaxZ <= outer.MaxZ;
    }
}
