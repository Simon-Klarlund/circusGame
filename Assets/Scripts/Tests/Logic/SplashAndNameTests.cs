using CircusGame.UI;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class SplashAndNameTests
    {
        [Test]
        public void FullSplash_StartsBlackAndEndsUncovered()
        {
            var splash = new SplashTimeline(true);
            Assert.AreEqual(1f, splash.Cover(0f));
            Assert.AreEqual(0f, splash.Flame(0f));
            Assert.AreEqual(0f, splash.Title(0f));
            Assert.IsFalse(splash.IsDone(splash.FadeOutAt));
            Assert.IsTrue(splash.IsDone(splash.TotalSeconds));
            Assert.AreEqual(0f, splash.Cover(splash.TotalSeconds), 1e-5f);
        }

        [Test]
        public void FullSplash_LightsTheCigaretteAfterTheStrike()
        {
            var splash = new SplashTimeline(true);
            Assert.Greater(splash.Flame(SplashTimeline.StrikeAt + 0.2f), 0.5f);
            Assert.AreEqual(0f, splash.Ember(SplashTimeline.LightAt - 0.01f));
            Assert.Greater(splash.Ember(SplashTimeline.LightAt + 0.4f), 0.8f);
            Assert.AreEqual(1f, splash.Title(SplashTimeline.TitleFullAt), 1e-5f);
            Assert.AreEqual(0f, splash.Flame(SplashTimeline.LightAt + 1f), 1e-5f);
        }

        [Test]
        public void Skip_JumpsToTheFadeButNeverBack()
        {
            var splash = new SplashTimeline(true);
            Assert.AreEqual(splash.FadeOutAt, splash.Skip(0.5f));
            Assert.AreEqual(3.2f, splash.Skip(3.2f));
        }

        [Test]
        public void ShortSplash_IsOnlyAFadeFromBlack()
        {
            var splash = new SplashTimeline(false);
            Assert.AreEqual(SplashTimeline.ShortFadeOutSeconds, splash.TotalSeconds, 1e-5f);
            Assert.AreEqual(1f, splash.Cover(0f));
            Assert.AreEqual(0f, splash.Content(0f));
            Assert.AreEqual(0f, splash.Title(1f));
            Assert.Less(splash.Cover(0.4f), 0.5f);
        }

        [TestCase("  Peter  ", "Peter")]
        [TestCase("Big   Stefan", "Big Stefan")]
        [TestCase("<b>Boss</b>", "bBoss/b")]
        [TestCase("abcdefghijklmnopqrstuvwxyz", "abcdefghijklmnop")]
        [TestCase("Line\nBreak", "LineBreak")]
        [TestCase("", "")]
        [TestCase(null, "")]
        [TestCase("   ", "")]
        public void Clean_TidiesNames(string input, string expected)
        {
            Assert.AreEqual(expected, PlayerNameRules.Clean(input));
        }

        [Test]
        public void Clean_NeverExceedsMaxLength()
        {
            Assert.LessOrEqual(PlayerNameRules.Clean(new string('x', 100)).Length, PlayerNameRules.MaxLength);
            Assert.IsFalse(PlayerNameRules.IsUsable(" \t "));
            Assert.IsTrue(PlayerNameRules.IsUsable("Ion"));
        }
    }
}
