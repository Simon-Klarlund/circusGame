using CircusGame.Intro;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class IntroScriptTests
    {
        static IntroScript AtTour()
        {
            var script = new IntroScript();
            script.PlayerNearStefan();
            while (script.Step == IntroStep.TalkToStefan)
            {
                script.Talk();
            }

            script.Tick(IntroTuning.JoinSeconds);
            script.PlayerReachedTent();
            script.PhaseChanged(1, true);
            return script;
        }

        [Test]
        public void StartsAtArriveAndSkippedWhenAsked()
        {
            Assert.AreEqual(IntroStep.Arrive, new IntroScript().Step);
            Assert.IsTrue(new IntroScript().IsActive);
            var skipped = new IntroScript(true);
            Assert.AreEqual(IntroStep.Skipped, skipped.Step);
            Assert.IsFalse(skipped.IsActive);
        }

        [Test]
        public void ComingNearStefanStartsTheTalk()
        {
            var script = new IntroScript();
            Assert.IsTrue(script.PlayerNearStefan());
            Assert.AreEqual(IntroStep.TalkToStefan, script.Step);
            Assert.AreEqual(0, script.LineIndex);
            Assert.IsFalse(script.PlayerNearStefan());
        }

        [Test]
        public void TalkingFromArriveShowsTheFirstLine()
        {
            var script = new IntroScript();
            Assert.IsTrue(script.Talk());
            Assert.AreEqual(IntroStep.TalkToStefan, script.Step);
            Assert.AreEqual(0, script.LineIndex);
        }

        [Test]
        public void TalkAdvancesOneLineAtATimeThenStefanJoins()
        {
            var script = new IntroScript();
            script.PlayerNearStefan();
            for (var i = 1; i < IntroDialogue.Opening.Count; i++)
            {
                Assert.IsTrue(script.Talk());
                Assert.AreEqual(IntroStep.TalkToStefan, script.Step);
                Assert.AreEqual(i, script.LineIndex);
            }

            Assert.IsTrue(script.Talk());
            Assert.AreEqual(IntroStep.StefanJoins, script.Step);
            Assert.IsNull(script.CurrentLine);
        }

        [Test]
        public void JoiningTheCrewLastsAWhileThenPointsToTheTent()
        {
            var script = new IntroScript();
            script.PlayerNearStefan();
            while (script.Step == IntroStep.TalkToStefan)
            {
                script.Talk();
            }

            Assert.IsFalse(script.Tick(IntroTuning.JoinSeconds * 0.5f));
            Assert.AreEqual(IntroStep.StefanJoins, script.Step);
            Assert.IsTrue(script.Tick(IntroTuning.JoinSeconds));
            Assert.AreEqual(IntroStep.GoToTent, script.Step);
            Assert.AreEqual(IntroLocation.TentPrepRoom, script.Marker);
        }

        [Test]
        public void TalkOutOfOrderDoesNothing()
        {
            var script = new IntroScript();
            Assert.IsFalse(script.PlayerReachedTent());
            Assert.IsFalse(script.PlayerReachedStation(IntroLocation.RollingTable));
            Assert.IsFalse(script.PhaseChanged(1, true));
            Assert.AreEqual(IntroStep.Arrive, script.Step);
        }

        [Test]
        public void ReachingTheTentWaitsForNightAndNightStartsTheTour()
        {
            var script = new IntroScript();
            script.PlayerNearStefan();
            while (script.Step == IntroStep.TalkToStefan)
            {
                script.Talk();
            }

            script.Tick(IntroTuning.JoinSeconds);
            Assert.IsTrue(script.PlayerReachedTent());
            Assert.AreEqual(IntroStep.WaitForNight, script.Step);
            Assert.IsFalse(script.PhaseChanged(1, false));
            Assert.IsTrue(script.PhaseChanged(1, true));
            Assert.AreEqual(IntroStep.BackRoomTour, script.Step);
            Assert.AreEqual(IntroLocation.BackRoom, script.StefanSpot);
        }

        [Test]
        public void NightComingBeforeTheTentWasFoundStillStartsTheTour()
        {
            var script = new IntroScript();
            script.PlayerNearStefan();
            while (script.Step == IntroStep.TalkToStefan)
            {
                script.Talk();
            }

            script.Tick(IntroTuning.JoinSeconds);
            Assert.AreEqual(IntroStep.GoToTent, script.Step);
            Assert.IsTrue(script.PhaseChanged(1, true));
            Assert.AreEqual(IntroStep.BackRoomTour, script.Step);
        }

        [Test]
        public void NightBeforeStefanJoinedDoesNotStartTheTour()
        {
            var script = new IntroScript();
            script.PlayerNearStefan();
            Assert.IsFalse(script.PhaseChanged(1, true));
            Assert.AreEqual(IntroStep.TalkToStefan, script.Step);
        }

        [Test]
        public void TourFollowsTheStationsInOrderAndOnlyForTheCurrentOne()
        {
            var script = AtTour();
            Assert.IsFalse(script.PlayerReachedStation(IntroLocation.RollingTable));
            Assert.IsFalse(script.PlayerReachedStation(IntroLocation.None));
            Assert.IsTrue(script.PlayerReachedStation(IntroLocation.BackRoom));
            Assert.AreEqual(IntroLocation.TobaccoShelf, script.Marker);
            Assert.IsTrue(script.PlayerReachedStation(IntroLocation.TobaccoShelf));
            Assert.IsTrue(script.PlayerReachedStation(IntroLocation.BlendingTable));
            Assert.IsTrue(script.PlayerReachedStation(IntroLocation.RollingTable));
            Assert.IsTrue(script.PlayerReachedStation(IntroLocation.PackHolder));
            Assert.AreEqual(IntroStep.BackRoomTour, script.Step);
            Assert.AreEqual(IntroLocation.None, script.Marker);
            Assert.IsNotNull(script.CurrentLine);
        }

        [Test]
        public void TourEndsAfterTheLastLineHasBeenShownAWhile()
        {
            var script = AtTour();
            foreach (var line in IntroDialogue.Tour)
            {
                script.PlayerReachedStation(line.Where);
            }

            Assert.IsFalse(script.Tick(IntroTuning.OutroSeconds * 0.5f));
            Assert.IsTrue(script.Tick(IntroTuning.OutroSeconds));
            Assert.AreEqual(IntroStep.Done, script.Step);
            Assert.IsFalse(script.IsActive);
            Assert.IsNull(script.Objective);
        }

        [Test]
        public void TheNextMorningEndsAnUnfinishedIntro()
        {
            var script = AtTour();
            Assert.IsTrue(script.PhaseChanged(2, false));
            Assert.AreEqual(IntroStep.Done, script.Step);

            var early = new IntroScript();
            Assert.IsTrue(early.PhaseChanged(2, false));
            Assert.AreEqual(IntroStep.Done, early.Step);
        }

        [Test]
        public void SkipWorksFromAnyActiveStepOnce()
        {
            var script = new IntroScript();
            script.PlayerNearStefan();
            Assert.IsTrue(script.Skip());
            Assert.AreEqual(IntroStep.Skipped, script.Step);
            Assert.IsFalse(script.Skip());
            Assert.IsFalse(script.Talk());
            Assert.IsFalse(script.PhaseChanged(1, true));
            Assert.IsNull(script.Objective);
            Assert.AreEqual(IntroLocation.None, script.Marker);
        }

        [Test]
        public void EveryActiveStepHasAnObjectiveAndTheTextIsFilledIn()
        {
            foreach (var line in IntroDialogue.Opening)
            {
                Assert.IsNotEmpty(line.Text);
            }

            foreach (var line in IntroDialogue.Tour)
            {
                Assert.IsNotEmpty(line.Text);
            }

            var script = new IntroScript();
            while (script.IsActive && script.Step != IntroStep.BackRoomTour)
            {
                Assert.IsNotNull(script.Objective, script.Step.ToString());
                script.Talk();
                script.Tick(IntroTuning.JoinSeconds);
                script.PlayerReachedTent();
                script.PhaseChanged(1, true);
            }

            Assert.IsNotNull(script.Objective);
        }

        [Test]
        public void RestoreMirrorsTheHostAndClampsBadValues()
        {
            var script = new IntroScript();
            script.Restore((int)IntroStep.TalkToStefan, 2);
            Assert.AreEqual(IntroStep.TalkToStefan, script.Step);
            Assert.AreEqual(2, script.LineIndex);
            Assert.AreEqual(IntroDialogue.Opening[2], script.CurrentLine);

            script.Restore((int)IntroStep.BackRoomTour, 999);
            Assert.AreEqual(IntroDialogue.Tour.Count - 1, script.LineIndex);

            script.Restore((int)IntroStep.TalkToStefan, -4);
            Assert.AreEqual(0, script.LineIndex);

            script.Restore(99, 0);
            Assert.AreEqual(IntroStep.Skipped, script.Step);
        }

        [Test]
        public void StefanStandsByTheTruckUntilSheJoins()
        {
            var script = new IntroScript();
            Assert.AreEqual(IntroLocation.StefanTruck, script.StefanSpot);
            script.Restore((int)IntroStep.GoToTent, 0);
            Assert.AreEqual(IntroLocation.None, script.StefanSpot);
        }
    }
}
