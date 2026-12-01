using System.Collections.Generic;
using System.Linq;
using CircusGame.Show;
using CircusGame.Stage;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class StageComboTests
    {
        static List<TrickType> Feed(StageComboTracker tracker, params (TrickType trick, double time)[] tricks)
        {
            var all = new List<TrickType>();
            foreach (var (trick, time) in tricks)
            {
                tracker.Record(trick, time, all);
            }

            return all;
        }

        [Test]
        public void BounceThenRingIsCannonball()
        {
            var combos = Feed(new StageComboTracker(), (TrickType.TrampolineBounce, 0), (TrickType.RingDive, 1.5));
            CollectionAssert.AreEqual(new[] { TrickType.Cannonball }, combos);
        }

        [Test]
        public void SlowRingDiveIsNoCombo()
        {
            var combos = Feed(new StageComboTracker(), (TrickType.TrampolineBounce, 0), (TrickType.RingDive, 3.0));
            Assert.IsEmpty(combos);
        }

        [Test]
        public void OneBounceOnlyPaysOneCannonball()
        {
            var combos = Feed(new StageComboTracker(), (TrickType.TrampolineBounce, 0), (TrickType.RingDive, 1.0),
                (TrickType.RingDive, 2.0));
            Assert.AreEqual(1, combos.Count);
        }

        [Test]
        public void FlipInBetweenKeepsTheCombo()
        {
            var combos = Feed(new StageComboTracker(), (TrickType.SwingLeap, 0), (TrickType.Flip, 0.8), (TrickType.RingDive, 1.6));
            CollectionAssert.AreEqual(new[] { TrickType.SwingThroughRing }, combos);
        }

        [Test]
        public void MostRecentStarterWins()
        {
            var combos = Feed(new StageComboTracker(), (TrickType.TrampolineBounce, 0), (TrickType.SwingLeap, 1.0),
                (TrickType.RingDive, 2.0));
            CollectionAssert.AreEqual(new[] { TrickType.SwingThroughRing }, combos);
        }

        [Test]
        public void ClimbThenJumpIsHighDive()
        {
            var combos = Feed(new StageComboTracker(), (TrickType.RopeClimb, 0), (TrickType.JumpFromLadder, 4.0));
            CollectionAssert.AreEqual(new[] { TrickType.ClimbAndDive }, combos);
            Assert.IsEmpty(Feed(new StageComboTracker(), (TrickType.RopeClimb, 0), (TrickType.JumpFromLadder, 6.0)));
        }

        [Test]
        public void FourQuickBouncesPayTheStreakOnce()
        {
            var tracker = new StageComboTracker();
            var combos = Feed(tracker, (TrickType.TrampolineBounce, 0), (TrickType.TrampolineBounce, 1.2),
                (TrickType.TrampolineBounce, 2.4), (TrickType.TrampolineBounce, 3.6), (TrickType.TrampolineBounce, 4.8));
            CollectionAssert.AreEqual(new[] { TrickType.BounceStreak }, combos);
            Assert.AreEqual(5, tracker.BounceStreak);
        }

        [Test]
        public void PauseBreaksTheStreak()
        {
            var tracker = new StageComboTracker();
            var combos = Feed(tracker, (TrickType.TrampolineBounce, 0), (TrickType.TrampolineBounce, 1),
                (TrickType.TrampolineBounce, 2), (TrickType.TrampolineBounce, 5));
            Assert.IsEmpty(combos);
            Assert.AreEqual(1, tracker.BounceStreak);
        }

        [Test]
        public void ResetForgetsEverything()
        {
            var tracker = new StageComboTracker();
            Feed(tracker, (TrickType.TrampolineBounce, 0));
            tracker.Reset();
            Assert.AreEqual(0, tracker.BounceStreak);
            Assert.IsEmpty(Feed(tracker, (TrickType.RingDive, 0.5)));
        }

        [Test]
        public void CombosOutscoreTheirPartsAlone()
        {
            var tuning = new ShowTuning();
            Assert.Greater(tuning.BasePoints(TrickType.Cannonball), tuning.BasePoints(TrickType.TrampolineBounce));
            Assert.Greater(tuning.BasePoints(TrickType.SwingThroughRing), tuning.BasePoints(TrickType.SwingLeap));
            foreach (var combo in new[] { TrickType.Cannonball, TrickType.SwingThroughRing, TrickType.ClimbAndDive, TrickType.BounceStreak })
            {
                Assert.IsTrue(StageComboTuning.IsCombo(combo));
                Assert.Greater(tuning.BasePoints(combo), 0f);
                Assert.AreNotEqual(combo.ToString(), ShowTexts.Trick(combo), "combo needs an English name");
                Assert.IsFalse(StageTricks.IsStageTrick(combo), "combos are paid by the server, never reported by clients");
            }
        }

        [Test]
        public void StageActOnlyWithATrickPart()
        {
            Assert.IsTrue(StageTricks.HasTrickPart(new[] { StagePartKind.Platform, StagePartKind.Trampoline }));
            Assert.IsFalse(StageTricks.HasTrickPart(new[] { StagePartKind.Platform, StagePartKind.Crate, StagePartKind.SmokeVent }));
            Assert.IsFalse(StageTricks.HasTrickPart(null));

            var withStage = ActDefinition.Build(true, true, true).Select(b => b.Type).ToList();
            var free = withStage.IndexOf(BeatType.FreeAct);
            Assert.AreEqual(BeatType.StageAct, withStage[free + 1]);
            CollectionAssert.DoesNotContain(ActDefinition.Build(true, true).Select(b => b.Type), BeatType.StageAct);

            var shortWithStage = ActDefinition.Build(false, false, true).Select(b => b.Type).ToList();
            CollectionAssert.Contains(shortWithStage, BeatType.StageAct);
        }

        [Test]
        public void StageActCountsStageTricksAndCombos()
        {
            var beat = ActDefinition.Build(true, false, true).First(b => b.Type == BeatType.StageAct);
            Assert.IsTrue(beat.Counts(TrickType.TrampolineBounce));
            Assert.IsTrue(beat.Counts(TrickType.Cannonball));
            Assert.IsTrue(beat.Counts(TrickType.JumpFromLadder));
            Assert.IsFalse(beat.Counts(TrickType.SmokeRing));
            Assert.IsFalse(beat.Counts(TrickType.Bow));
        }
    }
}
