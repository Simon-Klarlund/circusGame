using CircusGame.Stage;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    public sealed class StagePlayZonesTests
    {
        [TearDown]
        public void ResetOrigin()
        {
            StageGrid.Origin = Vector3.zero;
        }

        static StagePart Part(StagePartKind kind, Vector3Int cell, int rotation = 0)
        {
            return new StagePart(1, kind, cell, rotation, 1, 0);
        }

        static Vector3 FeetAt(Vector3 bodyCenter) => bodyCenter - Vector3.up * (StagePlayZones.BodyHeight * 0.5f);

        [Test]
        public void TrampolineCountsJustAboveItsTop()
        {
            var trampoline = Part(StagePartKind.Trampoline, Vector3Int.zero);
            Assert.IsTrue(StagePlayZones.IsOnTrampoline(trampoline, new Vector3(0f, 0.6f, 0f)));
        }

        [Test]
        public void TrampolineDoesNotCountBesideOrFarAbove()
        {
            var trampoline = Part(StagePartKind.Trampoline, Vector3Int.zero);
            Assert.IsFalse(StagePlayZones.IsOnTrampoline(trampoline, new Vector3(3f, 0.5f, 0f)));
            Assert.IsFalse(StagePlayZones.IsOnTrampoline(trampoline, new Vector3(0f, 1.5f, 0f)));
        }

        [Test]
        public void OtherPartsAreNotTrampolines()
        {
            var platform = Part(StagePartKind.Platform, Vector3Int.zero);
            Assert.IsFalse(StagePlayZones.IsOnTrampoline(platform, new Vector3(0f, 0.25f, 0f)));
        }

        [Test]
        public void StageOriginMovesTheTrampolineZone()
        {
            StageGrid.Origin = new Vector3(5f, 0f, 12f);
            var trampoline = Part(StagePartKind.Trampoline, Vector3Int.zero);
            Assert.IsTrue(StagePlayZones.IsOnTrampoline(trampoline, new Vector3(5f, 0.5f, 12f)));
            Assert.IsFalse(StagePlayZones.IsOnTrampoline(trampoline, new Vector3(0f, 0.5f, 0f)));
        }

        [Test]
        public void LadderZoneIsInFrontAtMidHeightOnly()
        {
            var ladder = Part(StagePartKind.Ladder, Vector3Int.zero);
            Assert.IsTrue(StagePlayZones.IsInClimbZone(ladder, new Vector3(0f, 1f, 0.5f)));
            Assert.IsFalse(StagePlayZones.IsInClimbZone(ladder, new Vector3(2f, 1f, 0.5f)));
        }

        [Test]
        public void LadderZoneFollowsRotation()
        {
            var ladder = Part(StagePartKind.Ladder, Vector3Int.zero, 6);
            Assert.IsTrue(StagePlayZones.IsInClimbZone(ladder, new Vector3(0.5f, 1f, 0f)));
            Assert.IsFalse(StagePlayZones.IsInClimbZone(ladder, new Vector3(0f, 1f, 1.5f)));
        }

        [Test]
        public void RopeIsReachableFromBelowButNotNearItsTop()
        {
            var rope = Part(StagePartKind.Rope, new Vector3Int(0, 16, 0));
            var bottom = StagePlayZones.ToPartFrame(rope, new Vector3(0f, 4f, 0f));
            Assert.AreEqual(0f, bottom.y, 0.001f);
            Assert.IsTrue(StagePlayZones.IsInClimbZone(rope, new Vector3(0f, 3.5f, 0f)));
            Assert.IsFalse(StagePlayZones.IsInClimbZone(rope, new Vector3(0f, 5.8f, 0f)));
        }

        [Test]
        public void SwingZoneIsAroundTheSeat()
        {
            var swing = Part(StagePartKind.Swing, new Vector3Int(0, 16, 0));
            Assert.IsTrue(StagePlayZones.IsInClimbZone(swing, new Vector3(0f, 4f, 0.2f)));
            Assert.IsFalse(StagePlayZones.IsInClimbZone(swing, new Vector3(0f, 4f, 3f)));
        }

        [Test]
        public void ClimbTopIsOnlyNearTheTopOfLadderAndRope()
        {
            var ladder = Part(StagePartKind.Ladder, Vector3Int.zero);
            var ladderHeight = StagePlayZones.SizeMeters(ladder).y;
            Assert.IsTrue(StagePlayZones.IsAtClimbTop(ladder, new Vector3(0f, ladderHeight - 0.2f, 0.3f)));
            Assert.IsFalse(StagePlayZones.IsAtClimbTop(ladder, new Vector3(0f, 0.2f, 0.3f)));

            var rope = Part(StagePartKind.Rope, new Vector3Int(0, 16, 0));
            Assert.IsTrue(StagePlayZones.IsAtClimbTop(rope, new Vector3(0f, 4f, 0f)));
            Assert.IsFalse(StagePlayZones.IsAtClimbTop(rope, new Vector3(0f, 2.8f, 0f)));
        }

        [Test]
        public void MovingThroughTheRingHoleCrosses()
        {
            var ring = Part(StagePartKind.Ring, Vector3Int.zero);
            var c = StagePlayZones.RingCenter(ring);
            Assert.IsTrue(StagePlayZones.CrossedRing(ring, FeetAt(c - Vector3.forward), FeetAt(c + Vector3.forward)));
        }

        [Test]
        public void RingFollowsRotation()
        {
            var ring = Part(StagePartKind.Ring, Vector3Int.zero, 6);
            var c = StagePlayZones.RingCenter(ring);
            Assert.IsTrue(StagePlayZones.CrossedRing(ring, FeetAt(c - Vector3.right), FeetAt(c + Vector3.right)));
            Assert.IsFalse(StagePlayZones.CrossedRing(ring, FeetAt(c - Vector3.forward), FeetAt(c + Vector3.forward)));
        }

        [Test]
        public void MovingAlongTheRingPlaneDoesNotCross()
        {
            var ring = Part(StagePartKind.Ring, Vector3Int.zero);
            var c = StagePlayZones.RingCenter(ring);
            var offset = Vector3.forward * 0.5f;
            Assert.IsFalse(StagePlayZones.CrossedRing(ring, FeetAt(c + offset - Vector3.right), FeetAt(c + offset + Vector3.right)));
        }

        [Test]
        public void PassingFarOutsideTheHoleDoesNotCross()
        {
            var ring = Part(StagePartKind.Ring, Vector3Int.zero);
            var c = StagePlayZones.RingCenter(ring) + Vector3.right * 3f;
            Assert.IsFalse(StagePlayZones.CrossedRing(ring, FeetAt(c - Vector3.forward), FeetAt(c + Vector3.forward)));
        }
    }
}
