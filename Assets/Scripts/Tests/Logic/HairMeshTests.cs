using System;
using System.Collections.Generic;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The real hair shapes and the full bearded-lady beard (#472): closed, outward, where they sit on the head, and their budgets.</summary>
    public sealed class HairMeshTests
    {
        static readonly HairStyle[] k_Styles =
        {
            HairStyle.Short, HairStyle.Mohawk, HairStyle.Long, HairStyle.Curly, HairStyle.TopKnot, HairStyle.Slicked, HairStyle.Ponytail,
        };

        static void Extent(MeshData m, out float minX, out float maxX, out float minY, out float maxY, out float minZ, out float maxZ)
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
        public void EveryHairStyleIsAClosedOutwardShapeWithinBudget()
        {
            Assert.IsNull(HairMeshes.Hair(HairStyle.Bald));
            var seen = new HashSet<(int, int)>();
            foreach (var style in k_Styles)
            {
                foreach (var hatOn in new[] { false, true })
                {
                    foreach (var low in new[] { false, true })
                    {
                        var mesh = HairMeshes.Hair(style, hatOn, low);
                        if (style == HairStyle.Mohawk && hatOn)
                        {
                            Assert.IsNull(mesh, "a mohawk is hidden under a hat");
                            continue;
                        }

                        var name = $"{style} hat={hatOn} low={low}";
                        Assert.IsNotNull(mesh, name);
                        Assert.AreEqual(0, mesh.OpenEdgeCount(), name + " has holes or flipped faces");
                        Assert.Greater(mesh.SignedVolume(), 0f, name + " faces inward");
                        Assert.That(mesh.TriangleCount, Is.InRange(150, low ? 2500 : 5500), name);
                    }
                }

                var full = HairMeshes.Hair(style);
                Assert.IsTrue(seen.Add((full.TriangleCount, full.VertexCount)), style + " is the same shape as another style");
            }
        }

        [Test]
        public void LowDetailHairAndBeardAreMuchCheaperForTheAudience()
        {
            foreach (var style in new[] { HairStyle.Short, HairStyle.Long, HairStyle.Ponytail })
            {
                Assert.Less(HairMeshes.Hair(style, false, true).TriangleCount * 2, HairMeshes.Hair(style).TriangleCount, style.ToString());
            }

            Assert.Less(HairMeshes.FullBeard(true).TriangleCount * 2, HairMeshes.FullBeard().TriangleCount);
            Assert.AreEqual(0, HairMeshes.FullBeard(true).OpenEdgeCount());
        }

        [Test]
        public void ShortHairCoversTopSidesAndBackButLeavesTheFaceBare()
        {
            var hair = HairMeshes.Hair(HairStyle.Short);
            Extent(hair, out var minX, out var maxX, out var minY, out var maxY, out var minZ, out _);
            Assert.Greater(maxY, 0.18f, "over the crown");
            Assert.LessOrEqual(minY, -0.02f, "down past the ears, not a cap on top");
            Assert.LessOrEqual(minZ, -0.15f, "the back of the head is covered");
            Assert.Greater(maxX - minX, 0.3f, "and the sides");
            AssertFaceBare(hair, "short");
        }

        [Test]
        public void LongHairFallsOverTheShouldersAndEveryStyleKeepsTheFaceFree()
        {
            var longHair = HairMeshes.Hair(HairStyle.Long);
            Extent(longHair, out _, out _, out var minY, out _, out _, out _);
            Assert.Less(minY, -0.3f, "falls to the shoulders");
            for (var i = 0; i < longHair.VertexCount; i++)
            {
                if (longHair.Y(i) < -0.05f)
                {
                    Assert.Less(longHair.Z(i), 0f, "the curtain hangs behind the face and neck");
                }
            }

            foreach (var style in new[] { HairStyle.Long, HairStyle.TopKnot, HairStyle.Slicked, HairStyle.Ponytail })
            {
                AssertFaceBare(HairMeshes.Hair(style), style.ToString());
            }
        }

        static void AssertFaceBare(MeshData hair, string name)
        {
            for (var i = 0; i < hair.VertexCount; i++)
            {
                var onFace = Math.Abs(hair.X(i)) < 0.1f && hair.Z(i) > 0.03f && hair.Y(i) < 0.085f;
                Assert.IsFalse(onFace, $"{name}: a hair vertex lies on the face at ({hair.X(i)}, {hair.Y(i)}, {hair.Z(i)})");
            }
        }

        [Test]
        public void BunPonytailMohawkAndCurlsHaveTheirOwnSilhouette()
        {
            Extent(HairMeshes.Hair(HairStyle.Short), out _, out _, out _, out var shortTop, out _, out _);
            Extent(HairMeshes.Hair(HairStyle.TopKnot), out _, out _, out _, out var bunTop, out _, out _);
            Assert.Greater(bunTop, shortTop + 0.05f, "the bun stands up");
            Assert.AreEqual(HairMeshes.Hair(HairStyle.Short).TriangleCount, HairMeshes.Hair(HairStyle.TopKnot, true).TriangleCount, "a bun is left off under a hat");

            Extent(HairMeshes.Hair(HairStyle.Ponytail), out _, out _, out var tailBottom, out _, out var tailBack, out _);
            Extent(HairMeshes.Hair(HairStyle.Short), out _, out _, out _, out _, out var shortBack, out _);
            Assert.Less(tailBottom, -0.2f, "the tail hangs down");
            Assert.Less(tailBack, shortBack, "and out behind the head");

            Extent(HairMeshes.Hair(HairStyle.Mohawk), out var mohawkMinX, out var mohawkMaxX, out _, out var mohawkTop, out _, out _);
            Assert.Less(mohawkMaxX - mohawkMinX, 0.1f, "a narrow crest");
            Assert.Greater(mohawkTop, 0.25f, "of spikes");

            Extent(HairMeshes.Hair(HairStyle.Curly), out var curlMinX, out var curlMaxX, out _, out _, out var curlBack, out _);
            Assert.Greater(curlMaxX - curlMinX, 0.36f, "curls bulge past the skull");
            Assert.Less(curlBack, -0.17f);
        }

        [Test]
        public void BeardIsFullOnCheeksJawAndChinAndHangsDownTheChest()
        {
            var beard = BodyMeshes.Beard();
            Assert.AreEqual(0, beard.OpenEdgeCount());
            Assert.Greater(beard.SignedVolume(), 0f);
            Assert.That(beard.TriangleCount, Is.InRange(800, 3500));
            Extent(beard, out var minX, out var maxX, out var minY, out _, out var minZ, out var maxZ);
            Assert.LessOrEqual(minY, -0.39f, "hangs well below the chin, down the chest");
            Assert.GreaterOrEqual(maxZ, 0.15f, "stands out in front of the chin");
            Assert.GreaterOrEqual(minZ, -0.04f, "never wraps round the back of the neck (it was a ring, #472)");
            Assert.Greater(maxX - minX, 0.26f, "reaches the cheeks");
            for (var i = 0; i < beard.VertexCount; i++)
            {
                Assert.IsFalse(Math.Abs(beard.X(i)) < 0.08f && beard.Y(i) > -0.09f, "the mouth and the moustache area stay free");
            }
        }
    }
}
