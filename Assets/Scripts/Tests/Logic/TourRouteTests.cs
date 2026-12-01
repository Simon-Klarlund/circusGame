using System;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TourRouteTests
    {
        [Test]
        public void TourStartsInBrailaAndEndsInAarhus()
        {
            var tour = TourRoute.CreateTour();
            Assert.AreEqual(12, tour.Count);
            Assert.AreEqual(TourRoute.BrailaId, tour.Current.Id);
            Assert.AreEqual(TourRoute.AarhusId, tour.Cities[tour.Count - 1].Id);
            Assert.AreEqual("bukarest", tour.Next.Id);
            Assert.IsFalse(tour.IsFinale);
        }

        [Test]
        public void OnlyBrailaIsInTheDemo()
        {
            var tour = TourRoute.CreateTour();
            foreach (var city in tour.Cities)
            {
                Assert.AreEqual(city.Id == TourRoute.BrailaId, city.InDemo, city.Id);
            }
        }

        [Test]
        public void OnlyVeniceIsOptional()
        {
            var tour = TourRoute.CreateTour();
            foreach (var city in tour.Cities)
            {
                Assert.AreEqual(city.Id == "venedig", city.Optional, city.Id);
            }
        }

        [Test]
        public void DemoCannotTravelPastBraila()
        {
            var tour = TourRoute.CreateTour();
            Assert.IsFalse(tour.NextIsPlayable);
            Assert.IsFalse(tour.TryTravel(true));
            Assert.AreEqual(0, tour.CurrentIndex);
        }

        [Test]
        public void TravelNeedsTheRequirementAndAPlayableCity()
        {
            var a = new TourCity("a", "A", "X", 0, 0, "", "", true, false);
            var b = new TourCity("b", "B", "X", 0, 1, "", "", true, false);
            var tour = new TourRoute(new[] { a, b });
            Assert.IsFalse(tour.TryTravel(false));
            Assert.AreEqual(0, tour.CurrentIndex);
            Assert.IsTrue(tour.TryTravel(true));
            Assert.AreEqual("b", tour.Current.Id);
            Assert.IsTrue(tour.IsFinale);
            Assert.IsNull(tour.Next);
            Assert.IsFalse(tour.TryTravel(true));
        }

        [Test]
        public void BrailaToBucharestIsAboutTwoHundredRoadKilometres()
        {
            var tour = TourRoute.CreateTour();
            Assert.AreEqual(220.0, tour.LegKm(0), 30.0);
        }

        [Test]
        public void WholeTourIsAFewThousandKilometres()
        {
            var total = TourRoute.CreateTour().TotalKm;
            Assert.That(total, Is.InRange(5000.0, 9000.0));
        }

        [Test]
        public void EveryLegIsRealistic()
        {
            var tour = TourRoute.CreateTour();
            for (var i = 0; i < tour.Count - 1; i++)
            {
                Assert.That(tour.LegKm(i), Is.InRange(100.0, 1600.0), tour.Cities[i].Id);
            }
        }

        [Test]
        public void IndexOfFindsCities()
        {
            var tour = TourRoute.CreateTour();
            Assert.AreEqual(0, tour.IndexOf("braila"));
            Assert.AreEqual(11, tour.IndexOf("aarhus"));
            Assert.AreEqual(-1, tour.IndexOf("paris"));
        }

        [Test]
        public void BadRoutesAreRefused()
        {
            var a = new TourCity("a", "A", "X", 0, 0, "", "", true, false);
            Assert.Throws<ArgumentException>(() => new TourRoute(new TourCity[0]));
            Assert.Throws<ArgumentException>(() => new TourRoute(new[] { a, a }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TourRoute(new[] { a }, 1));
            Assert.Throws<ArgumentException>(() => new TourCity("", "A", "X", 0, 0, "", "", true, false));
        }
    }
}
