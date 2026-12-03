using CircusGame.Travel;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class RoadTripTests
    {
        [Test]
        public void EnabledIsOnByDefault()
        {
            Assert.IsTrue(RoadTrip.Enabled);
        }

        [Test]
        public void CheckStart_NeedsEveryoneSeatedAndADriver()
        {
            Assert.AreEqual(RoadTripStartResult.NoCrew, RoadTrip.CheckStart(0, 0, false, 0));
            Assert.AreEqual(RoadTripStartResult.NoDriver, RoadTrip.CheckStart(2, 1, false, 0));
            Assert.AreEqual(RoadTripStartResult.NotEveryoneSeated, RoadTrip.CheckStart(3, 2, true, 0));
            Assert.AreEqual(RoadTripStartResult.SomeoneInJail, RoadTrip.CheckStart(3, 3, true, 1));
            Assert.AreEqual(RoadTripStartResult.Ok, RoadTrip.CheckStart(4, 4, true, 0));
            Assert.AreEqual(RoadTripStartResult.Ok, RoadTrip.CheckStart(1, 1, true, 0));
        }

        [Test]
        public void RefusalTextExistsForEveryRefusal()
        {
            Assert.IsEmpty(RoadTripCaptions.RefusalText(RoadTripStartResult.Ok));
            foreach (RoadTripStartResult result in System.Enum.GetValues(typeof(RoadTripStartResult)))
            {
                if (result != RoadTripStartResult.Ok)
                {
                    Assert.IsNotEmpty(RoadTripCaptions.RefusalText(result), result.ToString());
                }
            }
        }

        [Test]
        public void FullTrip_WalksThroughEveryPhaseInOrder()
        {
            var trip = new RoadTrip();
            var seen = new System.Collections.Generic.List<RoadTripPhase>();
            trip.PhaseChanged += seen.Add;

            Assert.IsTrue(trip.Begin());
            trip.Tick(1f, RoadTripTuning.LeaveRoadMeters);
            Assert.AreEqual(RoadTripPhase.Cutscene, trip.Phase);
            trip.Tick(RoadTripTuning.CutsceneSeconds, 0f);
            Assert.AreEqual(RoadTripPhase.Arriving, trip.Phase);
            trip.Tick(1f, RoadTripTuning.ArriveRoadMeters);
            Assert.AreEqual(RoadTripPhase.Arrived, trip.Phase);
            trip.Tick(RoadTripTuning.ArrivedSeconds, 0f);
            Assert.AreEqual(RoadTripPhase.Finished, trip.Phase);
            Assert.IsFalse(trip.IsRunning);

            CollectionAssert.AreEqual(new[]
            {
                RoadTripPhase.Leaving, RoadTripPhase.Cutscene, RoadTripPhase.Arriving,
                RoadTripPhase.Arrived, RoadTripPhase.Finished,
            }, seen);
        }

        [Test]
        public void Leaving_EndsOnTimeoutEvenIfTheTruckIsStuck()
        {
            var trip = new RoadTrip();
            trip.Begin();
            trip.Tick(RoadTripTuning.LeaveMaxSeconds - 1f, 10f);
            Assert.AreEqual(RoadTripPhase.Leaving, trip.Phase);
            trip.Tick(1f, 10f);
            Assert.AreEqual(RoadTripPhase.Cutscene, trip.Phase);
        }

        [Test]
        public void Progress_NeverGoesBackWhenReversing()
        {
            var trip = new RoadTrip();
            trip.Begin();
            trip.Tick(1f, 900f);
            trip.Tick(1f, 400f);
            Assert.AreEqual(0.5f, trip.Progress01, 0.001f);
        }

        [Test]
        public void SkipCutscene_OnlyWorksDuringTheCutscene()
        {
            var trip = new RoadTrip();
            Assert.IsFalse(trip.SkipCutscene());
            trip.Begin();
            Assert.IsFalse(trip.SkipCutscene());
            trip.Tick(1f, RoadTripTuning.LeaveRoadMeters);
            Assert.IsTrue(trip.SkipCutscene());
            Assert.AreEqual(RoadTripPhase.Arriving, trip.Phase);
            Assert.IsTrue(trip.CutsceneSkipped);
        }

        [Test]
        public void Begin_RefusesWhileRunningButAllowsAgainAfterFinish()
        {
            var trip = new RoadTrip();
            Assert.IsTrue(trip.Begin());
            Assert.IsFalse(trip.Begin());
            trip.Tick(1f, RoadTripTuning.LeaveRoadMeters);
            trip.SkipCutscene();
            trip.Tick(1f, RoadTripTuning.ArriveRoadMeters);
            trip.Tick(RoadTripTuning.ArrivedSeconds, 0f);
            Assert.IsTrue(trip.Begin());
        }

        [Test]
        public void SetState_RaisesPhaseChangedOnlyForNewPhases()
        {
            var trip = new RoadTrip();
            var count = 0;
            trip.PhaseChanged += _ => count++;
            trip.SetState(RoadTripPhase.Leaving, 3f, 100f);
            trip.SetState(RoadTripPhase.Leaving, 3.5f, 150f);
            trip.SetState(RoadTripPhase.Cutscene, 1f, 0f);
            Assert.AreEqual(2, count);
            Assert.AreEqual(1f, trip.PhaseSeconds, 0.001f);
        }

        [Test]
        public void Tuning_FitsTheDesign()
        {
            // K3: 2 to 5 minutes out; in, a short drive through Braila's streets (#496), at the truck's top speed of 11 m/s.
            const float topSpeed = 11f;
            var outMinutes = RoadTripTuning.LeaveRoadMeters / topSpeed / 60f;
            var inMinutes = RoadTripTuning.ArriveRoadMeters / topSpeed / 60f;
            Assert.That(outMinutes, Is.InRange(2f, 5f));
            Assert.That(inMinutes, Is.InRange(0.3f, 1.5f));
            Assert.That(RoadTripTuning.LeaveMaxSeconds, Is.LessThanOrEqualTo(300f));
        }

        [Test]
        public void Captions_CoverTheWholeCutsceneWithoutGaps()
        {
            Assert.AreEqual(-1, RoadTripCaptions.CardIndexAt(-1f));
            Assert.AreEqual(-1, RoadTripCaptions.CardIndexAt(RoadTripTuning.CutsceneSeconds));
            Assert.AreEqual(0, RoadTripCaptions.CardIndexAt(0f));
            Assert.AreEqual(RoadTripCaptions.CardCount - 1, RoadTripCaptions.CardIndexAt(RoadTripTuning.CutsceneSeconds - 0.01f));
            for (var i = 0; i < RoadTripCaptions.CardCount; i++)
            {
                Assert.IsNotEmpty(RoadTripCaptions.Card(i));
            }
        }

        [Test]
        public void Riders_PutsSomeoneBackAfterTheGraceTimeAndThenAgainAfterAnother()
        {
            var riders = new RoadTripRiders();
            Assert.IsFalse(riders.Report(7, false, 1f));
            Assert.IsTrue(riders.Report(7, false, 1.5f));
            Assert.IsFalse(riders.Report(7, false, 1f));
            Assert.IsTrue(riders.Report(7, false, 1.5f));
        }

        [Test]
        public void Riders_NobodyIsPulledBackWhileTheTruckIsDriving()
        {
            var riders = new RoadTripRiders();
            Assert.IsTrue(RoadTripRiders.MayHopOff(RoadTripPhase.Leaving));
            Assert.IsTrue(RoadTripRiders.MayHopOff(RoadTripPhase.Arriving));
            Assert.IsFalse(RoadTripRiders.MayHopOff(RoadTripPhase.Cutscene));
            Assert.IsFalse(RoadTripRiders.MayHopOff(RoadTripPhase.Arrived));
            Assert.IsFalse(riders.Report(7, false, 10f, true));
            Assert.IsFalse(riders.Report(7, false, 10f, true));
            Assert.IsFalse(riders.Report(7, false, 1f), "the clock starts fresh once the driving is over");
        }

        [Test]
        public void Riders_SittingDownResetsTheClock()
        {
            var riders = new RoadTripRiders();
            riders.Report(7, false, 1.5f);
            riders.Report(7, true, 0.1f);
            Assert.IsFalse(riders.Report(7, false, 1.5f));
        }
    }
}
