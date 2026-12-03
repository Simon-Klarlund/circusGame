using CircusGame.PreShow;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class PreShowTests
    {
        [Test]
        public void ThePreShowCapacityIsTheTentsSeats()
        {
            // #371: the pre-show panel and the day board must show the same seat count.
            Assert.AreEqual(new CircusGame.Coupling.CouplingTuning().BaseSeats, new PreShowTuning().Capacity);
        }

        [Test]
        public void EachJobHasOneHolderAndEachPlayerOneJob()
        {
            var roles = new PreShowRoles();
            Assert.IsTrue(roles.TryTake(1, PreShowRole.Barker));
            Assert.IsFalse(roles.TryTake(2, PreShowRole.Barker), "the job is taken");
            Assert.IsTrue(roles.TryTake(1, PreShowRole.Barker), "asking again keeps it");

            Assert.IsTrue(roles.TryTake(1, PreShowRole.Kiosk), "switching jobs leaves the old one");
            Assert.IsFalse(roles.IsTaken(PreShowRole.Barker));
            Assert.AreEqual(PreShowRole.Kiosk, roles.RoleOf(1));
            Assert.IsTrue(roles.TryTake(2, PreShowRole.Barker));
        }

        [Test]
        public void LeavingAndClearingFreeTheJobs()
        {
            var roles = new PreShowRoles();
            roles.TryTake(1, PreShowRole.TicketSeller);
            Assert.IsTrue(roles.Leave(1));
            Assert.IsFalse(roles.Leave(1));
            Assert.AreEqual(PreShowRole.None, roles.RoleOf(1));

            roles.TryTake(1, PreShowRole.Helper);
            roles.Clear();
            Assert.IsFalse(roles.IsTaken(PreShowRole.Helper));
            Assert.IsFalse(roles.TryTake(1, PreShowRole.None));
        }

        [Test]
        public void PostersBringMorePeopleToTheBooth()
        {
            var crowd = new PreShowCrowd();
            Assert.Greater(crowd.ArrivalsPerMinute(3), crowd.ArrivalsPerMinute(0));

            // A minute with no posters brings the base number of people to the line.
            for (var i = 0; i < 61; i++)
            {
                crowd.Tick(1f, 0, true);
            }

            Assert.AreEqual((int)crowd.Tuning.BaseArrivalsPerMinute, crowd.Queue);
            Assert.AreEqual(0, crowd.Inside, "nobody gets in without a seller or the slow gate");
        }

        [Test]
        public void TheLineNeverGetsLongerThanTheLimit()
        {
            var crowd = new PreShowCrowd();
            for (var i = 0; i < 600; i++)
            {
                crowd.Tick(1f, 3, true);
            }

            Assert.AreEqual(crowd.Tuning.MaxQueue, crowd.Queue);
        }

        [Test]
        public void AnUnattendedBoothLetsPeopleInSlowly()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(3, 0, 0, 0);
            crowd.Tick(crowd.Tuning.UnattendedAdmitSeconds + 0.1f, 0, false);
            Assert.AreEqual(1, crowd.Inside);
            Assert.AreEqual(2, crowd.Queue);
        }

        [Test]
        public void TheSellerLetsPeopleInOneByOneButNotFasterThanTheCooldown()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(3, 0, 0, 0);
            Assert.IsTrue(crowd.TryAdmit());
            Assert.IsFalse(crowd.TryAdmit(), "too quick");
            crowd.Tick(crowd.Tuning.SellerAdmitSeconds + 0.01f, 0, true);
            Assert.IsTrue(crowd.TryAdmit());
            Assert.AreEqual(2, crowd.Inside);
            Assert.AreEqual(1, crowd.Queue);
        }

        [Test]
        public void NobodyIsLetInWhenTheTentIsFullOrTheLineIsEmpty()
        {
            var crowd = new PreShowCrowd();
            Assert.IsFalse(crowd.TryAdmit(), "empty line");

            crowd.SetState(2, crowd.Tuning.Capacity, 0, 0);
            Assert.IsTrue(crowd.IsFull);
            Assert.IsFalse(crowd.TryAdmit());
        }

        [Test]
        public void TheBarkerPullsPeopleIntoTheLineWithACooldown()
        {
            var crowd = new PreShowCrowd();
            Assert.IsTrue(crowd.TryShout(ShoutHit.Ok));
            Assert.AreEqual(crowd.Tuning.ShoutPullsIn, crowd.Queue);
            Assert.IsFalse(crowd.TryShout(ShoutHit.Ok), "the voice is tired");

            crowd.Tick(crowd.Tuning.ShoutCooldownSeconds + 0.1f, 0, true);
            Assert.IsTrue(crowd.TryShout(ShoutHit.Ok));
        }

        [Test]
        public void ABetterShoutPullsInMorePeople()
        {
            var tuning = PreShowTuning.Default;
            var perfect = new PreShowCrowd();
            var miss = new PreShowCrowd();
            perfect.TryShout(ShoutHit.Perfect);
            miss.TryShout(ShoutHit.Miss);
            Assert.AreEqual(tuning.ShoutPerfectPullsIn, perfect.Queue);
            Assert.AreEqual(tuning.ShoutMissPullsIn, miss.Queue);
            Assert.Greater(perfect.Queue, miss.Queue);

            miss.Tick(tuning.ShoutMissCooldownSeconds + 0.1f, 0, true);
            Assert.IsTrue(miss.TryShout(ShoutHit.Miss), "a miss has the shorter cooldown");
        }

        [Test]
        public void TheHostJudgesTheShoutAgainstItsOwnClock()
        {
            // The host is exactly on the target: the target phase is perfect, a bit off is ok, far off is a miss.
            var now = BarkerShout.TargetPhase * BarkerShout.CycleSeconds + 10 * BarkerShout.CycleSeconds;
            Assert.AreEqual(ShoutHit.Perfect, BarkerShout.Judge(BarkerShout.TargetPhase, now));
            var okPhase = BarkerShout.TargetPhase + 0.2f / BarkerShout.CycleSeconds;
            Assert.AreEqual(ShoutHit.Ok, BarkerShout.Judge(okPhase, now));
            Assert.AreEqual(ShoutHit.Miss, BarkerShout.Judge(0.9f, now));
            Assert.AreEqual(ShoutHit.Miss, BarkerShout.Judge(0.0f, now));

            // A client claiming a perfect phase while the host's clock is far from it is lying (or lagging too much).
            Assert.AreEqual(ShoutHit.Miss, BarkerShout.Judge(BarkerShout.TargetPhase, now + BarkerShout.CycleSeconds * 0.5));
        }

        [Test]
        public void TheStartOpensWhenEnoughPeopleAreInside()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(0, crowd.Tuning.MinInsideToStart - 1, 0, 0);
            Assert.IsFalse(crowd.ReadyToStart);
            crowd.SetState(0, crowd.Tuning.MinInsideToStart, 0, 0);
            Assert.IsTrue(crowd.ReadyToStart);
        }

        [Test]
        public void TheKioskOnlySellsToPeopleWhoAreThereAndNotTooOften()
        {
            var crowd = new PreShowCrowd();
            Assert.AreEqual(0, crowd.TrySellSnack(), "nobody to sell to");

            crowd.SetState(1, 1, 0, 0);
            Assert.AreEqual(crowd.Tuning.SnackLei, crowd.TrySellSnack());
            Assert.AreEqual(0, crowd.TrySellSnack(), "too quick");

            crowd.Tick(crowd.Tuning.SnackCooldownSeconds + 0.1f, 0, true);
            Assert.AreEqual(crowd.Tuning.SnackLei, crowd.TrySellSnack());
            crowd.Tick(crowd.Tuning.SnackCooldownSeconds + 0.1f, 0, true);
            Assert.AreEqual(0, crowd.TrySellSnack(), "two people, two snacks");
        }

        [Test]
        public void TheHelperNeedsTheToolsInOrderAndPerfectPlayGivesFiveHype()
        {
            var crowd = new PreShowCrowd();
            var tuning = crowd.Tuning;
            Assert.IsFalse(crowd.TryCare(1, ShoutHit.Perfect), "powder before comb");
            for (var tool = 0; tool < BeardCare.StepCount; tool++)
            {
                Assert.IsTrue(crowd.TryCare(tool, ShoutHit.Perfect));
                Assert.IsFalse(crowd.TryCare(tool + 1, ShoutHit.Perfect), "too quick");
                crowd.Tick(tuning.PrepCooldownSeconds + 0.1f, 0, true);
            }

            Assert.IsFalse(crowd.TryCare(0, ShoutHit.Perfect), "done");
            Assert.AreEqual(5f, crowd.StartHypeBonus, 1e-3);
        }

        [Test]
        public void SloppyBeardCareStillGivesTheOldThree()
        {
            var crowd = new PreShowCrowd();
            for (var tool = 0; tool < BeardCare.StepCount; tool++)
            {
                Assert.IsTrue(crowd.TryCare(tool, ShoutHit.Miss));
                crowd.Tick(crowd.Tuning.PrepCooldownSeconds + 0.1f, 0, true);
            }

            Assert.AreEqual(3f, crowd.StartHypeBonus, 1e-3);
        }

        [Test]
        public void ChangeIsJudgedFromWhatWasDueAndClaimsAreClamped()
        {
            var t = PreShowTuning.Default;
            Assert.AreEqual(40, ChangeMaking.Due(50, t));

            var fair = ChangeMaking.Judge(50, 40, t);
            Assert.IsFalse(fair.Noticed);
            Assert.AreEqual(0, fair.Profit);

            var little = ChangeMaking.Judge(50, 30, t);
            Assert.IsFalse(little.Noticed, "10 of 40 is under the notice share");
            Assert.AreEqual(10, little.Profit);

            var greedy = ChangeMaking.Judge(50, 20, t);
            Assert.IsTrue(greedy.Noticed);
            Assert.AreEqual(0, greedy.Profit, "a noticed cheat earns nothing");

            Assert.AreEqual(40, ChangeMaking.Judge(50, 200, t).Given, "never more than due");
            Assert.IsFalse(ChangeMaking.Judge(5, 0, t).Noticed, "nothing due, nothing to short");
        }

        [Test]
        public void NoticedCheatsCostHypeAndSendPeopleAway()
        {
            var crowd = new PreShowCrowd();
            var t = crowd.Tuning;
            crowd.SetState(8, 0, 0, 0);
            Assert.AreEqual(20, crowd.FrontNote);

            Assert.IsTrue(crowd.TryMakeChange(0, out var first));
            Assert.IsTrue(first.Noticed);
            Assert.AreEqual(0, crowd.Inside, "the customer left without a ticket");
            Assert.AreEqual(0, first.WalkedOut);
            Assert.AreEqual(-t.NoticedHypePenalty, crowd.StartHypeBonus, 1e-4);

            crowd.Tick(t.SellerAdmitSeconds + 0.1f, 0, true);
            Assert.AreEqual(50, crowd.FrontNote, "the next customer pays differently");
            Assert.IsTrue(crowd.TryMakeChange(0, out var second));
            Assert.AreEqual(t.WalkoutLeaves, second.WalkedOut);
            Assert.AreEqual(8 - 2 - t.WalkoutLeaves, crowd.Queue);
            Assert.AreEqual(-2 * t.NoticedHypePenalty, crowd.StartHypeBonus, 1e-4);
        }

        [Test]
        public void FairAndSlightlyShortChangeLetsThePersonIn()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(3, 0, 0, 0);
            Assert.IsTrue(crowd.TryMakeChange(10, out var fair));
            Assert.AreEqual(1, crowd.Inside);
            Assert.IsFalse(fair.Noticed);
            crowd.Tick(crowd.Tuning.SellerAdmitSeconds + 0.1f, 0, true);
            Assert.IsTrue(crowd.TryMakeChange(30, out var little));
            Assert.AreEqual(10, little.Profit);
            Assert.AreEqual(2, crowd.Inside);
            Assert.AreEqual(0, crowd.NoticedCheats);
        }

        [Test]
        public void CheatingCanOnlyCostSomuchHype()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(0, 0, 0, 0, 0, 99);
            Assert.AreEqual(-crowd.Tuning.MaxCheatHypePenalty, crowd.StartHypeBonus, 1e-4);
        }

        [Test]
        public void ResetEmptiesTheTentAndTheLine()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(3, 9, 4, 2);
            crowd.Reset();
            Assert.AreEqual(0, crowd.Queue);
            Assert.AreEqual(0, crowd.Inside);
            Assert.AreEqual(0, crowd.SnacksSold);
            Assert.AreEqual(0f, crowd.StartHypeBonus);
        }

        [Test]
        public void ARobbedPersonStaysRobbedWhileTheLineMoves()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(3, 0, 0, 0);
            var ledger = new CircusGame.Pickpocket.PickpocketLedger();
            var person = new CircusGame.Police.PlanePoint(0f, -2.4f);
            var behind = new CircusGame.Police.PlanePoint(0f, -3.2f);
            var serial = crowd.SerialAt(1);

            var first = QueueTheft.Resolve(ledger, 1, serial, 1, person, behind, 0.99, 0.5);
            Assert.AreEqual(CircusGame.Pickpocket.PickpocketResult.Stolen, first.Result);

            crowd.TryAdmit();
            Assert.AreEqual(crowd.SerialAt(0), serial, "the same person is now at the front");
            var again = QueueTheft.Resolve(ledger, 2, crowd.SerialAt(0), 1, new CircusGame.Police.PlanePoint(0f, -1.5f), behind, 0.99, 0.5);
            Assert.AreEqual(CircusGame.Pickpocket.PickpocketResult.AlreadyRobbed, again.Result);
        }

        [Test]
        public void PeopleInTheLineSeeAThiefInFrontOfThemOnly()
        {
            var person = new CircusGame.Police.PlanePoint(0f, -2.4f);
            Assert.IsTrue(QueueTheft.IsLooking(person, new CircusGame.Police.PlanePoint(0f, -1.8f)));
            Assert.IsFalse(QueueTheft.IsLooking(person, new CircusGame.Police.PlanePoint(0f, -3.2f)));
        }

        [Test]
        public void ANoticedThiefScaresTheFrontOfTheLineOff()
        {
            var crowd = new PreShowCrowd();
            crowd.SetState(5, 0, 0, 0);
            Assert.AreEqual(2, crowd.Scare());
            Assert.AreEqual(3, crowd.Queue);
            Assert.AreEqual(2, crowd.LeftTheLine);
            Assert.AreEqual(0, crowd.Inside, "scared people do not go in");

            crowd.SetState(1, 0, 0, 0);
            Assert.AreEqual(1, crowd.Scare(), "never more than are waiting");
        }
    }
}
