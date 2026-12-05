using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class PhotoTourSpotsTests
    {
        [Test]
        public void FiftyWalkableSpotsSpreadOverTheTown()
        {
            var spots = PhotoTourSpots.All();
            var blocks = BrailaTownBlocks.Generate();
            Assert.AreEqual(PhotoTourSpots.Count, spots.Count);
            for (var i = 0; i < spots.Count; i++)
            {
                Assert.IsTrue(BrailaTownLayout.IsWalkable(spots[i].X, spots[i].Z), spots[i].Name);
                foreach (var b in blocks.Buildings)
                {
                    Assert.GreaterOrEqual(b.DistanceTo(spots[i].X, spots[i].Z), 1f, spots[i].Name + " is inside a building");
                }

                for (var j = i + 1; j < spots.Count; j++)
                {
                    var dx = spots[i].X - spots[j].X;
                    var dz = spots[i].Z - spots[j].Z;
                    Assert.GreaterOrEqual(dx * dx + dz * dz, PhotoTourSpots.MinSpacing * PhotoTourSpots.MinSpacing, spots[i].Name + " / " + spots[j].Name);
                }
            }
        }
    }
}
