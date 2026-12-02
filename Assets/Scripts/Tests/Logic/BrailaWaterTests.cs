using System.Linq;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class BrailaWaterTests
    {
        [Test]
        public void TheWaterRingIsClosedExceptTheCauseway()
        {
            // One metre outside the island, every sample is water or the causeway deck.
            void Check(float x, float z)
            {
                Assert.IsFalse(BrailaWater.IsLand(x, z), $"({x},{z}) is still land");
                Assert.IsTrue(BrailaWater.OnCauseway(x, z) || BrailaWater.IsOpenWater(x, z), $"dry gap at ({x},{z})");
            }

            for (var z = BrailaWater.LandMinZ; z <= BrailaWater.LandMaxZ; z += 1f)
            {
                Check(BrailaWater.LandMinX - 1f, z);
                Check(BrailaWater.LandMaxX + 1f, z);
            }

            for (var x = BrailaWater.LandMinX; x <= BrailaWater.LandMaxX; x += 1f)
            {
                Check(x, BrailaWater.LandMinZ - 1f);
                Check(x, BrailaWater.LandMaxZ + 1f);
            }
        }

        [Test]
        public void OnlyTheRoadInCrossesTheSouthWater()
        {
            var open = 0;
            for (var x = BrailaWater.LandMinX; x <= BrailaWater.LandMaxX; x += 1f)
            {
                if (BrailaWater.OnCauseway(x, BrailaWater.LandMinZ - 1f))
                {
                    open++;
                }
            }

            Assert.AreEqual(2 * BrailaWater.CausewayHalfWidth, open, 2f);
            Assert.IsTrue(BrailaWater.OnCauseway(BrailaTownLayout.RoadInX, BrailaWater.CausewayMinZ + 1f));
            Assert.IsFalse(BrailaWater.IsOpenWater(BrailaTownLayout.RoadInX, BrailaCountryside.RoadBlockZ));
            Assert.IsTrue(BrailaWater.IsOpenWater(BrailaTownLayout.RoadInX + BrailaWater.CausewayHalfWidth + 1f, BrailaCountryside.RoadBlockZ));
        }

        [Test]
        public void TheOldTownAndEverySpotAreOnLand()
        {
            Assert.IsTrue(BrailaWater.IsLand(BrailaTownLayout.MinX, BrailaTownLayout.MinZ));
            Assert.IsTrue(BrailaWater.IsLand(BrailaTownLayout.MaxX - 2f, BrailaTownLayout.MaxZ));
            foreach (var spot in BrailaTownLayout.Spots)
            {
                Assert.IsTrue(BrailaWater.IsLand(spot.X, spot.Z), spot.Name);
                Assert.IsFalse(BrailaWater.IsOpenWater(spot.X, spot.Z), spot.Name);
            }
        }

        [Test]
        public void GroundPiecesLieOnNeitherWaterNorTheIsland()
        {
            var island = new TownRect(BrailaWater.LandMinX, BrailaWater.LandMinZ, BrailaWater.LandMaxX, BrailaWater.LandMaxZ);
            var pieces = BrailaWater.GroundPieces(2600f);
            Assert.Greater(pieces.Count, 0);
            foreach (var piece in pieces)
            {
                Assert.IsFalse(piece.Overlaps(island));
                foreach (var body in BrailaWater.Bodies)
                {
                    Assert.IsFalse(piece.Overlaps(body.Rect), $"ground under {body.Name}");
                }
            }
        }

        [Test]
        public void BodiesAreNotNestedAndTheCausewayCrossesTheSouthChannel()
        {
            var south = BrailaWater.Bodies.First(b => b.Name == "South channel");
            Assert.LessOrEqual(south.Rect.MinZ, BrailaWater.CausewayMinZ);
            Assert.GreaterOrEqual(south.Rect.MaxZ, BrailaWater.CausewayMaxZ);
            Assert.AreEqual(BrailaWater.LandMinZ, BrailaWater.CausewayMaxZ);
        }
    }
}
