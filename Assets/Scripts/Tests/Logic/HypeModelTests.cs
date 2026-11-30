using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class HypeModelTests
    {
        static HypeModel Create(out ShowTuning tuning)
        {
            tuning = new ShowTuning();
            return new HypeModel(tuning);
        }

        [Test]
        public void StartsAtStartHype()
        {
            var model = Create(out var tuning);
            Assert.AreEqual(tuning.StartHype, model.Hype, 0.001f);
            Assert.AreEqual(CrowdMood.Murmur, model.Mood);
        }

        [Test]
        public void TrickGivesBasePointsTimesScale()
        {
            var model = Create(out var tuning);
            var gain = model.ApplyTrick(TrickType.Flip);
            Assert.AreEqual(tuning.BasePoints(TrickType.Flip) * tuning.TrickScale, gain, 0.001f);
        }

        [Test]
        public void PerfectTimingNearCymbal()
        {
            var model = Create(out var tuning);
            Assert.AreEqual(tuning.PerfectMultiplier, model.TimingMultiplier(0.2f, true), 0.001f);
            Assert.AreEqual(tuning.PerfectMultiplier, model.TimingMultiplier(-0.25f, true), 0.001f);
            Assert.AreEqual(tuning.InBeatMultiplier, model.TimingMultiplier(1.5f, true), 0.001f);
            Assert.AreEqual(tuning.OffBeatMultiplier, model.TimingMultiplier(0.1f, false), 0.001f);
        }

        [Test]
        public void RepeatingATrickGetsBoring()
        {
            var model = Create(out var tuning);
            var first = model.ApplyTrick(TrickType.Pose);
            var second = model.ApplyTrick(TrickType.Pose);
            var third = model.ApplyTrick(TrickType.Pose);
            Assert.AreEqual(first * tuning.RepeatFactor, second, 0.001f);
            Assert.AreEqual(first * tuning.RepeatFactor * tuning.RepeatFactor, third, 0.001f);
        }

        [Test]
        public void HoldingTheLadderNeverGetsBoring()
        {
            var model = Create(out _);
            var first = model.ApplyTrick(TrickType.HoldSteady);
            var fifth = 0f;
            for (var i = 0; i < 4; i++)
            {
                fifth = model.ApplyTrick(TrickType.HoldSteady);
            }

            Assert.AreEqual(first, fifth, 0.001f);
        }

        [Test]
        public void FirstFailIsFunnyLaterFailsCost()
        {
            var model = Create(out var tuning);
            Assert.AreEqual(tuning.FirstFailBonus, model.ApplyFail(FailType.LadderFell), 0.001f);
            Assert.AreEqual(-tuning.LaterFailPenalty, model.ApplyFail(FailType.FellDown), 0.001f);
            Assert.AreEqual(FailType.LadderFell, model.FirstFail);
            Assert.AreEqual(2, model.FailCount);
        }

        [Test]
        public void HypeStaysBetweenZeroAndHundred()
        {
            var model = Create(out var tuning);
            for (var i = 0; i < 50; i++)
            {
                model.ApplyFail(FailType.FellDown);
            }

            Assert.AreEqual(0f, model.Hype, 0.001f);

            for (var i = 0; i < 200; i++)
            {
                model.ApplyTrick(TrickType.HoldSteady, tuning.PerfectMultiplier, 10f);
            }

            Assert.AreEqual(tuning.MaxHype, model.Hype, 0.001f);
        }

        [Test]
        public void IdleTimeCostsHypeAfterGrace()
        {
            var model = Create(out var tuning);
            var start = model.Hype;
            model.Tick(tuning.IdleGraceSeconds, false);
            Assert.AreEqual(start, model.Hype, 0.001f);
            model.Tick(3f, false);
            Assert.AreEqual(start - 3f * tuning.IdlePerSecond, model.Hype, 0.001f);
        }

        [Test]
        public void DangerRaisesHypeAndResetsIdle()
        {
            var model = Create(out var tuning);
            var start = model.Hype;
            model.Tick(2f, true);
            Assert.AreEqual(start + 2f * tuning.DangerPerSecond, model.Hype, 0.001f);
        }

        [Test]
        public void BestTrickIsTheBiggestSingleGain()
        {
            var model = Create(out _);
            model.ApplyTrick(TrickType.Pose);
            model.ApplyTrick(TrickType.Flip);
            model.ApplyTrick(TrickType.Bow);
            Assert.AreEqual(TrickType.Flip, model.BestTrick);
        }

        [TestCase(0f, CrowdMood.Hostile)]
        [TestCase(19.9f, CrowdMood.Hostile)]
        [TestCase(20f, CrowdMood.Murmur)]
        [TestCase(40f, CrowdMood.Applause)]
        [TestCase(67f, CrowdMood.Cheer)]
        [TestCase(85f, CrowdMood.Ovation)]
        public void MoodBands(float hype, CrowdMood expected)
        {
            Assert.AreEqual(expected, HypeModel.MoodFor(hype));
        }

        [Test]
        public void BreakdownAddsUpToTheFinalHype()
        {
            var model = Create(out var tuning);
            model.ApplyTrick(TrickType.Flip);
            model.ApplyFail(FailType.Coughed);
            model.ApplyFail(FailType.Coughed);
            model.ApplyJudgeReaction(false);
            model.Tick(tuning.IdleGraceSeconds + 10f, false);

            var sum = tuning.StartHype + model.FromTricks + model.FromFails + model.FromIdle + model.FromOther;
            Assert.AreEqual(model.Hype, sum, 0.001f);
            Assert.Less(model.FromIdle, 0f);
            Assert.AreEqual(tuning.FirstFailBonus - tuning.LaterFailPenalty, model.FromFails, 0.001f);
        }

        [Test]
        public void BreakdownOnlyCountsWhatTheClampLetThrough()
        {
            var model = Create(out var tuning);
            model.Tick(tuning.IdleGraceSeconds + 1000f, false);

            Assert.AreEqual(0f, model.Hype, 0.001f);
            Assert.AreEqual(-tuning.StartHype, model.FromIdle, 0.001f);
        }

        [Test]
        public void BreakdownTextIsSignedAndRounded()
        {
            Assert.AreEqual("start 30 · tricks +22 · fejl -15 (4) · kedsomhed -31 · andet 0",
                ShowTexts.HypeBreakdown(30f, 21.6f, -15.2f, 4, -31f, 0.2f));
        }
    }
}
