using System;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class AudienceFaceTests
    {
        const float k_Open = 1.5f; // between two blinks

        [Test]
        public void SurpriseRaisesBrowsAndOpensEyesWhileBooingFrowns()
        {
            var calm = AudienceFace.For(CrowdMood.Murmur, null, k_Open);
            var gasp = AudienceFace.For(CrowdMood.Murmur, CrowdReaction.Gasp, k_Open);
            var boo = AudienceFace.For(CrowdMood.Murmur, CrowdReaction.Boo, k_Open);
            Assert.Greater(gasp.BrowRaise, calm.BrowRaise);
            Assert.AreEqual(0f, gasp.LidClose, "wide eyes");
            Assert.Greater(boo.BrowTilt, 5f, "angry brows");
            Assert.Less(boo.BrowRaise, calm.BrowRaise);
            Assert.Less(gasp.BrowTilt, 0f, "worried brows");
        }

        [Test]
        public void LaughingSquintsAndTheMoodSetsTheDefaultFace()
        {
            Assert.Greater(AudienceFace.For(CrowdMood.Murmur, CrowdReaction.Laugh, k_Open).LidClose, 0.4f);
            Assert.Greater(AudienceFace.For(CrowdMood.Hostile, null, k_Open).BrowTilt, 5f);
            Assert.Less(AudienceFace.For(CrowdMood.Ovation, null, k_Open).BrowTilt, 0f);
            foreach (CrowdMood mood in Enum.GetValues(typeof(CrowdMood)))
            {
                var face = AudienceFace.For(mood, null, k_Open);
                Assert.That(face.LidClose, Is.InRange(0f, 1f), mood.ToString());
                Assert.That(Math.Abs(face.BrowRaise), Is.LessThan(0.03f), mood.ToString());
            }
        }

        [Test]
        public void EveryFigureBlinksBrieflyOnItsOwnClock()
        {
            Assert.AreEqual(1f, AudienceFace.For(CrowdMood.Applause, CrowdReaction.Gasp, 0.05f).LidClose, "a blink closes even wide eyes");
            Assert.AreEqual(0f, AudienceFace.Blink(AudienceFace.BlinkEvery * 0.5f));
            Assert.AreEqual(1f, AudienceFace.Blink(AudienceFace.BlinkEvery * 3f + 0.01f), "repeats");
            Assert.AreEqual(1f, AudienceFace.Blink(-AudienceFace.BlinkEvery + 0.01f), "negative phases wrap");
            Assert.AreEqual(AudienceFace.Blink(1.2f), AudienceFace.Blink(1.2f));
        }
    }
}
