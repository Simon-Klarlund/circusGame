using System;
using System.Collections.Generic;
using System.Linq;
using CircusGame.Character;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class BuildingMeshTests
    {
        // Flat-shaded meshes keep one vertex set per face, so closure is checked on welded positions.
        static bool IsClosed(MeshData m)
        {
            var ids = new Dictionary<(long, long, long), int>();
            int Weld(int i)
            {
                var key = ((long)Math.Round(m.X(i) * 1000f), (long)Math.Round(m.Y(i) * 1000f), (long)Math.Round(m.Z(i) * 1000f));
                if (!ids.TryGetValue(key, out var id))
                {
                    id = ids.Count;
                    ids[key] = id;
                }

                return id;
            }

            var edges = new Dictionary<(int, int), int>();
            var t = m.Triangles;
            for (var i = 0; i < t.Length; i += 3)
            {
                for (var k = 0; k < 3; k++)
                {
                    var e = (Weld(t[i + k]), Weld(t[i + (k + 1) % 3]));
                    edges.TryGetValue(e, out var count);
                    edges[e] = count + 1;
                }
            }

            return edges.All(p => p.Value == 1 && edges.TryGetValue((p.Key.Item2, p.Key.Item1), out var back) && back == 1);
        }

        static TownBuilding House(BuildingKind kind, float w, float d, float h, RoofKind roof, int style, bool awning = false) =>
            new TownBuilding(kind, 0f, 0f, w, d, h, roof, 0f, style, awning, TownDistrict.Suburb);

        static void AssertSolid(string name, MeshData m)
        {
            Assert.Greater(m.TriangleCount, 0, name);
            Assert.IsTrue(IsClosed(m), $"{name} has holes or flipped faces");
            Assert.Greater(m.SignedVolume(), 0f, $"{name} faces inwards");
        }

        [Test]
        public void ShapeBuildingBlocksAreClosedAndOutward()
        {
            var box = new MeshData();
            SolidShapes.ChamferBox(box, 1f, 0f, 2f, 6f, 3f, 5f, 0.2f, 0.9f);
            AssertSolid("ChamferBox", box);
            Assert.AreEqual(44, box.TriangleCount);
            Assert.That(box.SignedVolume(), Is.InRange(6f * 3f * 5f * 0.95f, 6f * 3f * 5f));

            var block = new MeshData();
            SolidShapes.Block(block, 0f, 0f, 0f, 1f, 2f, 3f, 0.9f);
            AssertSolid("Block", block);
            Assert.AreEqual(6f, block.SignedVolume(), 0.001f);

            var pyramid = new MeshData();
            SolidShapes.Pyramid(pyramid, 0f, 0f, 0f, 2f, 2f, 3f, 0.9f);
            AssertSolid("Pyramid", pyramid);
            Assert.AreEqual(4f, pyramid.SignedVolume(), 0.001f);
        }

        [Test]
        public void RoofsAreClosedSolids()
        {
            AssertSolid("Gable", RoofMeshes.Gable(8f, 6f, 2f, 0.5f, 0.3f, 0.1f, 0.5f));
            AssertSolid("Gable no sag", RoofMeshes.Gable(8f, 6f, 2f, 0.5f, 0.3f, 0f, 0f));
            AssertSolid("LeanTo", RoofMeshes.LeanTo(2.2f, 2.2f, 0.5f, 0.25f, 0.15f, 0.4f));
            AssertSolid("Hip long X", RoofMeshes.Hip(9f, 6f, 2f, 0.4f, 0.3f, 0.3f));
            AssertSolid("Hip long Z", RoofMeshes.Hip(6f, 9f, 2f, 0.4f, 0.3f, 0f));
            AssertSolid("Spire", RoofMeshes.Hip(5f, 5f, 6f, 0.35f, 0.3f, 0f));
            AssertSolid("Parapet", RoofMeshes.Parapet(8f, 6f));
            Assert.AreEqual(26, RoofMeshes.Gable(8f, 6f, 2f, 0.5f, 0.3f, 0.1f, 0f).TriangleCount);
        }

        [Test]
        public void GableRoofSagsInTheMiddleAndOverhangs()
        {
            var flat = RoofMeshes.Gable(10f, 6f, 2f, 0.5f, 0.3f, 0f, 0f);
            var sagged = RoofMeshes.Gable(10f, 6f, 2f, 0.5f, 0.3f, 0.15f, 0f);
            float Top(MeshData m, float x) => Enumerable.Range(0, m.VertexCount).Where(i => Math.Abs(m.X(i) - x) < 0.01f).Max(i => m.Y(i));
            Assert.AreEqual(Top(flat, 0f) - 0.15f, Top(sagged, 0f), 0.001f);
            Assert.AreEqual(Top(flat, -5.3f), Top(sagged, -5.3f), 0.001f, "the ends do not move");
            Assert.Greater(Enumerable.Range(0, flat.VertexCount).Max(i => flat.Z(i)), 3f, "the eaves overhang the 6 m span");
        }

        static IEnumerable<TownBuilding> Samples()
        {
            foreach (var style in new[] { 0, 1, 2, 3 })
            {
                yield return House(BuildingKind.House, 8.5f, 6.5f, 3.5f, RoofKind.Pitched, style);
                yield return House(BuildingKind.House, 10.5f, 7f, 6f, RoofKind.Pitched, style);
                yield return House(BuildingKind.House, 9f, 6.5f, 6f, RoofKind.Flat, style);
                yield return House(BuildingKind.Row, 9f, 9f, 9.6f, RoofKind.Pitched, style, true);
                yield return House(BuildingKind.Row, 6f, 7f, 6.4f, RoofKind.Flat, style, true);
                yield return House(BuildingKind.Shed, 2.2f, 2.2f, 2.2f, RoofKind.Flat, style);
                yield return House(BuildingKind.Warehouse, 19f, 12f, 6.5f, RoofKind.Pitched, style);
                yield return House(BuildingKind.Warehouse, 12f, 9f, 7f, RoofKind.Flat, style);
            }

            yield return House(BuildingKind.Kiosk, 3f, 3f, 2.7f, RoofKind.Flat, 3, true);
            yield return House(BuildingKind.Tavern, 12f, 8f, 6.4f, RoofKind.Pitched, 4);
            yield return House(BuildingKind.Bakery, 9f, 7f, 6.4f, RoofKind.Pitched, 1, true);
            yield return House(BuildingKind.Church, 10f, 18f, 9f, RoofKind.Pitched, 0);
            yield return House(BuildingKind.Tower, 5f, 5f, 15f, RoofKind.Pitched, 0);
            yield return House(BuildingKind.Pier, 1.5f, 8f, 4.4f, RoofKind.Flat, 0);
            foreach (var style in new[] { 0, 1, 2 })
            {
                yield return House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, style);
                yield return House(BuildingKind.Neoclassical, 14f, 13f, 14.4f, RoofKind.Pitched, style);
            }

            yield return House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 7);
            yield return House(BuildingKind.Neoclassical, 21.5f, 16f, 14.4f, RoofKind.Pitched, 7);
            yield return House(BuildingKind.Neoclassical, 14f, 16f, 10.8f, RoofKind.Pitched, 4);
            yield return House(BuildingKind.Row, 12f, 9f, 9.6f, RoofKind.Pitched, 2, true);
            yield return House(BuildingKind.House, 14f, 8f, 6f, RoofKind.Pitched, 0);
            yield return House(BuildingKind.Mill, 40f, 18f, 17f, RoofKind.Pitched, 0);
            yield return House(BuildingKind.Mill, 14f, 8f, 8f, RoofKind.Pitched, 2);
            yield return House(BuildingKind.Silo, 9f, 9f, 26f, RoofKind.Flat, 0);
            yield return House(BuildingKind.MillChimney, 3.4f, 3.4f, 46f, RoofKind.Flat, 0);
        }

        static bool IsTallSolid(BuildingKind kind) => kind == BuildingKind.Silo || kind == BuildingKind.MillChimney;

        static bool IsLandmark(BuildingKind kind) =>
            kind == BuildingKind.Church || kind == BuildingKind.Tower || kind == BuildingKind.Warehouse || kind == BuildingKind.Tavern || kind == BuildingKind.Bakery
            || kind == BuildingKind.Neoclassical || kind == BuildingKind.Mill || IsTallSolid(kind);

        [Test]
        public void EveryBuildingKindStaysInItsTriangleBudget()
        {
            foreach (var b in Samples())
            {
                var parts = BuildingMeshes.Build(b);
                var limit = IsLandmark(b.Kind) ? BuildingMeshes.LandmarkTriangles : BuildingMeshes.HouseTriangles;
                Assert.LessOrEqual(parts.TriangleCount, limit, $"{b.Kind} {b.Width}x{b.Depth}x{b.Height} style {b.Style}");
                var far = BuildingMeshes.BuildFar(b);
                var farLimit = IsLandmark(b.Kind) ? BuildingMeshes.FarLandmarkTriangles : BuildingMeshes.FarHouseTriangles;
                Assert.LessOrEqual(far.TriangleCount, farLimit, $"far {b.Kind} {b.Width}x{b.Depth}x{b.Height} style {b.Style}");
                Assert.GreaterOrEqual(parts.TriangleCount, far.TriangleCount, $"{b.Kind} detail never has fewer triangles than far");
                AssertSolid($"far {b.Kind} walls", far.Walls);
                Assert.Greater(parts.Walls.TriangleCount, 0);
                AssertSolid($"{b.Kind} walls", parts.Walls);
            }
        }

        [Test]
        public void PortPropsStayInTheirBudgetAndAreFinite()
        {
            foreach (PortPropKind kind in Enum.GetValues(typeof(PortPropKind)))
            {
                var parts = PortMeshes.Build(kind);
                Assert.Greater(parts.Main.TriangleCount, 0, kind.ToString());
                Assert.LessOrEqual(parts.Main.TriangleCount + parts.Accent.TriangleCount, PortMeshes.PropTriangles, kind.ToString());
                foreach (var m in new[] { parts.Main, parts.Accent })
                {
                    for (var i = 0; i < m.VertexCount; i++)
                    {
                        Assert.IsFalse(float.IsNaN(m.X(i) + m.Y(i) + m.Z(i)) || float.IsInfinity(m.X(i) + m.Y(i) + m.Z(i)), kind.ToString());
                        Assert.That(m.Shade(i), Is.InRange(0f, 1f), kind.ToString());
                    }
                }
            }
        }

        [Test]
        public void TypicalHousesAreAFewHundredTriangles()
        {
            var b = House(BuildingKind.House, 8.5f, 6.5f, 6f, RoofKind.Pitched, 1);
            Assert.That(BuildingMeshes.BuildFar(b).TriangleCount, Is.InRange(200, 800), "the far version keeps the old budget");
            Assert.That(BuildingMeshes.Build(b).TriangleCount, Is.InRange(600, BuildingMeshes.HouseTriangles), "close up it has real relief");
        }

        [Test]
        public void DetailedBuildingsHaveAtLeastTwiceTheFarTriangles()
        {
            foreach (var b in Samples().Where(s => BuildingMeshes.HasDetail(s.Kind)))
            {
                var near = BuildingMeshes.Build(b).TriangleCount;
                var far = BuildingMeshes.BuildFar(b).TriangleCount;
                Assert.GreaterOrEqual(near, far * 2, $"{b.Kind} {b.Width}x{b.Depth}x{b.Height} style {b.Style}: {near} vs {far}");
            }

            foreach (var b in Samples().Where(s => !BuildingMeshes.HasDetail(s.Kind)))
            {
                Assert.AreEqual(BuildingMeshes.BuildFar(b).TriangleCount, BuildingMeshes.Build(b).TriangleCount, b.Kind.ToString());
            }
        }

        [Test]
        public void NeoclassicalFrontsCarryTheirReliefAndTheTurretOnlyOnTheCornerStyle()
        {
            var plain = BuildingMeshes.Build(House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 2));
            var corner = BuildingMeshes.Build(House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 7));
            Assert.Greater(plain.TriangleCount, 2500, "an arcade, pilasters, balconies, cornice, dormers and seams");
            Assert.Greater(corner.Roof.TriangleCount, plain.Roof.TriangleCount + 150, "the dome");
            Assert.Greater(corner.Trim.TriangleCount, 0);
            float Top(MeshData m) => m.Positions.Where((v, i) => i % 3 == 1).Max();
            Assert.Greater(Top(corner.Roof), Top(plain.Roof) + 0.5f, "the dome rises above the hip roof");
            Assert.IsTrue(BuildingFacade.HasTurret(House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 15)));
            Assert.IsFalse(BuildingFacade.HasTurret(House(BuildingKind.Neoclassical, 13.5f, 14f, 10.8f, RoofKind.Pitched, 7)), "narrow fronts have no turret");
            Assert.IsFalse(BuildingFacade.HasTurret(House(BuildingKind.House, 18f, 14f, 10.8f, RoofKind.Pitched, 7)));
            Assert.AreNotEqual(BuildingMeshes.Key(House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 2)),
                BuildingMeshes.Key(House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 7)));
        }

        [Test]
        public void EveryMeshPartIsFiniteWithShadesInRange()
        {
            foreach (var b in Samples().Where(s => !IsTallSolid(s.Kind)))
            {
                foreach (var parts in new[] { BuildingMeshes.Build(b), BuildingMeshes.BuildFar(b) })
                {
                    foreach (var m in new[] { parts.Walls, parts.Roof, parts.Trim, parts.Awning })
                    {
                        Assert.IsTrue(m.Positions.All(v => !float.IsNaN(v) && !float.IsInfinity(v)), b.Kind.ToString());
                        Assert.IsTrue(m.Shades.All(v => v >= 0f && v <= 1f), b.Kind.ToString());
                        Assert.IsTrue(m.Triangles.All(i => i >= 0 && i < m.VertexCount), b.Kind.ToString());
                    }
                }
            }
        }

        [Test]
        public void FacadePiecesAreSolidAndOutward()
        {
            var dome = new MeshData();
            FacadeDetail.OnionDome(dome, 0f, 0f, 0f, 1.8f);
            AssertSolid("Onion dome", dome);
            Assert.That(dome.TriangleCount, Is.InRange(100, 300));

            var turret = new MeshData();
            SolidShapes.Cylinder(turret, 0f, 0f, 0f, 1.6f, 10f, 12, 0.9f);
            AssertSolid("Cylinder", turret);

            var lathe = new MeshData();
            FacadeDetail.Lathe(lathe, 0f, 0f, 0f, new[] { (3.4f, 0f), (3.4f, 0.42f), (3f, 0.42f), (0f, 0.42f) }, 16, 1f);
            AssertSolid("Lathe with a flat top", lathe);

            var window = new MeshData();
            FacadeDetail.Window(window, WallFrame.FrontWall(10f), 0f, 3f, 1.1f, 1.8f, WindowCap.Pediment, true);
            Assert.That(window.TriangleCount, Is.InRange(100, 400));
            var arch = new MeshData();
            FacadeDetail.ArchedWindow(arch, WallFrame.FrontWall(10f), 0f, 0.15f, 2f, 2.9f);
            Assert.That(arch.TriangleCount, Is.InRange(80, 200));
            foreach (var m in new[] { window, arch })
            {
                Assert.IsTrue(m.Positions.Where((v, i) => i % 3 == 2).All(z => z >= 5f - 0.001f), "relief stands in front of the wall plane");
            }
        }

        [Test]
        public void LitWindowsFollowTheFrontAndKeepOffTheTurret()
        {
            var plain = House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 2);
            var corner = House(BuildingKind.Neoclassical, 18f, 14f, 10.8f, RoofKind.Pitched, 7);
            var (floors, cols, _) = BuildingFacade.NeoBays(plain);
            Assert.AreEqual(floors * cols, BuildingFacade.LitWindows(plain).Count, "one arch and one window per upper floor in every bay");
            Assert.Less(BuildingFacade.LitWindows(corner).Count, BuildingFacade.LitWindows(plain).Count);
            Assert.IsTrue(BuildingFacade.LitWindows(corner).All(w => Math.Abs(w.X - BuildingFacade.TurretX(corner)) >= 2.3f));
            Assert.AreEqual(BuildingFacade.Windows(House(BuildingKind.House, 8.5f, 6.5f, 6f, RoofKind.Pitched, 1)).Count,
                BuildingFacade.LitWindows(House(BuildingKind.House, 8.5f, 6.5f, 6f, RoofKind.Pitched, 1)).Count);
            Assert.IsEmpty(BuildingFacade.LitWindows(House(BuildingKind.Church, 10f, 18f, 9f, RoofKind.Pitched, 0)));
        }

        [Test]
        public void MeshesStayAroundTheFootprint()
        {
            foreach (var b in Samples().Where(s => s.Kind != BuildingKind.Pier && !IsTallSolid(s.Kind)))
            {
                var parts = BuildingMeshes.Build(b);
                foreach (var m in new[] { parts.Walls, parts.Roof, parts.Trim, parts.Awning })
                {
                    for (var i = 0; i < m.VertexCount; i++)
                    {
                        Assert.IsFalse(float.IsNaN(m.X(i) + m.Y(i) + m.Z(i)));
                        Assert.LessOrEqual(Math.Abs(m.X(i)), b.Width * 0.5f + 1.3f, $"{b.Kind} x");
                        Assert.LessOrEqual(Math.Abs(m.Z(i)), b.Depth * 0.5f + 2f, $"{b.Kind} z");
                        Assert.GreaterOrEqual(m.Y(i), -0.4f, $"{b.Kind} y");
                    }
                }

                Assert.LessOrEqual(parts.Walls.Positions.Where((v, i) => i % 3 == 1).Max(), b.Height + 0.001f, "walls end at the eaves");
                Assert.GreaterOrEqual(parts.Roof.Positions.Where((v, i) => i % 3 == 1).Max(), b.Height + 0.3f, $"{b.Kind} has a roof");
            }
        }

        [Test]
        public void ShadesAreInRangeAndThePlinthIsDarker()
        {
            var parts = BuildingMeshes.Build(House(BuildingKind.House, 8.5f, 6.5f, 6f, RoofKind.Pitched, 2));
            foreach (var m in new[] { parts.Walls, parts.Roof, parts.Trim })
            {
                Assert.IsTrue(m.Shades.All(s => s >= 0f && s <= 1f));
            }

            float Mean(Func<int, bool> pick) => Enumerable.Range(0, parts.Walls.VertexCount).Where(pick).Average(i => parts.Walls.Shade(i));
            Assert.Less(Mean(i => parts.Walls.Y(i) < 0.2f), Mean(i => parts.Walls.Y(i) > 3f), "grime at the foot of the wall");
        }

        [Test]
        public void CacheKeyIgnoresSizeNoiseAndSeparatesShapes()
        {
            var a = House(BuildingKind.House, 8.62f, 6.4f, 6f, RoofKind.Pitched, 5);
            var b = House(BuildingKind.House, 8.74f, 6.6f, 6f, RoofKind.Pitched, 9);
            Assert.AreEqual(BuildingMeshes.Key(a), BuildingMeshes.Key(b), "same bucket, same style class");
            Assert.AreNotEqual(BuildingMeshes.Key(a), BuildingMeshes.Key(House(BuildingKind.House, 9.4f, 6.4f, 6f, RoofKind.Pitched, 5)));
            Assert.AreNotEqual(BuildingMeshes.Key(a), BuildingMeshes.Key(House(BuildingKind.House, 8.62f, 6.4f, 6f, RoofKind.Flat, 5)));
            var q = BuildingFacade.Quantized(a);
            Assert.AreEqual(q.Width, BuildingFacade.Quantized(q).Width);
            Assert.AreEqual(q.Height, BuildingFacade.Quantized(q).Height);
        }

        [Test]
        public void WindowsKeepOffTheDoorAndTheSmokeSitsInsideTheRoof()
        {
            var house = House(BuildingKind.House, 8.5f, 6.5f, 6f, RoofKind.Pitched, 1);
            var windows = BuildingFacade.Windows(house);
            Assert.AreEqual(5, windows.Count, "2 floors x 3 columns, one ground window given to the door");
            Assert.IsTrue(windows.Where(w => w.Y < 3f).All(w => Math.Abs(w.X - BuildingFacade.DoorX(house)) >= 1.1f));
            Assert.IsEmpty(BuildingFacade.Windows(House(BuildingKind.Church, 10f, 18f, 9f, RoofKind.Pitched, 0)));
            var (x, z, top) = BuildingFacade.Chimney(house);
            Assert.Less(Math.Abs(x), house.Width * 0.5f);
            Assert.Less(Math.Abs(z), house.Depth * 0.5f);
            Assert.Greater(top, house.Height + BuildingFacade.RoofRise(house));
        }

        [Test]
        public void FencesAndWallsAreSolidAndCheap()
        {
            var fence = StreetMeshes.Fence(10f, 1f, 0.15f);
            Assert.LessOrEqual(fence.TriangleCount, 20 * 10, "about 17 triangles per metre");
            Assert.Greater(fence.TriangleCount, 40);
            var wall = StreetMeshes.GardenWall(9f, 1.3f, 0.15f);
            Assert.LessOrEqual(wall.TriangleCount, 40 * 10);
        }

        [Test]
        public void ClockTowerIsTallAndWithinBudget()
        {
            var t = LandmarkMeshes.ClockTower();
            Assert.LessOrEqual(t.TriangleCount, 2000);
            Assert.Greater(t.Patina.Positions.Where((v, i) => i % 3 == 1).Max(), 35f);
            Assert.LessOrEqual(t.Stone.Positions.Where((v, i) => i % 3 == 0).Max(), 3.6f);
        }

        [Test]
        public void WholeTownStaysWithinTheBudget()
        {
            var blocks = BrailaTownBlocks.Generate();
            var cache = new Dictionary<string, (int Near, int Far)>();
            long near = 0, far = 0;
            foreach (var b in blocks.Buildings.Where(x => x.Kind != BuildingKind.ClockTower))
            {
                var key = BuildingMeshes.Key(b);
                if (!cache.TryGetValue(key, out var tris))
                {
                    tris = (BuildingMeshes.Build(b).TriangleCount, BuildingMeshes.BuildFar(b).TriangleCount);
                    cache[key] = tris;
                }

                near += tris.Near;
                far += tris.Far;
            }

            var walls = 0;
            foreach (var w in blocks.Walls)
            {
                var length = Math.Max(w.Rect.MaxX - w.Rect.MinX, w.Rect.MaxZ - w.Rect.MinZ);
                walls += (int)(length * (w.Kind == WallKind.Fence ? 17f : 25f));
            }

            Assert.Less(far, 400000, "houses, farms and landmarks at the far LOD");
            Assert.Less(near, 3000000, "everything at the close-up LOD (only the houses near the camera draw it)");
            Assert.Less(walls, 175000, "fences and garden walls (more suburb gardens since #496)");
            Assert.Less(cache.Count, blocks.Buildings.Count, "meshes are shared between houses of one size");
        }
    }
}
