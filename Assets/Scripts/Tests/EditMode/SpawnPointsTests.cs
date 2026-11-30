using CircusGame.Player;
using NUnit.Framework;
using UnityEngine;

namespace CircusGame.Tests
{
    public class SpawnPointsTests
    {
        const float k_Tolerance = 1e-4f;

        [Test]
        public void HostSpawnsSouthOfCentreFacingNorth()
        {
            var center = new Vector3(0f, 0f, -6f);
            var position = SpawnPoints.GetPosition(0, 4, center, 3f);
            var forward = SpawnPoints.GetRotation(0, 4) * Vector3.forward;

            AssertClose(new Vector3(0f, 0f, -9f), position);
            AssertClose(Vector3.forward, forward);
        }

        [Test]
        public void EverySlotIsOnTheCircleAndFacesTheCentre()
        {
            var center = new Vector3(2f, 0.05f, -6f);
            for (var slot = 0; slot < 4; slot++)
            {
                var position = SpawnPoints.GetPosition(slot, 4, center, 3f);
                var forward = SpawnPoints.GetRotation(slot, 4) * Vector3.forward;

                Assert.AreEqual(3f, Vector3.Distance(position, center), k_Tolerance);
                Assert.AreEqual(center.y, position.y, k_Tolerance);
                AssertClose((center - position).normalized, forward);
            }
        }

        [Test]
        public void SlotsDoNotOverlap()
        {
            for (var a = 0; a < 4; a++)
            {
                for (var b = a + 1; b < 4; b++)
                {
                    var distance = Vector3.Distance(
                        SpawnPoints.GetPosition(a, 4, Vector3.zero),
                        SpawnPoints.GetPosition(b, 4, Vector3.zero));
                    Assert.Greater(distance, 1f, $"Slot {a} and {b} are too close.");
                }
            }
        }

        [Test]
        public void SlotsWrapAround()
        {
            AssertClose(SpawnPoints.GetPosition(1, 4, Vector3.zero), SpawnPoints.GetPosition(5, 4, Vector3.zero));
            AssertClose(SpawnPoints.GetPosition(3, 4, Vector3.zero), SpawnPoints.GetPosition(-1, 4, Vector3.zero));
        }

        static void AssertClose(Vector3 expected, Vector3 actual)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(k_Tolerance), $"Expected {expected}, got {actual}");
        }
    }
}
