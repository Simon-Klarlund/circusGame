using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>
    /// The show's day loop as rules: start, roles, prep room, act, results and back to the lobby, plus who may do
    /// what in each phase (host vs client, performer vs judge) and the ladder's pickup rules.
    /// </summary>
    public sealed class ShowRulesTests
    {
        const PerformerRole None = PerformerRole.None;
        const PerformerRole Performer = PerformerRole.Performer;
        const PerformerRole Judge = PerformerRole.Judge;

        [Test]
        public void AFullShowRunsThroughEveryPhaseAndBackToTheLobby()
        {
            var phase = ShowPhase.Lobby;
            var seen = new System.Collections.Generic.List<ShowPhase>();
            for (var i = 0; i < 6; i++)
            {
                phase = ShowRules.Next(phase);
                seen.Add(phase);
            }

            CollectionAssert.AreEqual(new[]
            {
                ShowPhase.PrepRoom, ShowPhase.Entre, ShowPhase.Act, ShowPhase.Finale, ShowPhase.Results, ShowPhase.Lobby,
            }, seen);
        }

        [TestCase(ShowPhase.Lobby, false)]
        [TestCase(ShowPhase.PrepRoom, true)]
        [TestCase(ShowPhase.Entre, true)]
        [TestCase(ShowPhase.Act, true)]
        [TestCase(ShowPhase.Finale, true)]
        [TestCase(ShowPhase.Results, false)]
        public void OnlyTheRunningPhasesAreLive(ShowPhase phase, bool live)
        {
            Assert.AreEqual(live, ShowRules.IsLive(phase));
        }

        [Test]
        public void TheResultBoardClosesOnTimeoutOrNightButNotDuringTheReplay()
        {
            Assert.IsFalse(ShowRules.ResultsExpired(ShowPhase.Results, 5, 20, false, false));
            Assert.IsTrue(ShowRules.ResultsExpired(ShowPhase.Results, 20, 20, false, false));
            Assert.IsFalse(ShowRules.ResultsExpired(ShowPhase.Results, 30, 20, true, false));
            Assert.IsTrue(ShowRules.ResultsExpired(ShowPhase.Results, 5, 20, true, true));
            Assert.IsFalse(ShowRules.ResultsExpired(ShowPhase.Act, 30, 20, false, true));
        }

        // ------------------------------------------------------------ Roles at the start

        [Test]
        public void ASoloHostBecomesThePerformer()
        {
            CollectionAssert.AreEqual(new[] { Performer }, ShowRules.AssignStartRoles(new[] { None }));
        }

        [Test]
        public void ASoloHostWhoPickedJudgeStillPerforms()
        {
            CollectionAssert.AreEqual(new[] { Performer }, ShowRules.AssignStartRoles(new[] { Judge }));
        }

        [Test]
        public void FourPlayersWithoutChoicesGiveTwoPerformersAndTwoJudges()
        {
            CollectionAssert.AreEqual(new[] { Performer, Performer, Judge, Judge },
                ShowRules.AssignStartRoles(new[] { None, None, None, None }));
        }

        [Test]
        public void ChosenRolesAreKept()
        {
            CollectionAssert.AreEqual(new[] { Judge, Performer, Performer, Judge },
                ShowRules.AssignStartRoles(new[] { Judge, None, Performer, None }));
        }

        [Test]
        public void TwoJudgesAndNoPerformerMakeTheFirstPlayerPerform()
        {
            CollectionAssert.AreEqual(new[] { Performer, Judge }, ShowRules.AssignStartRoles(new[] { Judge, Judge }));
        }

        [Test]
        public void NoPlayersGiveNoRoles()
        {
            Assert.IsEmpty(ShowRules.AssignStartRoles(new PerformerRole[0]));
        }

        [Test]
        public void StartRolesNeverHaveMoreThanTheMaximumPerformers()
        {
            var roles = ShowRules.AssignStartRoles(new[] { None, None, None, None });
            var performers = 0;
            foreach (var role in roles)
            {
                if (role == Performer) performers++;
                Assert.AreNotEqual(None, role, "nobody is left without a role");
            }

            Assert.AreEqual(ShowRules.MaxPerformers, performers);
        }

        // ------------------------------------------------------------ Choosing a role in the lobby

        [Test]
        public void PressingPerformTwiceClearsTheRole()
        {
            Assert.AreEqual(Performer, ShowRules.ToggleRole(None, Performer, 0, out _));
            Assert.AreEqual(None, ShowRules.ToggleRole(Performer, Performer, 1, out _));
        }

        [Test]
        public void AFullStageKeepsTheOldRoleAndSaysSo()
        {
            Assert.AreEqual(Judge, ShowRules.ToggleRole(Judge, Performer, 2, out var full));
            Assert.IsTrue(full);
        }

        [Test]
        public void APerformerCanAlwaysSwitchToJudge()
        {
            Assert.AreEqual(Judge, ShowRules.ToggleRole(Performer, Judge, 2, out var full));
            Assert.IsFalse(full);
        }

        // ------------------------------------------------------------ Who may do what

        [Test]
        public void OnlyTheHostStartsTheShowAndOnlyFromTheLobby()
        {
            Assert.IsTrue(ShowRules.IsAllowed(ShowInteraction.StartShow, ShowPhase.Lobby, true, None));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.StartShow, ShowPhase.Lobby, false, Performer));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.StartShow, ShowPhase.Act, true, Performer));
        }

        [Test]
        public void OnlyTheHostStopsTheShow()
        {
            Assert.IsTrue(ShowRules.IsAllowed(ShowInteraction.StopShow, ShowPhase.Act, true, Judge));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.StopShow, ShowPhase.Act, false, Performer));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.StopShow, ShowPhase.Lobby, true, None));
        }

        [Test]
        public void OnlyTheHostLeavesTheResultsBoard()
        {
            Assert.IsTrue(ShowRules.IsAllowed(ShowInteraction.BackToLobby, ShowPhase.Results, true, Performer));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.BackToLobby, ShowPhase.Results, false, Performer));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.BackToLobby, ShowPhase.Act, true, Performer));
        }

        [TestCase(ShowPhase.Lobby, true)]
        [TestCase(ShowPhase.PrepRoom, false)]
        [TestCase(ShowPhase.Act, false)]
        [TestCase(ShowPhase.Results, false)]
        public void RolesCanOnlyChangeInTheLobby(ShowPhase phase, bool allowed)
        {
            Assert.AreEqual(allowed, ShowRules.IsAllowed(ShowInteraction.ChoosePerformer, phase, false, None));
            Assert.AreEqual(allowed, ShowRules.IsAllowed(ShowInteraction.ChooseJudge, phase, false, None));
        }

        [TestCase(ShowInteraction.TakeLadder)]
        [TestCase(ShowInteraction.TakeCigarettes)]
        [TestCase(ShowInteraction.PickUpLadder)]
        public void JudgesCannotTouchThePerformersTools(ShowInteraction interaction)
        {
            Assert.IsFalse(ShowRules.IsAllowed(interaction, ShowPhase.PrepRoom, false, Judge));
            Assert.IsTrue(ShowRules.IsAllowed(interaction, ShowPhase.PrepRoom, false, Performer));
        }

        [TestCase(ShowInteraction.TakeLadder)]
        [TestCase(ShowInteraction.TakeCigarettes)]
        [TestCase(ShowInteraction.PickUpLadder)]
        public void ToolsCannotBeTakenOutsideALiveShow(ShowInteraction interaction)
        {
            Assert.IsFalse(ShowRules.IsAllowed(interaction, ShowPhase.Lobby, true, Performer));
            Assert.IsFalse(ShowRules.IsAllowed(interaction, ShowPhase.Results, true, Performer));
        }

        [Test]
        public void TheBeardCanOnlyBeGrabbedDuringTheAct()
        {
            Assert.IsTrue(ShowRules.IsAllowed(ShowInteraction.GrabBeard, ShowPhase.Act, false, Performer));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.GrabBeard, ShowPhase.Entre, false, Performer));
            Assert.IsFalse(ShowRules.IsAllowed(ShowInteraction.GrabBeard, ShowPhase.Act, false, Judge));
        }

        [Test]
        public void HostAndClientPerformersHaveTheSameRights()
        {
            foreach (ShowInteraction interaction in System.Enum.GetValues(typeof(ShowInteraction)))
            {
                if (interaction == ShowInteraction.StartShow || interaction == ShowInteraction.StopShow ||
                    interaction == ShowInteraction.BackToLobby)
                {
                    continue;
                }

                foreach (ShowPhase phase in System.Enum.GetValues(typeof(ShowPhase)))
                {
                    Assert.AreEqual(ShowRules.IsAllowed(interaction, phase, true, Performer),
                        ShowRules.IsAllowed(interaction, phase, false, Performer), $"{interaction} in {phase}");
                }
            }
        }

        // ------------------------------------------------------------ Judges and scoring

        [TestCase(ShowPhase.Lobby, false)]
        [TestCase(ShowPhase.PrepRoom, true)]
        [TestCase(ShowPhase.Act, true)]
        [TestCase(ShowPhase.Finale, true)]
        [TestCase(ShowPhase.Results, false)]
        public void JudgesActOnlyWhileTheShowIsLive(ShowPhase phase, bool allowed)
        {
            Assert.AreEqual(allowed, ShowRules.JudgeMayAct(phase, Judge));
            Assert.IsFalse(ShowRules.JudgeMayAct(phase, Performer));
        }

        [TestCase(ShowPhase.PrepRoom, false)]
        [TestCase(ShowPhase.Entre, false)]
        [TestCase(ShowPhase.Act, true)]
        [TestCase(ShowPhase.Finale, true)]
        [TestCase(ShowPhase.Results, false)]
        public void JudgeReactionsOnlyMoveTheHypeOnceTheActStarts(ShowPhase phase, bool allowed)
        {
            Assert.AreEqual(allowed, ShowRules.JudgeMayReact(phase, Judge));
            Assert.IsFalse(ShowRules.JudgeMayReact(phase, Performer));
        }

        [Test]
        public void OnlyPerformersScoreAndOnlyInTheAct()
        {
            Assert.IsTrue(ShowRules.PerformerMayScore(ShowPhase.Act, Performer));
            Assert.IsFalse(ShowRules.PerformerMayScore(ShowPhase.Entre, Performer));
            Assert.IsFalse(ShowRules.PerformerMayScore(ShowPhase.Act, Judge));
        }

        // ------------------------------------------------------------ Prep room and stopping

        [Test]
        public void ThePrepRoomWaitsAFewSecondsEvenIfEveryoneIsOut()
        {
            Assert.IsFalse(ShowRules.PrepRoomDone(1.0, false, false));
            Assert.IsTrue(ShowRules.PrepRoomDone(3.5, false, false));
        }

        [Test]
        public void ThePrepRoomWaitsForPerformersInsideUntilTimeIsUp()
        {
            Assert.IsFalse(ShowRules.PrepRoomDone(20.0, true, false));
            Assert.IsTrue(ShowRules.PrepRoomDone(45.0, true, true));
        }

        [TestCase(ShowPhase.PrepRoom, 0, true)]
        [TestCase(ShowPhase.Act, 0, true)]
        [TestCase(ShowPhase.Finale, 0, true)]
        [TestCase(ShowPhase.Act, 1, false)]
        [TestCase(ShowPhase.Results, 0, false)]
        [TestCase(ShowPhase.Lobby, 0, false)]
        public void TheShowStopsWhenTheLastPerformerLeaves(ShowPhase phase, int performers, bool abort)
        {
            Assert.AreEqual(abort, ShowRules.ShouldAbort(phase, performers));
        }

        // ------------------------------------------------------------ Ladder

        [Test]
        public void TheLadderInTheRackCanBeTakenOnce()
        {
            Assert.IsTrue(ShowRules.CanTakeLadderFromRack(LadderMode.InRack));
            Assert.IsFalse(ShowRules.CanTakeLadderFromRack(LadderMode.Carried));
            Assert.IsFalse(ShowRules.CanTakeLadderFromRack(LadderMode.Standing));
        }

        [Test]
        public void AFallenLadderCanBePickedUp()
        {
            Assert.IsTrue(ShowRules.CanPickUpLadder(LadderMode.Fallen, 1, true));
        }

        [Test]
        public void AStandingLadderCanOnlyBePickedUpWhenNobodyIsOnIt()
        {
            Assert.IsTrue(ShowRules.CanPickUpLadder(LadderMode.Standing, 0, false));
            Assert.IsFalse(ShowRules.CanPickUpLadder(LadderMode.Standing, 1, false));
            Assert.IsFalse(ShowRules.CanPickUpLadder(LadderMode.Standing, 0, true));
        }

        [Test]
        public void ACarriedLadderCannotBeStolen()
        {
            Assert.IsFalse(ShowRules.CanPickUpLadder(LadderMode.Carried, 0, false));
            Assert.IsFalse(ShowRules.CanPickUpLadder(LadderMode.InRack, 0, false));
        }

        [Test]
        public void TheLadderFallsWhenItsCarrierLeaves()
        {
            Assert.AreEqual(LadderMode.Fallen, ShowRules.AfterCarrierLeft(LadderMode.Carried, false));
            Assert.AreEqual(LadderMode.Carried, ShowRules.AfterCarrierLeft(LadderMode.Carried, true));
            Assert.AreEqual(LadderMode.Standing, ShowRules.AfterCarrierLeft(LadderMode.Standing, false));
        }
    }
}
