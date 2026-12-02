using System.Linq;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class ActDefinitionTests
    {
        static BeatType[] Types(bool ladder, bool cigarettes) => ActDefinition.Build(ladder, cigarettes).Select(b => b.Type).ToArray();

        [Test]
        public void FullActInOrder()
        {
            CollectionAssert.AreEqual(new[]
            {
                BeatType.PlaceLadder, BeatType.ClimbLadder, BeatType.FreeAct, BeatType.SmokeRing,
                BeatType.Jump, BeatType.Bow,
            }, Types(true, true));
        }

        [Test]
        public void NoCigarettesSkipsTheSmokeRing()
        {
            CollectionAssert.DoesNotContain(Types(true, false), BeatType.SmokeRing);
            Assert.AreEqual(5, Types(true, false).Length);
        }

        [Test]
        public void NoLadderIsTheShortVersion()
        {
            CollectionAssert.AreEqual(new[] { BeatType.BeardLift, BeatType.FreeAct, BeatType.Bow }, Types(false, false));
            CollectionAssert.AreEqual(new[] { BeatType.BeardLift, BeatType.FreeAct, BeatType.SmokeRing, BeatType.Bow }, Types(false, true));
        }

        [Test]
        public void EveryBeatHasHelperTextAndTime()
        {
            foreach (var beat in ActDefinition.Build(true, true).Concat(ActDefinition.Build(false, true)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(beat.HelperText), beat.Type.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(beat.StefanLine), beat.Type.ToString());
                Assert.Greater(beat.DurationSeconds, beat.CymbalAtSeconds, beat.Type.ToString());
            }
        }

        [Test]
        public void BeatsCountTheirOwnTricks()
        {
            var beats = ActDefinition.Build(true, true);
            Assert.IsTrue(beats.First(b => b.Type == BeatType.Jump).Counts(TrickType.Flip));
            Assert.IsFalse(beats.First(b => b.Type == BeatType.ClimbLadder).Counts(TrickType.Flip));
            Assert.IsTrue(beats.First(b => b.Type == BeatType.Jump).Counts(TrickType.SmokeDive));
            Assert.IsTrue(beats.First(b => b.Type == BeatType.SmokeRing).Counts(TrickType.SmokeDive));
            Assert.IsTrue(beats.First(b => b.Type == BeatType.FreeAct).Counts(TrickType.Pose));
        }
    }
}
