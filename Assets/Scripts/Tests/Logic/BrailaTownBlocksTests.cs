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
                    if (IsTurned(building) || !street.IsAxisAligned)
                    {
                        // A turned building or a curved street: measured from the street's edge, exactly (never off by more than half a metre, on the safe side).
                        Assert.GreaterOrEqual(BrailaTownBlocks.ClearanceTo(building, street), -0.01f, $"{building.Kind} at {building.X},{building.Z} on {street.Name}");
                    }
                    else
                    {
                        Assert.IsFalse(building.Rect.Overlaps(BrailaTownBlocks.StreetRect(street)), $"{building.Kind} at {building.X},{building.Z} on {street.Name}");
                    }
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
                    if (!buildings[i].Rect.Overlaps(buildings[j].Rect))
                    {
                        continue;
                    }

                    // The boxes round turned buildings overlap more than the buildings do: ask the exact test.
                    Assert.IsFalse(buildings[i].Overlaps(buildings[j]), $"{buildings[i].Kind} {i} and {buildings[j].Kind} {j}");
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
                for (var d = 0f; d <= street.Length; d += 1f)
                {
                    var (x, z, _, _) = street.At(d);
                    foreach (var building in blocks.Buildings)
                    {
                        Assert.Greater(building.DistanceTo(x, z), 0.5f, $"{street.Name} blocked by {building.Kind} at {x},{z}");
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
            // The south suburb (#496) lies west of the lot too, but south of the ring's box.
            var inRing = BrailaTownBlocks.Generate().Buildings.Where(b => b.Rect.MaxX <= BrailaTownLayout.MinX && b.Rect.MinX > -150f && b.Rect.MinZ >= ring.MinZ - 2f).ToList();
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

        static bool IsTurned(TownBuilding b) => Math.Abs(b.Yaw / 90f - Math.Round(b.Yaw / 90f)) > 1e-3;

        [Test]
        public void TheOldCentreHasTurnedFrontsAlongTheRingsAndRadials()
        {
            var centre = BrailaTownBlocks.Generate().Buildings.Where(b => b.Kind == BuildingKind.Neoclassical).ToList();
            Assert.GreaterOrEqual(centre.Count(IsTurned), 40, "fronts at an angle");
            Assert.LessOrEqual(centre.Count, 260, "the budget: the old centre stays a few hundred fronts");

            // A front looks back at the street it stands on: half a metre out of its front is within a few metres of a ring or radial.
            foreach (var building in centre.Where(IsTurned))
            {
                var (fx, fz) = building.Forward;
                var x = building.X + fx * (building.Depth * 0.5f + 0.5f);
                var z = building.Z + fz * (building.Depth * 0.5f + 0.5f);
                Assert.Less(BrailaTownLayout.CentreStreets.Min(street => street.DistanceTo(x, z)), 9f, $"front at {building.X},{building.Z} faces away from the streets");
            }
        }

        [Test]
        public void CornersAtTheCrossingsGetTheTurret()
        {
            var turrets = BrailaTownBlocks.Generate().Buildings.Where(BuildingFacade.HasTurret).ToList();
            var atCrossings = turrets.Count(b =>
            {
                var (fx, fz) = b.Forward;
                return BrailaTownLayout.IsNearFanJunction(b.X + fz * (b.Width * 0.5f - 1.7f) + fx * (b.Depth * 0.5f), b.Z - fx * (b.Width * 0.5f - 1.7f) + fz * (b.Depth * 0.5f), 12f);
            });
            Assert.GreaterOrEqual(atCrossings, 8, "domed corner buildings at ring and radial crossings");
        }

        [Test]
        public void TurnedBuildingsMeasureExactly()
        {
            var b = new TownBuilding(BuildingKind.Neoclassical, 10f, 20f, 20f, 10f, 10f, RoofKind.Pitched, 45f, 0, false, TownDistrict.Centre);
            Assert.AreEqual(0f, b.DistanceTo(10f, 20f), 0.001f);
            // Its front looks along (sin 45, cos 45): half the depth out along that is the front edge.
            var edge = (X: 10f + 5f * (float)Math.Sin(Math.PI / 4), Z: 20f + 5f * (float)Math.Cos(Math.PI / 4));
            Assert.AreEqual(0f, b.DistanceTo(edge.X, edge.Z), 0.001f);
            Assert.AreEqual(3f, b.DistanceTo(edge.X + 3f * (float)Math.Sin(Math.PI / 4), edge.Z + 3f * (float)Math.Cos(Math.PI / 4)), 0.001f);

            var neighbour = new TownBuilding(BuildingKind.Neoclassical, 10f + 14f, 20f, 20f, 10f, 10f, RoofKind.Pitched, 0f, 0, false, TownDistrict.Centre);
            Assert.IsTrue(b.Overlaps(neighbour), "the 45 degree box reaches 14 m sideways");
            var far = new TownBuilding(BuildingKind.Neoclassical, 10f + 30f, 20f, 20f, 10f, 10f, RoofKind.Pitched, 0f, 0, false, TownDistrict.Centre);
            Assert.IsFalse(b.Overlaps(far));
        }

        static void AssertNear(System.Collections.Generic.IReadOnlyList<TownBuilding> buildings, BuildingKind kind, float x, float z)
        {
            var found = buildings.First(b => b.Kind == kind);
            Assert.LessOrEqual(Math.Abs(found.X - x), 3f, kind.ToString());
            Assert.LessOrEqual(Math.Abs(found.Z - z), 3f, kind.ToString());
        }
    }
}
