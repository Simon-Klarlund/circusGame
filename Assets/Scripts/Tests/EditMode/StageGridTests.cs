using CircusGame.Stage;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    public class StageGridTests
    {
        [Test]
        public void SnapsToTheChosenGrid()
        {
            Assert.AreEqual(4, StageGrid.SnapUnits(1.3f, 4));
            Assert.AreEqual(6, StageGrid.SnapUnits(1.3f, 2));
            Assert.AreEqual(5, StageGrid.SnapUnits(1.3f, 1));
            Assert.AreEqual(-8, StageGrid.SnapUnits(-2.2f, 4));
        }

        [Test]
        public void BottomNeverGoesBelowTheFloor()
        {
            Assert.AreEqual(new Vector3Int(4, 0, -4), StageGrid.SnapBottom(new Vector3(0.9f, -0.3f, -1.1f), 4));
            Assert.AreEqual(9, StageGrid.SnapBottom(new Vector3(0f, 2.24f, 0f), 4).y);
        }

        [Test]
        public void RotationWrapsAround()
        {
            Assert.AreEqual(0, StageGrid.NormalizeRotation(24));
            Assert.AreEqual(23, StageGrid.NormalizeRotation(-1));
        }

        [Test]
        public void DiagonalFootprintIsTheBoundingBox()
        {
            Assert.AreEqual(new Vector2Int(8, 2), StageGrid.RotatedFootprint(8, 2, 0));
            Assert.AreEqual(new Vector2Int(2, 8), StageGrid.RotatedFootprint(8, 2, 6));
            // 45 degrees: 8 * 0.707 + 2 * 0.707 = 7.07, rounded up.
            Assert.AreEqual(new Vector2Int(8, 8), StageGrid.RotatedFootprint(8, 2, 3));
        }
    }
}
