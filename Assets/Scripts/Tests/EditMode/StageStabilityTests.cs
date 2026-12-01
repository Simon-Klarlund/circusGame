using System.Collections.Generic;
using CircusGame.Stage;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    public class StageStabilityTests
    {
        static StagePart Part(StagePartKind kind, int x, int y, int z, int length = 1) =>
            new StagePart(0, kind, new Vector3Int(x, y, z), 0, length, 0);

        static StageLayout NewLayout() => new StageLayout(StageLimits.Default);

        static void Place(StageLayout layout, StagePart part)
        {
            Assert.AreEqual(PlacementError.None, layout.TryPlace(part, out _), $"Could not place {part.Kind}");
        }

        [Test]
        public void SeparatePilesAreSeparateStructures()
        {
            var layout = NewLayout();
            Place(layout, Part(StagePartKind.Crate, 0, 0, 0));
            Place(layout, Part(StagePartKind.Crate, 0, 4, 0));
            Place(layout, Part(StagePartKind.Crate, 12, 0, 0));

            var structures = StageStability.Analyze(layout, null);
            Assert.AreEqual(2, structures.Count);
            Assert.AreEqual(2, structures[0].PartIds.Count);
            Assert.AreEqual(2f, structures[0].HeightMeters, 0.001f);
        }

        [Test]
        public void LowStuffNeverTopples()
        {
            var layout = NewLayout();
            Place(layout, Part(StagePartKind.Platform, 0, 0, 0));
            var feetOnEdge = new List<Vector3> { new Vector3(0.95f, 0.25f, 0f) };

            var structure = StageStability.Analyze(layout, feetOnEdge)[0];
            Assert.AreEqual(1, structure.Riders);
            Assert.IsFalse(structure.WillTopple);
        }

        [Test]
        public void PlatformOnFourPolesHoldsAPlayerAtTheEdge()
        {
            var layout = NewLayout();
            foreach (var corner in new[] { new Vector2Int(-4, -4), new Vector2Int(4, -4), new Vector2Int(-4, 4), new Vector2Int(4, 4) })
            {
                Place(layout, Part(StagePartKind.Pole, corner.x, 0, corner.y));
            }

            Place(layout, Part(StagePartKind.Platform, 0, 8, 0));
            var feet = new List<Vector3> { new Vector3(0.9f, 2.25f, 0f) };

            var structures = StageStability.Analyze(layout, feet);
            Assert.AreEqual(1, structures.Count);
            Assert.AreEqual(1, structures[0].Riders);
            Assert.IsFalse(structures[0].WillTopple);
        }

        [Test]
        public void PlatformOnOnePoleTipsWhenSomeoneStandsAtTheEdge()
        {
            var layout = NewLayout();
            Place(layout, Part(StagePartKind.Pole, 0, 0, 0));
            Place(layout, Part(StagePartKind.Platform, 0, 8, 0));

            var empty = StageStability.Analyze(layout, null)[0];
            Assert.IsFalse(empty.WillTopple, "Balanced on its pole it stands, but sways.");
            Assert.Greater(empty.Sway, 0.5f);

            var feet = new List<Vector3> { new Vector3(0.9f, 2.25f, 0f) };
            var loaded = StageStability.Analyze(layout, feet)[0];
            Assert.IsTrue(loaded.WillTopple);
            Assert.Greater(loaded.LeanDirection.x, 0.9f, "It falls towards the player.");
        }

        [Test]
        public void FarTooTallTowersFallOnTheirOwn()
        {
            var layout = NewLayout();
            Place(layout, Part(StagePartKind.Pole, 0, 0, 0, 4)); // 8 m pole on a 0.25 m base
            Assert.IsTrue(StageStability.Analyze(layout, null)[0].WillTopple);

            var stack = NewLayout();
            for (var y = 0; y < 12; y += 4)
            {
                Place(stack, Part(StagePartKind.Crate, 0, y, 0)); // 3 m of crates on a 1 m base
            }

            var structure = StageStability.Analyze(stack, null)[0];
            Assert.IsFalse(structure.WillTopple);
            Assert.Greater(structure.Sway, 0f);
        }
    }
}
