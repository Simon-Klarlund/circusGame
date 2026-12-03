using System;
using CircusGame.Art;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The last low-detail items (#468): rolling-paper booklet, dried clump, pouch, tractor and horse cart.</summary>
    public sealed class FarmItemMeshTests
    {
        static void Sane(string name, MeshData m)
        {
            Assert.Greater(m.TriangleCount, 0, name);
            Assert.AreEqual(m.VertexCount * 3, m.Tints.Length, name);
            foreach (var v in m.Positions)
            {
                Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name);
            }

            foreach (var index in m.Triangles)
            {
                Assert.That(index, Is.InRange(0, m.VertexCount - 1), name);
            }

            foreach (var value in m.Shades)
            {
                Assert.That(value, Is.InRange(0f, 1f), name);
            }

            foreach (var value in m.Tints)
            {
                Assert.That(value, Is.InRange(0f, 1f), name);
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
        public void RollingPaperBookletIsSmallAndCarriesTheFictionalBrand()
        {
            Assert.AreEqual("Foiță Dunărea", Brands.RollingPapers.Name);
            var booklet = ItemMeshes.RollingPapers();
            Sane("booklet", booklet);
            Assert.That(booklet.TriangleCount, Is.InRange(200, 2500));
            Bounds(booklet, out var minX, out var maxX, out var minY, out var maxY, out var minZ, out var maxZ);
            Assert.That(minX, Is.InRange(-0.056f, -0.049f), "spine at -x");
            Assert.That(maxX, Is.InRange(0.08f, 0.09f), "the loose sheet sticks out at +x");
            Assert.That(minY, Is.InRange(-0.016f, -0.011f));
            Assert.That(maxY, Is.InRange(0.009f, 0.0125f), "lettering stands just off the cover");
            Assert.That(maxZ - minZ, Is.InRange(0.058f, 0.065f));

            var blue = Brands.RollingPapers.Primary;
            var hasCover = false;
            for (var i = 0; i < booklet.VertexCount; i++)
            {
                hasCover |= Math.Abs(booklet.TintR(i) - blue.R) < 0.001f && Math.Abs(booklet.TintB(i) - blue.B) < 0.001f;
            }

            Assert.IsTrue(hasCover, "the cover is the brand's colour");
        }

        [Test]
        public void ClumpAndPouchAreHeapsOfDetail()
        {
            var clump = ItemMeshes.DriedClump(new Rgb(0.5f, 0.4f, 0.2f));
            Sane("clump", clump);
            Assert.That(clump.TriangleCount, Is.InRange(150, 600));
            Bounds(clump, out var minX, out var maxX, out var minY, out var maxY, out _, out _);
            Assert.That(maxX - minX, Is.InRange(0.06f, 0.14f));
            Assert.That(maxY - minY, Is.InRange(0.02f, 0.07f), "a low heap");

            var pouch = ItemMeshes.Pouch(new Rgb(0.7f, 0.2f, 0.2f));
            Sane("pouch", pouch);
            Assert.That(pouch.TriangleCount, Is.InRange(250, 800));
            Bounds(pouch, out minX, out maxX, out minY, out maxY, out _, out _);
            Assert.That(maxX - minX, Is.InRange(0.1f, 0.15f));
            Assert.That(maxY - minY, Is.InRange(0.12f, 0.2f), "about 11 cm of cloth plus the tobacco on top");
        }

        [Test]
        public void TractorAndHorseCartAreWithinBudgetOnTheGroundAndPointForward()
        {
            var tractor = FarmMeshes.Tractor();
            var cart = FarmMeshes.HorseCart();
            Assert.That(tractor.TriangleCount, Is.InRange(1000, 6000));
            Assert.That(cart.TriangleCount, Is.InRange(600, 5000));
            foreach (var pair in new[] { ("tractor", tractor), ("cart", cart) })
            {
                Sane(pair.Item1 + " paint", pair.Item2.Paint);
                Sane(pair.Item1 + " trim", pair.Item2.TrimData);
                foreach (var tint in pair.Item2.Paint.Tints)
                {
                    Assert.AreEqual(1f, tint, "paint takes its colour from the material");
                }

                Bounds(pair.Item2.TrimData, out var minX, out var maxX, out var minY, out _, out _, out _);
                Assert.That(Math.Abs(minX + maxX), Is.LessThan(0.05f), pair.Item1 + " is symmetric");
                Assert.That(minY, Is.InRange(-0.01f, 0.05f), pair.Item1 + " stands on the ground");
            }

            Bounds(tractor.TrimData, out _, out _, out _, out var tractorTop, out var tractorBack, out var tractorFront);
            Assert.Greater(tractorFront, 2f);
            Assert.Less(tractorBack, -5f, "the hay trailer trails behind");
            Assert.Less(tractorTop, 2.9f);

            Bounds(cart.TrimData, out _, out _, out _, out var cartTop, out var cartBack, out var horseNose);
            Assert.Greater(horseNose, 3.2f, "the horse leads");
            Assert.GreaterOrEqual(cartBack, -2.8f);
            Assert.Less(cartTop, 2.6f);
            Assert.Greater(cartTop, 1.8f, "a horse with a head");
        }
    }
}
