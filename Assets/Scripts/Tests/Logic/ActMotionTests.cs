using System;
using CircusGame.Night;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class ActMotionTests
    {
        static readonly MoveMotion[] k_All = (MoveMotion[])Enum.GetValues(typeof(MoveMotion));

        [Test]
        public void EveryMotionStartsAndEndsAtRestSoFreaksNeverPop()
        {
            foreach (var motion in k_All)
            {
                foreach (var p in new[] { 0f, 1f })
                {
                    var pose = ActMotion.Evaluate(motion, p, 1.234f);
                    Assert.That(Math.Abs(pose.Forward) + Math.Abs(pose.Right) + Math.Abs(pose.Up), Is.LessThan(0.02f), $"{motion} at {p}");
                    Assert.That(Math.Abs(pose.Pitch % 360f) + Math.Abs(pose.Roll), Is.LessThan(1f), $"{motion} at {p}");
                    Assert.That(Math.Abs(pose.Yaw % 360f), Is.LessThan(1f), $"{motion} at {p}");
                    Assert.That(pose.Stretch, Is.EqualTo(1f).Within(0.01f), $"{motion} at {p}");
                    Assert.That(pose.ArmLeft, Is.EqualTo(10f).Within(1f), $"{motion} at {p}");
                    Assert.That(pose.ArmRight, Is.EqualTo(10f).Within(1f), $"{motion} at {p}");
                }
            }
        }

        [Test]
        public void EveryMotionVisiblyMovesAndStaysInsideTheRing()
        {
            foreach (var motion in k_All)
            {
                var most = 0f;
                for (var i = 1; i < 40; i++)
                {
                    var pose = ActMotion.Evaluate(motion, i / 40f, i * 0.17f);
                    most = Math.Max(most, Math.Abs(pose.Forward) + Math.Abs(pose.Up) * 2f + Math.Abs(pose.Pitch) / 60f
                        + Math.Abs(pose.Yaw) / 90f + Math.Abs(pose.ArmLeft - 10f) / 60f + Math.Abs(pose.ArmRight - 10f) / 60f
                        + Math.Abs(pose.Stretch - 1f) * 3f);
                    Assert.That(Math.Sqrt(pose.Forward * pose.Forward + pose.Right * pose.Right), Is.LessThanOrEqualTo(3.01f), motion.ToString());
                }

                Assert.That(most, Is.GreaterThan(1f), $"{motion} barely moves");
            }
        }

        [Test]
        public void EveryFreakHasAMotionForEveryCard()
        {
            foreach (var definition in CrewDefinition.All)
            {
                foreach (var move in ShowMoves.For(definition.Id))
                {
                    Assert.That(Enum.IsDefined(typeof(MoveMotion), ActMotion.For(definition.Id, move.Id)));
                }
            }

            Assert.That(ActMotion.For(CrewId.Bear, "signature"), Is.EqualTo(MoveMotion.Cycle));
            Assert.That(ActMotion.For(CrewId.Stefan, "ladder"), Is.EqualTo(MoveMotion.Climb));
        }
    }
}
