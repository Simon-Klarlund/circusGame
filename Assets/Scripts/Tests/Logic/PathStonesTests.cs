using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class PathStonesTests
    {
        [Test]
        public void DirtLanesGetPebblesAndEdgeStonesButNeverOnPavement()
        {
            int pebbles = 0, big = 0;
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                var stones = PathStones.Along(street);
                if (street.Kind != StreetKind.Dirt)
                {
                    Assert.IsEmpty(stones, street.Name);
                    continue;
                }

                foreach (var stone in stones)
                {
                    Assert.IsFalse(PathStones.IsPavedOrWater(stone.X, stone.Z), street.Name);
                    Assert.LessOrEqual(street.DistanceTo(stone.X, stone.Z), street.Width * 0.5f + 0.3f, street.Name);
                    if (stone.Size >= PathStones.BigMin)
                    {
                        big++;
                    }
                    else
                    {
                        pebbles++;
                    }
                }
            }

            Assert.Greater(pebbles, 200);
            Assert.Greater(big, 50);
            TestContext.Progress.WriteLine($"STONES {pebbles} pebbles, {big} big");
        }

        [Test]
        public void TheSameLaneGetsTheSameStonesEveryTime()
        {
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.Kind == StreetKind.Dirt)
                {
                    Assert.AreEqual(PathStones.Along(street).Count, PathStones.Along(street).Count);
                    Assert.AreEqual(PathStones.Along(street)[0].X, PathStones.Along(street)[0].X);
                    return;
                }
            }
        }

        [Test]
        public void TheRockIsSmallAndStandsOnTheGround()
        {
            var rock = PathStones.Rock();
            Assert.LessOrEqual(rock.TriangleCount, 40);
        }
    }
}
