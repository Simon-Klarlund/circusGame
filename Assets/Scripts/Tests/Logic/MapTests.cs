using CircusGame.Police;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class MapTests
    {
        [Test]
        public void CenterIsInTheMiddleAndNorthIsUp()
        {
            var map = MapProjector.Braila();
            var center = map.Project(0f, 0f);
            Assert.AreEqual(0.5f, center.X, 1e-6f);
            Assert.AreEqual(0.5f, center.Y, 1e-6f);

            var north = map.Project(0f, 30f);
            Assert.AreEqual(0f, north.Y, 1e-6f);
            var east = map.Project(30f, 0f);
            Assert.AreEqual(1f, east.X, 1e-6f);
        }

        [Test]
        public void PositionsOutsideArePinnedToTheEdge()
        {
            var p = MapProjector.Braila().Project(-100f, -100f);
            Assert.AreEqual(0f, p.X);
            Assert.AreEqual(1f, p.Y);
        }

        [Test]
        public void ScaleIsAShareOfTheMap()
        {
            Assert.AreEqual(0.1f, MapProjector.Braila().ScaleX(6f), 1e-6f);
        }

        [Test]
        public void EmptyMapIsRefused()
        {
            Assert.Throws<System.ArgumentException>(() => new MapProjector(0f, 0f, 0f, 1f));
        }

        [Test]
        public void BearShowsOnlyNearAPlayer()
        {
            var bear = new PlanePoint(0f, 0f);
            var near = new[] { new PlanePoint(50f, 0f), new PlanePoint(10f, 0f) };
            var far = new[] { new PlanePoint(50f, 0f) };
            Assert.IsTrue(MapVisibility.BearVisible(bear, near, MapTuning.BearVisibleRange));
            Assert.IsFalse(MapVisibility.BearVisible(bear, far, MapTuning.BearVisibleRange));
            Assert.IsFalse(MapVisibility.BearVisible(bear, null, MapTuning.BearVisibleRange));
        }
    }
}
