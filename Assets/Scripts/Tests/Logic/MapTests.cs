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
            var center = map.Project(-500f, 300f);
            Assert.AreEqual(0.5f, center.X, 1e-6f);
            Assert.AreEqual(0.5f, center.Y, 1e-6f);

            Assert.AreEqual(0f, map.Project(-500f, 1300f).Y, 1e-6f);
            Assert.AreEqual(1f, map.Project(500f, 300f).X, 1e-6f);
        }

        [Test]
        public void PositionsOutsideArePinnedToTheEdge()
        {
            var p = MapProjector.Braila().Project(-5000f, -5000f);
            Assert.AreEqual(0f, p.X);
            Assert.AreEqual(1f, p.Y);
        }

        [Test]
        public void MapCoversTheWholePlayArea()
        {
            Assert.AreEqual(BrailaTownLayout.AreaMinX, MapTuning.MinX);
            Assert.AreEqual(BrailaTownLayout.AreaMaxX, MapTuning.MaxX);
            Assert.AreEqual(BrailaTownLayout.AreaMinZ, MapTuning.MinZ);
            Assert.AreEqual(BrailaTownLayout.AreaMaxZ, MapTuning.MaxZ);
        }

        [Test]
        public void EveryPlaceAndDistrictProjectsInsideTheMap()
        {
            var map = MapProjector.Braila();
            foreach (var place in TownMap.Places)
            {
                Assert.IsTrue(BrailaTownLayout.IsWalkable(place.X, place.Z), place.Name);
                var p = map.Project(place.X, place.Z);
                Assert.IsTrue(p.X > 0f && p.X < 1f && p.Y > 0f && p.Y < 1f, place.Name);
            }

            foreach (var district in TownMap.Districts)
            {
                var p = map.Project(district.X, district.Z);
                Assert.IsTrue(p.X > 0f && p.X < 1f && p.Y > 0f && p.Y < 1f, district.Name);
            }
        }

        [Test]
        public void StreetEndsProjectInsideTheMap()
        {
            var map = MapProjector.Braila();
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                foreach (var p in new[] { map.Project(street.X0, street.Z0), map.Project(street.X1, street.Z1) })
                {
                    Assert.IsTrue(p.X >= 0f && p.X <= 1f && p.Y >= 0f && p.Y <= 1f, street.Name);
                }

                Assert.IsTrue(map.ScaleX(street.Width) < 0.1f, street.Name);
            }
        }

        [Test]
        public void DropOffsMatchTheCustomersAndCarryARiskHint()
        {
            var count = 0;
            foreach (var place in TownMap.Places)
            {
                if (place.Kind == MapPlaceKind.DropOff)
                {
                    Assert.AreEqual(count++, place.DropOffIndex);
                    Assert.IsNotEmpty(place.Hint);
                }
            }

            Assert.AreEqual(3, count);
        }

        [Test]
        public void TapPicksTheNearestMarkerAndNightHidesTownsfolk()
        {
            var map = MapProjector.Braila();
            var petru = System.Array.FindIndex(TownMap.Places, p => p.Name == "Petru");
            var p0 = map.Project(TownMap.Places[petru].X, TownMap.Places[petru].Z);
            Assert.AreEqual(petru, TownMap.Pick(map, p0.X, p0.Y, false));
            Assert.AreNotEqual(petru, TownMap.Pick(map, p0.X, p0.Y, true)); // another marker may now be within reach on the bigger map
            Assert.AreEqual(-1, TownMap.Pick(map, 0.99f, 0.01f, false));
        }

        [Test]
        public void WaypointToggleAndReachClearIt()
        {
            var nav = new MapNavigation();
            var place = TownMap.Places[1];
            nav.Tap(1);
            Assert.AreEqual(1, nav.Selected);
            Assert.IsFalse(nav.UpdateReached(place.X + 50f, place.Z));
            Assert.AreEqual(1, nav.Selected);
            Assert.IsTrue(nav.UpdateReached(place.X + 2f, place.Z));
            Assert.AreEqual(-1, nav.Selected);
            nav.Tap(1);
            nav.Tap(1);
            Assert.AreEqual(-1, nav.Selected);
        }

        [Test]
        public void NightDropsAWaypointToATownspersonButKeepsOtherPlaces()
        {
            var nav = new MapNavigation();
            var petru = System.Array.FindIndex(TownMap.Places, p => p.Name == "Petru");
            nav.Tap(petru);
            Assert.IsFalse(nav.ClearIfGoneHome(false));
            Assert.AreEqual(petru, nav.Selected);
            Assert.IsTrue(nav.ClearIfGoneHome(true));
            Assert.AreEqual(-1, nav.Selected);

            nav.Tap(1); // the bakery drop-off stays open at night
            Assert.IsFalse(nav.ClearIfGoneHome(true));
            Assert.AreEqual(1, nav.Selected);
        }

        [Test]
        public void ScaleIsAShareOfTheMap()
        {
            Assert.AreEqual(0.003f, MapProjector.Braila().ScaleX(6f), 1e-6f);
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
