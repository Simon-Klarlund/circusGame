using CircusGame.Show;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    public sealed class TrickDetectorTests
    {
        [Test]
        public void JumpCountsOnlyFromUpOnTheLadder()
        {
            var detector = new TrickDetector();
            Assert.IsTrue(detector.IsJumpFromLadder(3.6f));
            Assert.IsFalse(detector.IsJumpFromLadder(0.1f));
        }

        [Test]
        public void FlipIsReportedOncePerJump()
        {
            var detector = new TrickDetector();
            detector.OnTakeOff();
            Assert.IsFalse(detector.CheckFlip(200f));
            Assert.IsTrue(detector.CheckFlip(310f));
            Assert.IsFalse(detector.CheckFlip(400f));
            detector.OnTakeOff();
            Assert.IsTrue(detector.CheckFlip(360f));
        }

        [Test]
        public void CleanLandingIsATrick()
        {
            var detector = new TrickDetector();
            Assert.IsTrue(detector.TryEvaluateLanding(4f, 10f, true, false, out var isFail, out var trick, out _));
            Assert.IsFalse(isFail);
            Assert.AreEqual(TrickType.Landing, trick);
        }

        [Test]
        public void LandingLookingDownIsOnTheHead()
        {
            var detector = new TrickDetector();
            Assert.IsTrue(detector.TryEvaluateLanding(4f, 75f, true, false, out var isFail, out _, out var fail));
            Assert.IsTrue(isFail);
            Assert.AreEqual(FailType.LandedBadly, fail);
        }

        [Test]
        public void FallingOffIsAFailUnlessTheLadderFell()
        {
            var detector = new TrickDetector();
            Assert.IsTrue(detector.TryEvaluateLanding(3f, 0f, false, false, out var isFail, out _, out var fail));
            Assert.IsTrue(isFail);
            Assert.AreEqual(FailType.FellDown, fail);
            Assert.IsFalse(detector.TryEvaluateLanding(3f, 0f, false, true, out _, out _, out _));
        }

        [Test]
        public void SmallHopsDontCount()
        {
            Assert.IsFalse(new TrickDetector().TryEvaluateLanding(1f, 80f, true, false, out _, out _, out _));
        }

        [Test]
        public void BowMustFaceTheAudience()
        {
            var audience = new Vector3(0f, 0f, 10f);
            Assert.IsTrue(TrickDetector.IsFacingAudience(Vector3.forward, Vector3.zero, audience));
            Assert.IsFalse(TrickDetector.IsFacingAudience(Vector3.back, Vector3.zero, audience));
        }

        [Test]
        public void LadderClimbZoneIsInFrontOfTheLadder()
        {
            Assert.IsTrue(LadderGeometry.IsInClimbZone(new Vector3(0f, 0f, -0.45f), Vector3.zero, 0f, 0f));
            Assert.IsFalse(LadderGeometry.IsInClimbZone(new Vector3(0f, 0f, 1.5f), Vector3.zero, 0f, 0f));
            Assert.IsTrue(LadderGeometry.IsOnTop(new Vector3(0f, LadderGeometry.Height, 0.35f), Vector3.zero, 0f, 0f));
        }
    }
}
