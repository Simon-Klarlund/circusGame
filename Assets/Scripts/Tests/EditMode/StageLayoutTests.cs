using CircusGame.Stage;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    public class StageLayoutTests
    {
        static StagePart Part(StagePartKind kind, int x, int y, int z, int rotation = 0, int length = 1) =>
            new StagePart(0, kind, new Vector3Int(x, y, z), rotation, length, 0);

        static StageLayout NewLayout() => new StageLayout(StageLimits.Default);

        [Test]
        public void ExtremeCellsAreOutOfBoundsWithoutOverflow()
        {
            var layout = NewLayout();
            Assert.AreEqual(PlacementError.OutOfBounds, layout.Validate(Part(StagePartKind.Platform, int.MinValue, 0, 0)));
            Assert.AreEqual(PlacementError.OutOfBounds, layout.Validate(Part(StagePartKind.Platform, 0, 0, int.MaxValue)));
            Assert.AreEqual(PlacementError.OutOfBounds, layout.Validate(Part(StagePartKind.Platform, 0, int.MaxValue, 0)));
        }

        [Test]
        public void PlatformOnTheFloorCanBePlaced()
        {
            var layout = NewLayout();
            Assert.AreEqual(PlacementError.None, layout.TryPlace(Part(StagePartKind.Platform, 0, 0, 0), out var placed));
            Assert.AreEqual(1, placed.Id);
            Assert.AreEqual(1, layout.Count);
        }

        [Test]
        public void OverlappingPartsAreRefusedButTouchingIsFine()
        {
            var layout = NewLayout();
            layout.TryPlace(Part(StagePartKind.Crate, 0, 0, 0), out _);

            Assert.AreEqual(PlacementError.Overlaps, layout.Validate(Part(StagePartKind.Crate, 2, 0, 0)));
            // A 1 m crate is 4 units wide, so one centred 4 units away only touches.
            Assert.AreEqual(PlacementError.None, layout.Validate(Part(StagePartKind.Crate, 4, 0, 0)));
        }

        [Test]
        public void PartsInTheAirNeedSomethingUnderThem()
        {
            var layout = NewLayout();
            Assert.AreEqual(PlacementError.NotSupported, layout.Validate(Part(StagePartKind.Crate, 0, 4, 0)));

            layout.TryPlace(Part(StagePartKind.Crate, 0, 0, 0), out _);
            Assert.AreEqual(PlacementError.None, layout.Validate(Part(StagePartKind.Crate, 0, 4, 0)));
        }

        [Test]
        public void LaddersCannotCarryAnything()
        {
            var layout = NewLayout();
            layout.TryPlace(Part(StagePartKind.Ladder, 0, 0, 0), out _);
            Assert.AreEqual(PlacementError.NotSupported, layout.Validate(Part(StagePartKind.Crate, 0, 8, 0)));
        }

        [Test]
        public void RopesHangUnderPlatforms()
        {
            var layout = NewLayout();
            Assert.AreEqual(PlacementError.NothingToHangFrom, layout.Validate(Part(StagePartKind.Rope, 0, 0, 0)));

            // Platform on four 2 m poles at its corners, then a 2 m rope hanging under its middle down to the floor.
            for (var i = 0; i < 4; i++)
            {
                var x = i % 2 == 0 ? -4 : 4;
                var z = i < 2 ? -4 : 4;
                Assert.AreEqual(PlacementError.None, layout.TryPlace(Part(StagePartKind.Pole, x, 0, z), out _));
            }

            Assert.AreEqual(PlacementError.None, layout.TryPlace(Part(StagePartKind.Platform, 0, 8, 0), out _));
            Assert.AreEqual(PlacementError.None, layout.Validate(Part(StagePartKind.Rope, 0, 0, 0)));
        }

        [Test]
        public void OutsideTheStageIsRefused()
        {
            var layout = NewLayout();
            Assert.AreEqual(PlacementError.OutOfBounds, layout.Validate(Part(StagePartKind.Platform, 30, 0, 0)));
            Assert.AreEqual(PlacementError.OutOfBounds, layout.Validate(Part(StagePartKind.Pole, 0, 46, 0)));
        }

        [Test]
        public void WrongLengthIsRefused()
        {
            var layout = NewLayout();
            Assert.AreEqual(PlacementError.InvalidLength, layout.Validate(Part(StagePartKind.Crate, 0, 0, 0, 0, 2)));
            Assert.AreEqual(PlacementError.InvalidLength, layout.Validate(Part(StagePartKind.Pole, 0, 0, 0, 0, 0)));
        }

        [Test]
        public void LengthStretchesTheRightAxis()
        {
            var pole = Part(StagePartKind.Pole, 0, 0, 0, 0, 3);
            Assert.AreEqual(new Vector3Int(1, 24, 1), pole.SizeUnits);
            var platform = Part(StagePartKind.Platform, 0, 0, 0, 0, 2);
            Assert.AreEqual(new Vector3Int(16, 1, 8), platform.SizeUnits);
        }

        [Test]
        public void QuarterTurnsSwapWidthAndDepth()
        {
            var platform = Part(StagePartKind.Platform, 0, 0, 0, 6, 2);
            var box = platform.Box;
            Assert.AreEqual(8 * 2, box.Max.x - box.Min.x);
            Assert.AreEqual(16 * 2, box.Max.z - box.Min.z);
        }

        [Test]
        public void RemovingASupportDropsEverythingAboveIt()
        {
            var layout = NewLayout();
            layout.TryPlace(Part(StagePartKind.Crate, 0, 0, 0), out var bottom);
            layout.TryPlace(Part(StagePartKind.Crate, 0, 4, 0), out var middle);
            layout.TryPlace(Part(StagePartKind.Crate, 0, 8, 0), out var top);
            layout.TryPlace(Part(StagePartKind.Crate, 8, 0, 0), out var other);

            var preview = layout.PreviewRemoval(bottom.Id);
            CollectionAssert.AreEqual(new[] { bottom.Id, middle.Id, top.Id }, preview);
            Assert.AreEqual(4, layout.Count, "Preview must not change the layout.");

            var removed = layout.RemoveWithCascade(bottom.Id);
            CollectionAssert.AreEqual(new[] { bottom.Id, middle.Id, top.Id }, removed);
            Assert.AreEqual(1, layout.Count);
            Assert.IsTrue(layout.TryGet(other.Id, out _));
        }

        [Test]
        public void APartWithTwoSupportsSurvivesLosingOne()
        {
            var layout = NewLayout();
            layout.TryPlace(Part(StagePartKind.Crate, -2, 0, 0), out var left);
            layout.TryPlace(Part(StagePartKind.Crate, 2, 0, 0), out _);
            layout.TryPlace(Part(StagePartKind.Platform, 0, 4, 0), out var platform);

            var removed = layout.RemoveWithCascade(left.Id);
            CollectionAssert.AreEqual(new[] { left.Id }, removed);
            Assert.IsTrue(layout.TryGet(platform.Id, out _));
        }

        [Test]
        public void ThePartLimitIsEnforced()
        {
            var layout = new StageLayout(new StageLimits(32, 48, 2));
            layout.TryPlace(Part(StagePartKind.Crate, 0, 0, 0), out _);
            layout.TryPlace(Part(StagePartKind.Crate, 8, 0, 0), out _);
            Assert.AreEqual(PlacementError.TooManyParts, layout.Validate(Part(StagePartKind.Crate, -8, 0, 0)));
        }

        [Test]
        public void ClientMirrorKeepsServerIds()
        {
            var layout = NewLayout();
            layout.Put(new StagePart(7, StagePartKind.Crate, Vector3Int.zero, 0, 1, 3));
            Assert.IsTrue(layout.TryGet(7, out var part));
            Assert.AreEqual(3, part.Color);
            layout.TryPlace(Part(StagePartKind.Crate, 8, 0, 0), out var next);
            Assert.AreEqual(8, next.Id);
        }
    }
}
