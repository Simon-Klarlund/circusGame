using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class PhotoTourSpotsTests
    {
        [Test]
        public void AHundredAndFiftyWalkableSpotsSpreadOverTheTown()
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

        [Test]
        public void TheRoadTourStandsOnEveryStreetAndAtEveryEnd()
        {
            var spots = PhotoTourSpots.Roads();
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                foreach (var d in new[] { 0f, street.Length })
                {
                    var p = street.At(d);
                    if (!BrailaTownLayout.IsWalkable(p.X, p.Z))
                    {
                        continue;
                    }

                    Assert.IsTrue(spots.Exists(s => (s.X - p.X) * (s.X - p.X) + (s.Z - p.Z) * (s.Z - p.Z) < 40f * 40f), street.Name + " end at " + p.X + "," + p.Z);
                }
            }

            TestContext.Progress.WriteLine("ROADSPOTS " + spots.Count);
        }
    }
}
