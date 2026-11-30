using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class SicknessVfxTuningTests
    {
        [Test]
        public void HealthyMeansNoParticles()
        {
            Assert.AreEqual(0, SicknessVfxTuning.CoughPuffCount(0f));
            Assert.AreEqual(0, SicknessVfxTuning.FartPuffCount(0f));
            Assert.AreEqual(0f, SicknessVfxTuning.BloodDripRate(0f));
            Assert.AreEqual(0f, SicknessVfxTuning.SweatFlyRate(0f));
            Assert.AreEqual(0f, SicknessVfxTuning.StinkRate(0f));
        }

        [Test]
        public void StrongerSicknessMeansMoreParticles()
        {
            Assert.Less(SicknessVfxTuning.CoughPuffCount(0.2f), SicknessVfxTuning.CoughPuffCount(1f));
            Assert.Less(SicknessVfxTuning.CoughPuffSize(0.2f), SicknessVfxTuning.CoughPuffSize(1f));
            Assert.Less(SicknessVfxTuning.FartPuffCount(0.2f), SicknessVfxTuning.FartPuffCount(1f));
            Assert.Less(SicknessVfxTuning.BloodDripRate(0.2f), SicknessVfxTuning.BloodDripRate(1f));
            Assert.Less(SicknessVfxTuning.SweatFlyRate(0.2f), SicknessVfxTuning.SweatFlyRate(1f));
        }

        [Test]
        public void WeakestCoughStillShowsAPuff()
        {
            Assert.AreEqual(4, SicknessVfxTuning.CoughPuffCount(0.01f));
            Assert.AreEqual(5, SicknessVfxTuning.CoughPuffCount(1f / 15f));
            Assert.AreEqual(14, SicknessVfxTuning.CoughPuffCount(1f));
        }

        [Test]
        public void StrengthIsClamped()
        {
            Assert.AreEqual(SicknessVfxTuning.CoughPuffCount(1f), SicknessVfxTuning.CoughPuffCount(5f));
            Assert.AreEqual(0f, SicknessVfxTuning.BloodDripRate(-1f));
            Assert.AreEqual(8f, SicknessVfxTuning.BloodDripRate(2f), 0.001f);
        }

        [Test]
        public void StinkOnlyAtHighGreenFace()
        {
            Assert.AreEqual(0f, SicknessVfxTuning.StinkRate(0.49f));
            Assert.AreEqual(1.5f, SicknessVfxTuning.StinkRate(SicknessVfxTuning.StinkThreshold), 0.001f);
            Assert.AreEqual(6f, SicknessVfxTuning.StinkRate(1f), 0.001f);
        }

        [Test]
        public void SplatStaysOpaqueThenFades()
        {
            Assert.AreEqual(1f, SicknessVfxTuning.SplatAlpha(0f));
            Assert.AreEqual(1f, SicknessVfxTuning.SplatAlpha(SicknessVfxTuning.SplatLifetime - SicknessVfxTuning.SplatFadeTime));
            Assert.AreEqual(0.5f, SicknessVfxTuning.SplatAlpha(SicknessVfxTuning.SplatLifetime - SicknessVfxTuning.SplatFadeTime * 0.5f), 0.001f);
            Assert.AreEqual(0f, SicknessVfxTuning.SplatAlpha(SicknessVfxTuning.SplatLifetime));
            Assert.AreEqual(0f, SicknessVfxTuning.SplatAlpha(100f));
        }

        [Test]
        public void FadeWithoutFadeTimePopsAtTheEnd()
        {
            Assert.AreEqual(1f, SicknessVfxTuning.FadeAlpha(0.9f, 1f, 0f));
            Assert.AreEqual(0f, SicknessVfxTuning.FadeAlpha(1f, 1f, 0f));
        }
    }
}
