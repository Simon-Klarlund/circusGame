using System;
using System.Linq;
using CircusGame.Police;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class BrailaTownBlocksTests
    {
        static bool IsSquareStander(BuildingKind kind) => kind == BuildingKind.Church || kind == BuildingKind.Tower || kind == BuildingKind.ClockTower;

        [Test]
        public void GenerationIsDeterministicForASeed()
        {
            var a = BrailaTownBlocks.Generate(7);
            var b = BrailaTownBlocks.Generate(7);
            Assert.AreEqual(a.Buildings.Count, b.Buildings.Count);
            Assert.AreEqual(a.Walls.Count, b.Walls.Count);
            Assert.AreEqual(a.Trees.Count, b.Trees.Count);
            Assert.AreEqual(a.Buildings[a.Buildings.Count - 1].X, b.Buildings[b.Buildings.Count - 1].X, 0.0001f);
        }

        [Test]
        public void EveryDistrictGetsHouses()
        {
            var blocks = BrailaTownBlocks.Generate();
            Assert.GreaterOrEqual(blocks.Buildings.Count, 30);
            Assert.GreaterOrEqual(blocks.Buildings.Count(b => b.Kind == BuildingKind.House), 5);
            Assert.GreaterOrEqual(blocks.Buildings.Count(b => b.Kind == BuildingKind.Row), 3);
            Assert.GreaterOrEqual(blocks.Buildings.Count(b => b.Kind == BuildingKind.Warehouse), 3);
            Assert.GreaterOrEqual(blocks.Walls.Count, 5);
        }

        [Test]
        public void NoBuildingOverlapsAStreet()
        {
            foreach (var building in BrailaTownBlocks.Generate().Buildings)
            {
                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    Assert.IsFalse(building.Rect.Overlaps(BrailaTownBlocks.StreetRect(street)), $"{building.Kind} at {building.X},{building.Z} on {street.Name}");
                }
            }
        }

        [Test]
        public void NoBuildingOverlapsASquareExceptTheOnesThePlanPutsThere()
        {
            foreach (var building in BrailaTownBlocks.Generate().Buildings.Where(b => !IsSquareStander(b.Kind)))
            {
                foreach (var square in BrailaTownLayout.Squares)
                {
                    Assert.IsFalse(building.Rect.Overlaps(new TownRect(square[0], square[1], square[2], square[3])), $"{building.Kind} at {building.X},{building.Z}");
                }
            }
        }

        [Test]
        public void NoBuildingsOverlapEachOther()
        {
            var buildings = BrailaTownBlocks.Generate().Buildings;
            for (var i = 0; i < buildings.Count; i++)
            {
                for (var j = i + 1; j < buildings.Count; j++)
                {
                    Assert.IsFalse(buildings[i].Rect.Overlaps(buildings[j].Rect), $"{buildings[i].Kind} {i} and {buildings[j].Kind} {j}");
                }
            }
        }

        [Test]
        public void NoSpotIsInsideABuildingOrWall()
        {
            var blocks = BrailaTownBlocks.Generate();
            foreach (var spot in BrailaTownLayout.Spots.Where(s => !BrailaTownBlocks.IsBuildingSpot(s.Name)))
            {
                foreach (var building in blocks.Buildings)
                {
                    Assert.IsFalse(building.Rect.Inflated(1f).Contains(spot.X, spot.Z), $"{spot.Name} is next to a {building.Kind}");
                }

                foreach (var wall in blocks.Walls)
                {
                    Assert.IsFalse(wall.Rect.Inflated(1f).Contains(spot.X, spot.Z), $"{spot.Name} is next to a wall");
                }
            }
        }

        [Test]
        public void StreetsAndAlleysStayOpenAlongTheirCentreLines()
        {
            var blocks = BrailaTownBlocks.Generate();
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                var length = Math.Abs(street.X1 - street.X0) + Math.Abs(street.Z1 - street.Z0);
                for (var d = 0f; d <= length; d += 1f)
                {
                    var t = length <= 0f ? 0f : d / length;
                    var x = street.X0 + (street.X1 - street.X0) * t;
                    var z = street.Z0 + (street.Z1 - street.Z0) * t;
                    foreach (var building in blocks.Buildings)
                    {
                        Assert.IsFalse(building.Rect.Inflated(0.5f).Contains(x, z), $"{street.Name} blocked by {building.Kind} at {x},{z}");
                    }

                    foreach (var wall in blocks.Walls)
                    {
                        Assert.IsFalse(wall.Rect.Inflated(0.2f).Contains(x, z), $"{street.Name} blocked by a wall at {x},{z}");
                    }
                }
            }
        }

        [Test]
        public void EverythingStaysInsideTheAreaAndOutsideTheLot()
        {
            var blocks = BrailaTownBlocks.Generate();
            var rects = blocks.Buildings.Select(b => b.Rect).Concat(blocks.Walls.Select(w => w.Rect));
            foreach (var rect in rects)
            {
                Assert.GreaterOrEqual(rect.MinX, BrailaWater.LandMinX);
                Assert.LessOrEqual(rect.MaxX, BrailaTownLayout.QuayEdgeX);
                Assert.GreaterOrEqual(rect.MinZ, BrailaWater.LandMinZ);
                Assert.LessOrEqual(rect.MaxZ, BrailaWater.LandMaxZ);
                Assert.IsFalse(rect.Overlaps(new TownRect(-30f, -30f, 30f, 30f)), "inside the lot");
            }
        }

        [Test]
        public void TheSuburbRingGrowsPlotsOnlyInsideItsBox()
        {
            var ring = BrailaTownBlocks.SuburbRing;
            var inRing = BrailaTownBlocks.Generate().Buildings.Where(b => b.Rect.MaxX <= BrailaTownLayout.MinX && b.Rect.MinX > -150f).ToList();
            Assert.GreaterOrEqual(inRing.Count(b => b.Kind == BuildingKind.House), 8);
            foreach (var building in inRing)
            {
                Assert.IsTrue(building.Rect.MinX >= ring.MinX && building.Rect.MaxX <= ring.MaxX, $"{building.Kind} at {building.X},{building.Z}");
            }
        }

        [Test]
        public void PiecesThatRuntimeCodePlacesAreClearOfGeneratedBuildingsAndWalls()
        {
            // Runtime-only positions (EasterEggLocations, LotSpots.PosterSpots, the police station) copied from docs/braila-town.md.
            var blocks = BrailaTownBlocks.Generate();
            var rects = new System.Collections.Generic.List<TownRect>
            {
                new TownRect(PoliceTuning.StationMinX, PoliceTuning.StationMinZ, PoliceTuning.StationMaxX, PoliceTuning.StationMaxZ),
            };
            foreach (var house in new[] { new[] { -16f, 56f }, new[] { 72f, -12f }, new[] { 58f, 88f } })
            {
                rects.Add(new TownRect(house[0] - 3.5f, house[1] - 3.5f, house[0] + 3.5f, house[1] + 3.5f));
            }

            foreach (var poster in new[] { new[] { 36f, 20f }, new[] { 50f, 38f }, new[] { 84f, 98f } })
            {
                rects.Add(new TownRect(poster[0] - 1f, poster[1] - 1f, poster[0] + 1f, poster[1] + 1f));
            }

            foreach (var rect in rects)
            {
                Assert.IsFalse(blocks.Buildings.Any(b => b.Rect.Overlaps(rect)), $"a building overlaps ({rect.MinX},{rect.MinZ})");
                Assert.IsFalse(blocks.Walls.Any(w => w.Rect.Overlaps(rect)), $"a wall overlaps ({rect.MinX},{rect.MinZ})");
            }
        }

        [Test]
        public void TheUniquePiecesStandAtTheirPlanSpots()
        {
            var buildings = BrailaTownBlocks.Generate().Buildings;
            AssertNear(buildings, BuildingKind.Kiosk, 50f, 8f);
            AssertNear(buildings, BuildingKind.Tavern, 110f, -10f);
            AssertNear(buildings, BuildingKind.Bakery, 66f, 100f);
            AssertNear(buildings, BuildingKind.Church, 46f, 138f);
            AssertNear(buildings, BuildingKind.ClockTower, 100f, 128f);
        }

        [Test]
        public void TheOldCentreMillAndPortStandWhereThePlanPutsThem()
        {
            var buildings = BrailaTownBlocks.Generate().Buildings;
            Assert.GreaterOrEqual(buildings.Count(b => b.Kind == BuildingKind.Neoclassical), 20);
            Assert.IsTrue(buildings.Where(b => b.Kind == BuildingKind.Neoclassical).All(b => b.District == TownDistrict.Centre && b.Floors >= 3));
            Assert.AreEqual(1, buildings.Count(b => b.Kind == BuildingKind.MillChimney));
            AssertNear(buildings, BuildingKind.MillChimney, BrailaExpansion.ChimneyX, BrailaExpansion.ChimneyZ);
            Assert.AreEqual(BrailaExpansion.ChimneyHeight, buildings.First(b => b.Kind == BuildingKind.MillChimney).Height);
            Assert.AreEqual(6, buildings.Count(b => b.Kind == BuildingKind.Silo));
            Assert.GreaterOrEqual(buildings.Count(b => b.Kind == BuildingKind.Mill), 4);
        }

        [Test]
        public void EveryBuildingStandsOnLandAndNeverInTheWater()
        {
            foreach (var building in BrailaTownBlocks.Generate().Buildings)
            {
                foreach (var body in BrailaWater.Bodies)
                {
                    Assert.IsFalse(building.Rect.Overlaps(body.Rect), $"{building.Kind} at {building.X},{building.Z} is in {body.Name}");
                }
            }
        }

        static void AssertNear(System.Collections.Generic.IReadOnlyList<TownBuilding> buildings, BuildingKind kind, float x, float z)
        {
            var found = buildings.First(b => b.Kind == kind);
            Assert.LessOrEqual(Math.Abs(found.X - x), 3f, kind.ToString());
            Assert.LessOrEqual(Math.Abs(found.Z - z), 3f, kind.ToString());
        }
    }
}
