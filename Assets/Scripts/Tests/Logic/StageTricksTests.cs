using System;
using CircusGame.Show;
using CircusGame.Stage;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class StageTricksTests
    {
        [Test]
        public void PlayPartsGiveTricks()
        {
            Assert.AreEqual(TrickType.TrampolineBounce, StageTricks.TrickFor(StagePartKind.Trampoline));
            Assert.AreEqual(TrickType.RingDive, StageTricks.TrickFor(StagePartKind.Ring));
            Assert.AreEqual(TrickType.SwingLeap, StageTricks.TrickFor(StagePartKind.Swing));
            Assert.AreEqual(TrickType.RopeClimb, StageTricks.TrickFor(StagePartKind.Rope));
            Assert.AreEqual(TrickType.RopeClimb, StageTricks.TrickFor(StagePartKind.Ladder));
        }

        [Test]
        public void BuildingPartsOnlyGiveHeight()
        {
            Assert.IsNull(StageTricks.TrickFor(StagePartKind.Platform));
            Assert.IsNull(StageTricks.TrickFor(StagePartKind.Pole));
            Assert.IsNull(StageTricks.TrickFor(StagePartKind.Crate));
            Assert.IsNull(StageTricks.TrickFor(StagePartKind.Stairs));
            Assert.IsNull(StageTricks.TrickFor(StagePartKind.SmokeVent));
        }

        [Test]
        public void EveryStageTrickHasAPartAndPoints()
        {
            var tuning = new ShowTuning();
            foreach (TrickType trick in Enum.GetValues(typeof(TrickType)))
            {
                if (!StageTricks.IsStageTrick(trick))
                {
                    continue;
                }

                var hasPart = false;
                foreach (StagePartKind kind in Enum.GetValues(typeof(StagePartKind)))
                {
                    hasPart |= StageTricks.Gives(kind, trick);
                }

                Assert.IsTrue(hasPart, trick.ToString());
                Assert.Greater(tuning.BasePoints(trick), 0f, trick.ToString());
                Assert.AreNotEqual(trick.ToString(), ShowTexts.Trick(trick), "needs an English name");
            }
        }

        [Test]
        public void OldTricksAreNotStageTricks()
        {
            Assert.IsFalse(StageTricks.IsStageTrick(TrickType.Flip));
            Assert.IsFalse(StageTricks.IsStageTrick(TrickType.JumpFromLadder));
            Assert.IsFalse(StageTricks.IsStageTrick(TrickType.HoldSteady));
        }

        [Test]
        public void TrickByteValuesAreStable()
        {
            // Tricks are sent over the network as bytes; new ones are appended.
            Assert.AreEqual(8, (int)TrickType.Bow);
            Assert.AreEqual(9, (int)TrickType.TrampolineBounce);
            Assert.AreEqual(7, (int)FailType.LadderNotPlaced);
        }

        [Test]
        public void FreeActCountsStageTricksAndOtherBeatsDont()
        {
            var free = new BeatDefinition(BeatType.FreeAct, 20f, 0f, "x", "y");
            var hold = new BeatDefinition(BeatType.ClimbLadder, 12f, 0f, "x", "y");
            Assert.IsTrue(free.Counts(TrickType.RingDive));
            Assert.IsTrue(free.Counts(TrickType.TrampolineBounce));
            Assert.IsFalse(hold.Counts(TrickType.RingDive));
        }

        [Test]
        public void StageCollapseHasEnglishTexts()
        {
            Assert.AreNotEqual(FailType.StageCollapsed.ToString(), ShowTexts.Fail(FailType.StageCollapsed));
            StringAssert.EndsWith("!", ShowTexts.FailVerb(FailType.StageCollapsed));
        }

        [Test]
        public void LockAndReservedHaveEnglishTexts()
        {
            var fallback = StageTexts.ForError((PlacementError)200);
            Assert.AreNotEqual(fallback, StageTexts.ForError(PlacementError.Locked));
            Assert.AreNotEqual(fallback, StageTexts.ForError(PlacementError.Reserved));
            Assert.AreEqual(8, (int)PlacementError.Locked);
        }
    }
}
