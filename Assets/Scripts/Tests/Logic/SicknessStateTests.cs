using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class SicknessStateTests
    {
        [Test]
        public void HealthyHasNoEffects()
        {
            var state = SicknessState.Healthy;

            Assert.IsTrue(state.IsHealthy);
            for (var i = 0; i < SicknessState.EffectCount; i++)
            {
                Assert.AreEqual(0, state.GetLevel((SicknessEffect)i));
            }
        }

        [Test]
        public void EffectsAreIndependent()
        {
            var state = SicknessState.Healthy
                .WithLevel(SicknessEffect.GreenFace, 7)
                .WithLevel(SicknessEffect.Diarrhea, 15)
                .WithLevel(SicknessEffect.CrookedFace, 3);

            Assert.AreEqual(7, state.GetLevel(SicknessEffect.GreenFace));
            Assert.AreEqual(15, state.GetLevel(SicknessEffect.Diarrhea));
            Assert.AreEqual(3, state.GetLevel(SicknessEffect.CrookedFace));
            Assert.AreEqual(0, state.GetLevel(SicknessEffect.Obesity));
            Assert.IsFalse(state.IsHealthy);
        }

        [Test]
        public void LevelsAreClamped()
        {
            var state = SicknessState.Healthy.WithLevel(SicknessEffect.Sweat, 40).WithLevel(SicknessEffect.RedNose, -2);

            Assert.AreEqual(SicknessState.MaxLevel, state.GetLevel(SicknessEffect.Sweat));
            Assert.AreEqual(0, state.GetLevel(SicknessEffect.RedNose));
        }

        [Test]
        public void StrengthRoundsToTheNearestLevel()
        {
            var state = SicknessState.Healthy.With(SicknessEffect.Obesity, 1f).With(SicknessEffect.Sweat, 0.5f);

            Assert.AreEqual(1f, state.Get(SicknessEffect.Obesity), 0.001f);
            Assert.AreEqual(0.5f, state.Get(SicknessEffect.Sweat), 1f / SicknessState.MaxLevel);
        }

        [Test]
        public void FromPackedDropsUnusedBits()
        {
            var state = SicknessState.FromPacked(ulong.MaxValue);

            Assert.AreEqual(SicknessState.MaxLevel, state.GetLevel(SicknessEffect.Diarrhea));
            Assert.AreEqual(state, SicknessState.FromPacked(state.Packed));
            Assert.AreEqual(0UL, state.Packed >> (SicknessState.EffectCount * 4 + 4));
        }
    }
}
