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
        static readonly TownRect s_Area = new TownRect(BrailaWater.LandMinX, BrailaWater.LandMinZ, BrailaWater.LandMaxX, BrailaWater.LandMaxZ);

        [Test]
        public void TheAreaIsAboutTwoKilometresSquare()
        {
            Assert.AreEqual(2000f, BrailaTownLayout.AreaMaxX - BrailaTownLayout.AreaMinX, 1f);
            Assert.AreEqual(2000f, BrailaTownLayout.AreaMaxZ - BrailaTownLayout.AreaMinZ, 1f);
            Assert.AreEqual(1000f, BrailaWater.LandMaxX - BrailaWater.LandMinX, 700f);
            Assert.GreaterOrEqual(BrailaWater.LandMaxZ - BrailaWater.LandMinZ, 1500f);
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
        public void EveryRoadStaysOnTheIslandAndOutOfTheRiver()
        {
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                foreach (var rect in BrailaTownBlocks.StreetRects(street))
                {
                    Assert.IsTrue(Inside(s_Area, rect), street.Name);
                    Assert.LessOrEqual(rect.MaxX, BrailaTownLayout.QuayEdgeX, street.Name);
                }
            }
        }

        [Test]
        public void OuterRoadsKeepClearOfTheCauseway()
        {
            var causeway = new TownRect(BrailaTownLayout.RoadInX - BrailaWater.CausewayHalfWidth, BrailaWater.CausewayMinZ,
                BrailaTownLayout.RoadInX + BrailaWater.CausewayHalfWidth, BrailaWater.CausewayMaxZ + 30f);
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                Assert.IsFalse(BrailaTownBlocks.StreetRects(street).Any(r => r.Overlaps(causeway)), street.Name);
            }
        }

        [Test]
        public void FarmsStandInsideTheAreaOffTheRoadsAndApart()
        {
            var farms = BrailaCountryside.FarmBuildings();
            Assert.GreaterOrEqual(farms.Count, 48);
            Assert.AreEqual(0, farms.Count % 4);
            var roads = BrailaTownLayout.AllStreets.SelectMany(s => BrailaTownBlocks.StreetRects(s)).ToList();
            for (var i = 0; i < farms.Count; i++)
            {
                var rect = farms[i].Rect;
                Assert.IsTrue(Inside(BrailaCountryside.Inner, rect), $"farm building {i}");
                Assert.IsFalse(roads.Any(r => rect.Inflated(1f).Overlaps(r)), $"farm building {i} is on a road");
                Assert.IsFalse(rect.Overlaps(BrailaExpansion.FarSuburbBox) || rect.Overlaps(BrailaExpansion.CentreBox), $"farm building {i} is in the suburb or the centre");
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
                Assert.Greater(forest.Trees.Count, forest.Radius >= 20f ? 20 : 6); // quarter-cell copses are half size
                foreach (var tree in forest.Trees)
                {
                    Assert.IsTrue(BrailaTownLayout.IsWalkable(tree.X, tree.Z));
                    Assert.IsFalse(BrailaTownLayout.IsOnStreet(tree.X, tree.Z), $"tree on a road at {tree.X},{tree.Z}");
                }
            }
        }

        [Test]
        public void ShoreTreesStayOnLandOffRoadsAndOutOfTheTownStretch()
        {
            var patches = BrailaCountryside.ShoreTrees();
            Assert.GreaterOrEqual(patches.Sum(p => p.Trees.Count), 200);
            foreach (var tree in patches.SelectMany(p => p.Trees))
            {
                Assert.IsTrue(BrailaWater.IsLand(tree.X, tree.Z), $"tree in the water at {tree.X},{tree.Z}");
                Assert.IsFalse(BrailaTownLayout.IsOnStreet(tree.X, tree.Z), $"tree on a road at {tree.X},{tree.Z}");
                Assert.IsFalse(tree.X > 150f && tree.Z > BrailaExpansion.CentreBox.MinZ && tree.Z < BrailaExpansion.PortBox.MaxZ, $"willow on the town's quay at {tree.X},{tree.Z}");
            }
        }

        [Test]
        public void TheSouthFarmRoadIsLinedWithTreesOnLandOffTheRoadsAndClearOfFields()
        {
            var trees = BrailaCountryside.RoadsideTrees().Trees;
            Assert.GreaterOrEqual(trees.Count, 25);
            var fields = BrailaCountryside.Generate().Fields;
            foreach (var tree in trees)
            {
                Assert.IsTrue(BrailaWater.IsLand(tree.X, tree.Z));
                Assert.IsFalse(BrailaTownLayout.IsOnStreet(tree.X, tree.Z), $"tree on a road at {tree.X},{tree.Z}");
                Assert.IsFalse(fields.Any(f => f.Rect.Contains(tree.X, tree.Z)), $"tree in a field at {tree.X},{tree.Z}");
            }
        }

        [Test]
        public void TheWestTracksAreLinedWithTreesOffRoadsFieldsAndBuildings()
        {
            var patches = BrailaCountryside.TrackTrees();
            Assert.AreEqual(3, patches.Count);
            var fields = BrailaCountryside.Generate().Fields;
            var buildings = BrailaTownBlocks.Generate().Buildings;
            var total = 0;
            foreach (var patch in patches)
            {
                foreach (var tree in patch.Trees)
                {
                    total++;
                    Assert.IsTrue(BrailaWater.IsLand(tree.X, tree.Z));
                    Assert.IsFalse(BrailaTownLayout.IsOnStreet(tree.X, tree.Z), $"tree on a road at {tree.X},{tree.Z}");
                    Assert.IsFalse(fields.Any(f => f.Rect.Contains(tree.X, tree.Z)), $"tree in a field at {tree.X},{tree.Z}");
                    Assert.IsFalse(buildings.Any(b => b.DistanceTo(tree.X, tree.Z) < 5f), $"tree by a building at {tree.X},{tree.Z}");
                }
            }

            Assert.GreaterOrEqual(total, 25);
        }

        [Test]
        public void TheRoadBlockSitsOnTheMiddleOfTheCausewayAndTheGapIsAsWideAsIt()
        {
            Assert.AreEqual(16f, BrailaCountryside.RoadGapMaxX - BrailaCountryside.RoadGapMinX, 0.001f);
            Assert.IsTrue(BrailaWater.OnCauseway(BrailaTownLayout.RoadInX, BrailaCountryside.RoadBlockZ));
            Assert.AreEqual((BrailaWater.CausewayMinZ + BrailaWater.CausewayMaxZ) * 0.5f, BrailaCountryside.RoadBlockZ, 0.001f);
        }

        [Test]
        public void ThePoliceBearStaysInTown()
        {
            foreach (var point in PoliceTuning.PatrolRoute)
            {
                Assert.IsTrue(point.X >= BrailaTownLayout.MinX && point.X <= BrailaTownLayout.MaxX && point.Z >= BrailaTownLayout.MinZ && point.Z <= BrailaTownLayout.MaxZ);
            }
        }

        static bool Inside(TownRect outer, TownRect inner) =>
            inner.MinX >= outer.MinX && inner.MaxX <= outer.MaxX && inner.MinZ >= outer.MinZ && inner.MaxZ <= outer.MaxZ;
    }
}
