using CircusGame.Travel;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class RoadTripArrivalTests
    {
        [Test]
        public void ArrivalStartsWithTheCutsceneAndEndsFinished()
        {
            var trip = new RoadTrip();
            Assert.IsTrue(trip.BeginArrival());
            Assert.IsTrue(trip.IsArrival);
            Assert.AreEqual(RoadTripPhase.Cutscene, trip.Phase);

            trip.Tick(RoadTripTuning.CutsceneSeconds + 0.1f, 0f);
            Assert.AreEqual(RoadTripPhase.Arriving, trip.Phase);

            trip.Tick(1f, RoadTripTuning.ArriveRoadMeters + 1f);
            Assert.AreEqual(RoadTripPhase.Arrived, trip.Phase);

            trip.Tick(RoadTripTuning.ArrivedSeconds + 0.1f, 0f);
            Assert.AreEqual(RoadTripPhase.Finished, trip.Phase);
            Assert.IsTrue(trip.IsArrival, "the flag stays until a new trip or a reset");
        }

        [Test]
        public void ArrivalCannotStartTwiceAndNormalTripClearsTheFlag()
        {
            var trip = new RoadTrip();
            trip.BeginArrival();
            Assert.IsFalse(trip.BeginArrival());
            Assert.IsFalse(trip.Begin());
            trip.Reset();
            Assert.IsFalse(trip.IsArrival);
            trip.Begin();
            Assert.IsFalse(trip.IsArrival);
        }

        [Test]
        public void HostCanSkipTheArrivalCutscene()
        {
            var trip = new RoadTrip();
            trip.BeginArrival();
            Assert.IsTrue(trip.SkipCutscene());
            Assert.AreEqual(RoadTripPhase.Arriving, trip.Phase);
        }

        [Test]
        public void ClientCopyTakesTheArrivalFlag()
        {
            var trip = new RoadTrip();
            RoadTripPhase? raised = null;
            var flagWhenRaised = false;
            trip.PhaseChanged += phase =>
            {
                raised = phase;
                flagWhenRaised = trip.IsArrival;
            };

            trip.SetState(RoadTripPhase.Cutscene, 2f, 0f, true);
            Assert.AreEqual(RoadTripPhase.Cutscene, raised);
            Assert.IsTrue(flagWhenRaised, "listeners see the arrival flag already set");
        }

        [Test]
        public void ArrivalCardsCoverTheCutscene()
        {
            Assert.AreEqual(0, ArrivalCaptions.CardIndexAt(0f));
            Assert.AreEqual(ArrivalCaptions.CardCount - 1, ArrivalCaptions.CardIndexAt(RoadTripTuning.CutsceneSeconds - 0.01f));
            Assert.AreEqual(-1, ArrivalCaptions.CardIndexAt(RoadTripTuning.CutsceneSeconds));
            for (var i = 0; i < ArrivalCaptions.CardCount; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(ArrivalCaptions.Card(i)));
            }
        }
    }
}
