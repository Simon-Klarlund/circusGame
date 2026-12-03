using System;
using System.Collections.Generic;
using System.Linq;
using CircusGame.Art;
using CircusGame.Character;
using CircusGame.Night;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Brands, lettering and the generated vehicle and item meshes (#450): shapes, budgets, outward faces and colours.</summary>
    public sealed class VehicleItemMeshTests
    {
        static void AssertSane(string name, MeshData m)
        {
            Assert.Greater(m.TriangleCount, 0, name);
            var p = m.Positions;
            var n = m.Normals;
            var s = m.Shades;
            var t = m.Tints;
            Assert.AreEqual(m.VertexCount * 3, p.Length, name);
            Assert.AreEqual(m.VertexCount * 3, n.Length, name + " normals");
            Assert.AreEqual(m.VertexCount, s.Length, name + " shades");
            Assert.AreEqual(m.VertexCount * 3, t.Length, name + " tints");
            foreach (var value in p)
            {
                Assert.IsFalse(float.IsNaN(value) || float.IsInfinity(value), name);
            }

            foreach (var index in m.Triangles)
            {
                Assert.That(index, Is.InRange(0, m.VertexCount - 1), name);
            }

            foreach (var shade in s)
            {
                Assert.That(shade, Is.InRange(0f, 1f), name);
            }

            foreach (var tint in t)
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

            return edges.All(pair => pair.Value == 1 && edges.TryGetValue((pair.Key.Item2, pair.Key.Item1), out var back) && back == 1);
        }

        [Test]
        public void FontHasEveryLetterAndDigitInThreeByFive()
        {
            foreach (var c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789&'-. ")
            {
                var rows = BlockFont.Glyph(c);
                Assert.AreEqual(BlockFont.GlyphHeight, rows.Length, c.ToString());
                foreach (var row in rows)
                {
                    Assert.AreEqual(BlockFont.GlyphWidth, row.Length, c.ToString());
                }
            }

            Assert.AreEqual('A', BlockFont.Fold('ă', out var above));
            Assert.AreEqual(1, above);
            Assert.AreEqual('S', BlockFont.Fold('ș', out var below));
            Assert.AreEqual(-1, below);
            Assert.AreEqual('D', BlockFont.Fold('d', out var none));
            Assert.AreEqual(0, none);
            Assert.AreEqual(35, BlockFont.WidthInPixels("CARPATICA"));
        }

        [Test]
        public void TextMergesRowsIntoQuadsAndMarksCountOne()
        {
            Assert.AreEqual(5, Decals.Text(new MeshData(), WallFrame.World, "I", 0f, 0f, 0.01f, 0f, 1f));
            Assert.AreEqual(8, Decals.Text(new MeshData(), WallFrame.World, "A", 0f, 0f, 0.01f, 0f, 1f));
            Assert.AreEqual(9, Decals.Text(new MeshData(), WallFrame.World, "Ă", 0f, 0f, 0.01f, 0f, 1f));
            Assert.AreEqual(0, Decals.Text(new MeshData(), WallFrame.World, "", 0f, 0f, 0.01f, 0f, 1f));
        }

        [Test]
        public void TextIsCentredAndFacesOutwards()
        {
            var m = new MeshData();
            var quads = Decals.Text(m, WallFrame.World, "CARPATICA", 1f, 2f, 0.01f, 0f, 1f);
            m.RecalculateNormals();
            Assert.AreEqual(quads * 2, m.TriangleCount);
            Bounds(m, out var minX, out var maxX, out var minY, out var maxY, out _, out _);
            Assert.AreEqual(1f - 0.175f, minX, 1e-4f);
            Assert.AreEqual(1f + 0.175f, maxX, 1e-4f);
            Assert.AreEqual(2f - 0.02f, minY, 1e-4f);
            Assert.AreEqual(2f + 0.03f, maxY, 1e-4f);
            var normals = m.Normals;
            for (var i = 0; i < m.VertexCount; i++)
            {
                Assert.Greater(normals[i * 3 + 2], 0.99f, "decal faces +z, the wall's out");
            }
        }

        [Test]
        public void TextRoundACylinderSitsOnItAndFacesAwayFromTheAxis()
        {
            var m = new MeshData();
            var quads = Decals.TextAround(m, 0f, 0f, 0f, 0.033f, -(float)Math.PI * 0.5f, "URSUL", 0.0024f, 0.0004f, 1f);
            Assert.Greater(quads, 20);
            m.RecalculateNormals();
            var normals = m.Normals;
            for (var i = 0; i < m.VertexCount; i++)
            {
                var radius = Math.Sqrt(m.X(i) * m.X(i) + m.Z(i) * m.Z(i));
                Assert.AreEqual(0.0334, radius, 0.0002);
                Assert.Less(m.Z(i), 0f, "faces -z as asked");
                var outward = normals[i * 3] * m.X(i) + normals[i * 3 + 2] * m.Z(i);
                Assert.Greater(outward, 0f);
            }
        }

        [Test]
        public void EveryLogoStaysInsideItsSizeAndFacesOutwards()
        {
            foreach (LogoShape shape in Enum.GetValues(typeof(LogoShape)))
            {
                var m = new MeshData();
                Decals.Logo(m, WallFrame.World, shape, 0f, 0f, 0.1f, 0f, 1f);
                m.RecalculateNormals();
                Assert.Greater(m.TriangleCount, 0, shape.ToString());
                Assert.Less(m.TriangleCount, 40, shape.ToString());
                for (var i = 0; i < m.VertexCount; i++)
                {
                    Assert.LessOrEqual(Math.Abs(m.X(i)), 0.05001f, shape.ToString());
                    Assert.LessOrEqual(Math.Abs(m.Y(i)), 0.05001f, shape.ToString());
                    Assert.Greater(m.Normals[i * 3 + 2], 0.99f, shape.ToString());
                }
            }
        }

        [Test]
        public void BrandsAreFictionalDistinctAndSetInTheFont()
        {
            Assert.AreEqual(Brands.Dunarea, Brands.ForAdditive(Additive.None));
            Assert.AreEqual(Brands.LazarLights, Brands.ForAdditive(Additive.Cherry));
            Assert.AreEqual(Brands.BaraganGold, Brands.ForAdditive(Additive.Chili));
            Assert.AreEqual(Brands.Vrajitor, Brands.ForAdditive(Additive.WizardDust));
            Assert.AreEqual(Brands.Cigarettes.Length, Brands.Cigarettes.Select(b => b.Id).Distinct().Count());

            var all = Brands.Cigarettes.Concat(new[] { Brands.UrsulBrun, Brands.Carpatica, Brands.Cerbul, Brands.CircusLazar }).ToArray();
            foreach (var brand in all)
            {
                Assert.IsNotEmpty(brand.Name, brand.Id);
                Assert.That(brand.Lines.Length, Is.InRange(1, 2), brand.Id);
                foreach (var c in brand.Name + string.Concat(brand.Lines))
                {
                    Assert.IsTrue(BlockFont.Has(c), $"{brand.Id}: no glyph for '{c}'");
                }

                foreach (var colour in new[] { brand.Primary, brand.Secondary, brand.Accent })
                {
                    Assert.That(colour.R, Is.InRange(0f, 1f));
                    Assert.That(colour.G, Is.InRange(0f, 1f));
                    Assert.That(colour.B, Is.InRange(0f, 1f));
                }
            }

            foreach (var text in new[] { Brands.PoliceText, Brands.PaperStencil, Brands.SeedText, Brands.PlateText })
            {
                foreach (var c in text)
                {
                    Assert.IsTrue(BlockFont.Has(c), $"'{text}' has no glyph for '{c}'");
                }
            }

            // The four blends must be told apart on the shelf: their pack colours differ clearly.
            for (var i = 0; i < Brands.Cigarettes.Length; i++)
            {
                for (var j = i + 1; j < Brands.Cigarettes.Length; j++)
                {
                    var a = Brands.Cigarettes[i].Primary;
                    var b = Brands.Cigarettes[j].Primary;
                    var distance = Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
                    Assert.Greater(distance, 0.3f, $"{Brands.Cigarettes[i].Id} and {Brands.Cigarettes[j].Id} look alike");
                }
            }
        }

        [Test]
        public void PackLinesFitOnAPack()
        {
            foreach (var brand in Brands.Cigarettes)
            {
                foreach (var line in brand.Lines)
                {
                    Assert.Less(BlockFont.WidthInPixels(line) * 0.0023f, 0.09f, line);
                }
            }
        }

        [Test]
        public void TyreIsClosedOutwardAndSmallerThanItsCylinder()
        {
            var m = new MeshData();
            PartShapes.Tyre(m, 0f, 0f, 0f, 0.5f, 0.3f, 20, 1f);
            m.RecalculateNormals();
            Assert.IsTrue(IsClosed(m), "tyre has holes or flipped faces");
            Assert.AreEqual(20 * 10 + 2 * 18, m.TriangleCount);
            var volume = m.SignedVolume();
            Assert.Greater(volume, 0f);
            Assert.Less(volume, (float)(Math.PI * 0.25 * 0.3));
            Assert.Greater(volume, (float)(Math.PI * 0.25 * 0.3 * 0.55));
        }

        [Test]
        public void DrumIsClosedWithTheRightVolume()
        {
            foreach (var frame in new[] { PartShapes.AlongX, PartShapes.AlongY, PartShapes.AlongZ })
            {
                var m = new MeshData();
                PartShapes.Drum(m, frame, 0f, 0f, 0f, 1f, 0.5f, 0.5f, 24, 1f);
                Assert.IsTrue(IsClosed(m));
                Assert.AreEqual(24 * 2 + 2 * 22, m.TriangleCount);
                Assert.AreEqual(Math.PI * 0.25, m.SignedVolume(), 0.05);
            }
        }

        [Test]
        public void TruckIsWithinItsBudgetAndOnTheGreyBoxFootprint()
        {
            var parts = TruckMeshes.Build();
            Assert.That(parts.TriangleCount, Is.InRange(2800, 6000));
            AssertSane("truck paint", parts.Paint);
            AssertSane("truck trim", parts.TrimData);
            foreach (var t in parts.Paint.Tints)
            {
                Assert.AreEqual(1f, t, "paint takes its colour from the material");
            }

            Bounds(parts.Paint, out var minX, out var maxX, out var minY, out var maxY, out var minZ, out var maxZ);
            Bounds(parts.TrimData, out var tMinX, out var tMaxX, out var tMinY, out var tMaxY, out var tMinZ, out var tMaxZ);
            Assert.AreEqual(-Math.Max(maxX, tMaxX), Math.Min(minX, tMinX), 0.01f, "left and right match");
            Assert.That(Math.Min(minY, tMinY), Is.InRange(-0.01f, 0.01f), "sits on the ground");
            Assert.AreEqual(2.45f, Math.Max(maxY, tMaxY), 0.02f, "TruckSkin.ModelHeight: nothing may stick up above the roof");
            Assert.That(Math.Max(maxZ, tMaxZ), Is.InRange(4.2f, 4.4f), "front bumper: at most 0.2 m ahead of TruckSkin.FrontZ (4.2)");
            Assert.That(Math.Max(maxX, tMaxX) * 2f, Is.InRange(2.0f, 3.0f), "width as ArtLibraryTests expects");
            Assert.That(Math.Min(minZ, tMinZ), Is.InRange(-4.45f, -4.2f), "tailgate and bumper");
            Assert.LessOrEqual(Math.Max(maxX, tMaxX), 1.7f);
        }

        [Test]
        public void TruckWheelsSitUnderTheAxlesAndTheHeadlightsFaceForward()
        {
            var trim = TruckMeshes.Build().TrimData;
            foreach (var side in new[] { -1, 1 })
            {
                foreach (var z in new[] { TruckMeshes.FrontAxleZ, TruckMeshes.RearAxleZ })
                {
                    // Some vertex of the tyre reaches the ground and the top of the tread right at the axle line.
                    var near = Enumerable.Range(0, trim.VertexCount).Where(i => Math.Abs(trim.Z(i) - z) < 0.01f && side * trim.X(i) > 0.9f && side * trim.X(i) < 1.3f).ToArray();
                    Assert.IsTrue(near.Any(i => trim.Y(i) < 0.001f), $"wheel {side} {z} touches the ground");
                    Assert.IsTrue(near.Any(i => Math.Abs(trim.Y(i) - 0.96f) < 0.01f), $"wheel {side} {z} is 0.96 m across");
                }
            }

            var glass = Enumerable.Range(0, trim.VertexCount).Where(i => trim.TintR(i) > 0.95f && trim.TintG(i) > 0.9f && trim.TintB(i) > 0.7f && trim.TintB(i) < 0.75f).ToArray();
            Assert.Greater(glass.Length, 20, "headlight lenses");
            Assert.IsTrue(glass.All(i => trim.Z(i) > 4f), "lenses are on the front");
        }

        [Test]
        public void CircusSignLetteringFitsTheBoardAndFacesOutOnBothSides()
        {
            foreach (var side in new[] { -1, 1 })
            {
                var m = TruckMeshes.CircusSign(side);
                AssertSane("sign " + side, m);
                Assert.That(m.TriangleCount, Is.InRange(100, 300));
                Bounds(m, out var minX, out var maxX, out var minY, out var maxY, out var minZ, out var maxZ);
                Assert.That(Math.Min(minX * side, maxX * side), Is.InRange(0.02f, 0.03f), "on the board's outer face");
                Assert.That(Math.Max(Math.Abs(minZ), Math.Abs(maxZ)), Is.InRange(0.8f, 1f), "inside the 2 m board");
                Assert.That(minY, Is.GreaterThan(-0.25f));
                Assert.That(maxY, Is.LessThan(0.25f));
                var normals = m.Normals;
                for (var i = 0; i < m.VertexCount; i++)
                {
                    Assert.Greater(normals[i * 3] * side, 0.99f, "lettering faces out of its side");
                }
            }
        }

        [Test]
        public void CarsAreWithinTheirBudgetAndPointForward()
        {
            var cars = new Dictionary<string, VehicleParts>
            {
                ["sedan"] = CarMeshes.Sedan("BR 21 DAN"),
                ["police"] = CarMeshes.Sedan("BR 07 POL", true),
                ["van"] = CarMeshes.Van("GL 90 MIH"),
            };
            foreach (var pair in cars)
            {
                Assert.That(pair.Value.TriangleCount, Is.InRange(1500, 3000), pair.Key);
                AssertSane(pair.Key + " paint", pair.Value.Paint);
                AssertSane(pair.Key + " trim", pair.Value.TrimData);
                Bounds(pair.Value.TrimData, out var minX, out var maxX, out var minY, out _, out var minZ, out var maxZ);
                Assert.That(Math.Abs(minX + maxX), Is.LessThan(0.05f), pair.Key + " is symmetric");
                Assert.That(minY, Is.InRange(-0.01f, 0.02f), pair.Key + " tyres reach the ground (a 14-gon rests on a flat side)");
                Assert.Greater(maxX, 0.85f, pair.Key);
                Assert.Less(maxX, 1.2f, pair.Key);
                Assert.Greater(maxZ - minZ, 4f, pair.Key + " length");

                // Headlights (warm white) at the front, tail lamps (red) at the back.
                var t = pair.Value.TrimData;
                var heads = Enumerable.Range(0, t.VertexCount).Where(i => t.TintR(i) > 0.95f && t.TintB(i) > 0.7f && t.TintB(i) < 0.75f).ToArray();
                var tails = Enumerable.Range(0, t.VertexCount).Where(i => Math.Abs(t.TintR(i) - Rgb.TailGlass.R) < 0.001f && Math.Abs(t.TintG(i) - Rgb.TailGlass.G) < 0.001f).ToArray();
                Assert.Greater(heads.Length, 10, pair.Key);
                Assert.Greater(tails.Length, 4, pair.Key);
                Assert.IsTrue(heads.All(i => t.Z(i) > 1.5f), pair.Key + " headlights at the front");
                Assert.IsTrue(tails.All(i => t.Z(i) < -1.5f), pair.Key + " tail lamps at the back");
            }

            // The police car carries a blue and a red light on the roof.
            var police = cars["police"].TrimData;
            Assert.IsTrue(Enumerable.Range(0, police.VertexCount).Any(i => police.TintB(i) > 0.9f && police.TintR(i) < 0.3f && police.Y(i) > 1.6f));
            Assert.IsTrue(Enumerable.Range(0, police.VertexCount).Any(i => police.TintR(i) > 0.9f && police.TintB(i) < 0.15f && police.Y(i) > 1.6f));
            Assert.Greater(cars["police"].TriangleCount, cars["sedan"].TriangleCount);
        }

        [Test]
        public void ItemsAreSmallLowPolyAndCarryTheirBrandColours()
        {
            var budgets = new Dictionary<string, (MeshData mesh, int min, int max)>
            {
                ["cigarette"] = (ItemMeshes.Cigarette(Additive.None), 40, 200),
                ["pack"] = (ItemMeshes.Pack(Additive.None), 120, 450),
                ["packCherry"] = (ItemMeshes.Pack(Additive.Cherry), 120, 450),
                ["packChili"] = (ItemMeshes.Pack(Additive.Chili), 120, 450),
                ["packWizard"] = (ItemMeshes.Pack(Additive.WizardDust), 120, 450),
                ["cigar"] = (ItemMeshes.Cigar(), 60, 250),
                ["seeds"] = (ItemMeshes.SeedPacket(), 80, 350),
                ["leaf"] = (ItemMeshes.Leaf(Rgb.Gold), 8, 8),
                ["jar"] = (ItemMeshes.Jar(Brands.LazarLights.Primary, "CHERRY", LogoShape.Star), 150, 550),
                ["bowl"] = (ItemMeshes.Bowl(), 80, 300),
                ["can"] = (ItemMeshes.BeerCan(), 150, 450),
                ["crate"] = (ItemMeshes.Crate(Brands.PaperStencil), 200, 650),
            };
            foreach (var pair in budgets)
            {
                AssertSane(pair.Key, pair.Value.mesh);
                Assert.That(pair.Value.mesh.TriangleCount, Is.InRange(pair.Value.min, pair.Value.max), pair.Key);
            }

            // A pack carries its blend's brand colour, and the four blends differ.
            foreach (var additive in new[] { Additive.None, Additive.Cherry, Additive.Chili, Additive.WizardDust })
            {
                var primary = Brands.ForAdditive(additive).Primary;
                var pack = ItemMeshes.Pack(additive);
                Assert.IsTrue(Enumerable.Range(0, pack.VertexCount).Any(i => Math.Abs(pack.TintR(i) - primary.R) < 0.001f && Math.Abs(pack.TintG(i) - primary.G) < 0.001f
                    && Math.Abs(pack.TintB(i) - primary.B) < 0.001f), additive.ToString());
            }

            // A pack stands 14 cm high, 10 wide and 4 deep with its lettering on the -z face.
            var packMesh = ItemMeshes.Pack(Additive.None);
            Bounds(packMesh, out var minX, out var maxX, out var minY, out var maxY, out var minZ, out var maxZ);
            Assert.AreEqual(0.1f, maxX - minX, 0.002f);
            Assert.AreEqual(0.14f, maxY - minY, 0.002f);
            Assert.AreEqual(0.04f, maxZ - minZ, 0.003f);
            Assert.Less(minZ, -0.0204f, "lettering stands off the front");

            // A cigarette lies along z, 16 cm.
            Bounds(ItemMeshes.Cigarette(Additive.None), out _, out _, out _, out _, out var cMinZ, out var cMaxZ);
            Assert.AreEqual(0.161f, cMaxZ - cMinZ, 0.003f);

            // A can stands 12 cm tall and 6.6 cm wide.
            Bounds(ItemMeshes.BeerCan(), out var kMinX, out var kMaxX, out var kMinY, out var kMaxY, out _, out _);
            Assert.AreEqual(0.066f, kMaxX - kMinX, 0.003f);
            Assert.AreEqual(0.1205f, kMaxY - kMinY, 0.003f);
        }
    }
}
