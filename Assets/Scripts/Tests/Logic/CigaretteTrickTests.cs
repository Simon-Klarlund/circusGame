using System.Collections.Generic;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class CigaretteTrickTests
    {
        static SmokeRingShot Shot(double time, float y = 1.6f, float dx = 0f, float dy = 0f, float dz = 1f, float feetY = 0f) =>
            new SmokeRingShot(time, 0f, y, 0f, dx, dy, dz, feetY);

        static List<TrickType> Judge(CigaretteTrickTracker tracker, SmokeRingShot shot, IReadOnlyList<SmokeHoop> hoops = null,
            bool stefanStanding = false, float stefanX = 0f, float stefanZ = 6f)
        {
            var results = new List<TrickType>();
            tracker.Evaluate(shot, hoops, stefanStanding, stefanX, 0f, stefanZ, results);
            return results;
        }

        [Test]
        public void RingThroughStageRingCounts()
        {
            var hoops = new[] { new SmokeHoop(0f, 1.7f, 5f, 0f, 0f, 1f, 0.8f) };
            Assert.Contains(TrickType.RingThroughRing, Judge(new CigaretteTrickTracker(), Shot(0), hoops));
        }

        [Test]
        public void RingMissingTheStageRingDoesNot()
        {
            var hoops = new[] { new SmokeHoop(3f, 1.7f, 5f, 0f, 0f, 1f, 0.8f) };
            Assert.IsEmpty(Judge(new CigaretteTrickTracker(), Shot(0), hoops));
        }

        [Test]
        public void StageRingSeenEdgeOnDoesNotCount()
        {
            var hoops = new[] { new SmokeHoop(0f, 1.6f, 5f, 1f, 0f, 0f, 0.8f) };
            Assert.IsEmpty(Judge(new CigaretteTrickTracker(), Shot(0), hoops));
        }

        [Test]
        public void StageRingBehindOrFarAwayDoesNotCount()
        {
            var behind = new[] { new SmokeHoop(0f, 1.6f, -5f, 0f, 0f, 1f, 0.8f) };
            var far = new[] { new SmokeHoop(0f, 1.6f, CigaretteTrickTuning.StageRingMaxDistance + 2f, 0f, 0f, 1f, 0.8f) };
            Assert.IsEmpty(Judge(new CigaretteTrickTracker(), Shot(0), behind));
            Assert.IsEmpty(Judge(new CigaretteTrickTracker(), Shot(0), far));
        }

        [Test]
        public void SecondRingThroughTheFirstIsADoubleRing()
        {
            var tracker = new CigaretteTrickTracker();
            Assert.IsEmpty(Judge(tracker, Shot(0)));
            Assert.Contains(TrickType.DoubleRing, Judge(tracker, Shot(1.6)));
        }

        [Test]
        public void SecondRingAimedElsewhereIsNotADoubleRing()
        {
            var tracker = new CigaretteTrickTracker();
            Judge(tracker, Shot(0));
            Assert.IsEmpty(Judge(tracker, Shot(1.6, dx: 1f, dz: 1f)));
        }

        [Test]
        public void SecondRingTooLateIsNotADoubleRing()
        {
            var tracker = new CigaretteTrickTracker();
            Judge(tracker, Shot(0));
            Assert.IsEmpty(Judge(tracker, Shot(CigaretteTrickTuning.DoubleRingWindowSeconds + 0.5)));
        }

        [Test]
        public void RingFromTheTopOfTheLadderCounts()
        {
            var tracker = new CigaretteTrickTracker();
            Assert.Contains(TrickType.SmokeFromTop, Judge(tracker, Shot(0, feetY: 2.4f)));
            Assert.IsEmpty(Judge(new CigaretteTrickTracker(), Shot(0, feetY: 0f)));
        }

        [Test]
        public void StefanHopsThroughARingAimedAtHer()
        {
            var tracker = new CigaretteTrickTracker();
            Assert.Contains(TrickType.StefanHop, Judge(tracker, Shot(0, y: 1.0f), null, true, 0f, 6f));
        }

        [Test]
        public void StefanDoesNotHopWhenClimbingTooCloseOrOnCooldown()
        {
            Assert.IsEmpty(Judge(new CigaretteTrickTracker(), Shot(0, y: 1.0f), null, false, 0f, 6f));
            Assert.IsEmpty(Judge(new CigaretteTrickTracker(), Shot(0, y: 1.0f), null, true, 0f, 1f));

            var tracker = new CigaretteTrickTracker();
            Judge(tracker, Shot(0, y: 1.0f), null, true, 0f, 6f);
            CollectionAssert.DoesNotContain(Judge(tracker, Shot(2, y: 1.0f), null, true, 0f, 6f), TrickType.StefanHop);
            Assert.Contains(TrickType.StefanHop,
                Judge(tracker, Shot(CigaretteTrickTuning.StefanHopCooldownSeconds + 1), null, true, 0f, 6f));
        }

        [Test]
        public void JumpingThroughYourOwnRingIsASmokeDiveOncePerRing()
        {
            // Ring blown from the top of the ladder (mouth 4 m), forward along +Z.
            var tracker = new CigaretteTrickTracker();
            Judge(tracker, Shot(0, y: 4f, feetY: 2.4f));
            var hoop = SmokeRingFlight.HoopAt(Shot(0, y: 4f), 1f).Value;

            Assert.IsFalse(tracker.TryDive(0.1, 0f, 2.4f, 0.2f), "standing in it as you blow");
            Assert.IsFalse(tracker.TryDive(1.0, 2f, hoop.CenterY - 1f, hoop.CenterZ), "beside the ring");
            Assert.IsFalse(tracker.TryDive(1.0, 0f, 0f, hoop.CenterZ), "walking on the floor");
            Assert.IsTrue(tracker.TryDive(1.0, 0f, hoop.CenterY - 1f, hoop.CenterZ));
            Assert.IsFalse(tracker.TryDive(1.1, 0f, hoop.CenterY - 1f, hoop.CenterZ), "only once per ring");
            Assert.IsFalse(new CigaretteTrickTracker().TryDive(1.0, 0f, 2f, 1f), "no ring blown");
            Assert.IsFalse(tracker.TryDive(SmokeRingFlight.Lifetime + 0.1, 0f, 3f, 2f));
        }

        [Test]
        public void ResetForgetsThePreviousRing()
        {
            var tracker = new CigaretteTrickTracker();
            Judge(tracker, Shot(0));
            tracker.Reset();
            Assert.IsEmpty(Judge(tracker, Shot(1.6)));
        }

        [Test]
        public void FlightSlowsDownAndWidens()
        {
            Assert.AreEqual(0f, SmokeRingFlight.DistanceAt(0f), 0.001f);
            Assert.Greater(SmokeRingFlight.DistanceAt(1f), SmokeRingFlight.DistanceAt(0.5f));
            Assert.Greater(SmokeRingFlight.DistanceAt(1f) - SmokeRingFlight.DistanceAt(0.5f),
                SmokeRingFlight.DistanceAt(3f) - SmokeRingFlight.DistanceAt(2.5f));
            Assert.Greater(SmokeRingFlight.RadiusAt(2f), SmokeRingFlight.RadiusAt(0.5f));
            Assert.IsNull(SmokeRingFlight.HoopAt(Shot(0), SmokeRingFlight.Lifetime));
        }

        [Test]
        public void CigaretteTricksArePaidLikeOtherTricksAndGetBoring()
        {
            var tuning = new ShowTuning();
            var model = new HypeModel(tuning);
            var first = model.ApplyTrick(TrickType.DoubleRing);
            var second = model.ApplyTrick(TrickType.DoubleRing);
            Assert.AreEqual(CigaretteTrickTuning.BasePoints(TrickType.DoubleRing) * tuning.TrickScale, first, 0.001f);
            Assert.AreEqual(first * tuning.RepeatFactor, second, 0.001f);
            Assert.AreEqual(first + second, model.FromCigaretteTricks, 0.001f);
        }

        [Test]
        public void PlainTricksDoNotCountAsCigaretteTricks()
        {
            var model = new HypeModel(new ShowTuning());
            model.ApplyTrick(TrickType.SmokeRing);
            model.ApplyTrick(TrickType.Flip);
            Assert.AreEqual(0f, model.FromCigaretteTricks, 0.001f);
        }

        [Test]
        public void EveryCigaretteTrickHasPointsAndAnEnglishName()
        {
            foreach (var trick in new[] { TrickType.RingThroughRing, TrickType.DoubleRing, TrickType.SmokeFromTop, TrickType.StefanHop })
            {
                Assert.IsTrue(CigaretteTrickTuning.IsCigaretteTrick(trick));
                Assert.Greater(new ShowTuning().BasePoints(trick), 0f);
                Assert.AreNotEqual(trick.ToString(), ShowTexts.Trick(trick));
            }
        }

        [Test]
        public void BreakdownShowsTheSmokeBonusOnlyWhenThereIsOne()
        {
            Assert.AreEqual("start 30 · tricks +22 (smoke tricks +6) · fails 0 (0) · boredom 0 · other 0",
                ShowTexts.HypeBreakdown(30f, 22f, 0f, 0, 0f, 0f, 6f));
            Assert.AreEqual("start 30 · tricks +22 · fails 0 (0) · boredom 0 · other 0",
                ShowTexts.HypeBreakdown(30f, 22f, 0f, 0, 0f, 0f));
        }
    }
}
