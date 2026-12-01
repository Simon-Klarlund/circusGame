using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class BlendCalculatorTests
    {
        [Test]
        public void PureTobaccoKeepsTheTobaccoQuality()
        {
            Assert.AreEqual(60, BlendCalculator.Quality(60, Additive.None, 0));
            Assert.AreEqual(60, BlendCalculator.Quality(60, Additive.Cherry, 0));
            Assert.IsFalse(BlendCalculator.IsBadBatch(Additive.None, 6));
        }

        [TestCase(Additive.Cherry)]
        [TestCase(Additive.Chili)]
        [TestCase(Additive.WizardDust)]
        public void TheSweetSpotGivesTheBestBlend(Additive additive)
        {
            var sweet = BlendCalculator.SweetSpot(additive);
            var best = BlendCalculator.Quality(60, additive, sweet);

            Assert.AreEqual(60 + BlendCalculator.SweetSpotBonus, best);
            for (var scoops = 1; scoops <= BlendCalculator.MaxScoops; scoops++)
            {
                Assert.LessOrEqual(BlendCalculator.Quality(60, additive, scoops), best, $"{scoops} scoops");
            }
        }

        [Test]
        public void OneOffIsStillBetterThanPureTwoOffIsWorse()
        {
            // Cherry's sweet spot is 3.
            Assert.AreEqual(70, BlendCalculator.Quality(60, Additive.Cherry, 2));
            Assert.AreEqual(70, BlendCalculator.Quality(60, Additive.Cherry, 4));
            Assert.AreEqual(50, BlendCalculator.Quality(60, Additive.Cherry, 1));
            Assert.AreEqual(50, BlendCalculator.Quality(60, Additive.Cherry, 5));
        }

        [Test]
        public void FarTooMuchIsABadBatch()
        {
            // Wizard dust's sweet spot is 1, so 4 scoops ruins it.
            Assert.IsFalse(BlendCalculator.IsBadBatch(Additive.WizardDust, 3));
            Assert.IsTrue(BlendCalculator.IsBadBatch(Additive.WizardDust, 4));
            Assert.AreEqual(BlendCalculator.BadBatchQuality, BlendCalculator.Quality(90, Additive.WizardDust, 4));
        }

        [Test]
        public void QualityStaysBetweenZeroAndHundred()
        {
            Assert.AreEqual(100, BlendCalculator.Quality(95, Additive.Chili, 2));
            Assert.AreEqual(0, BlendCalculator.Quality(5, Additive.Chili, 4));
        }

        [Test]
        public void MixGivesAPackWorthOfBlend()
        {
            var tobacco = new NightItem(NightItemKind.DriedTobacco, Additive.None, 60);
            var blend = BlendCalculator.Mix(tobacco, Additive.Chili, 2);

            Assert.AreEqual(NightItemKind.Blend, blend.Kind);
            Assert.AreEqual(Additive.Chili, blend.Additive);
            Assert.AreEqual(90, blend.Quality);
            Assert.AreEqual(BlendCalculator.PortionsPerBlend, blend.Count);

            Assert.IsTrue(BlendCalculator.Mix(blend, Additive.Chili, 2).IsEmpty, "only dried tobacco can be blended");
        }

        [Test]
        public void SmokeHintsGuideTowardsTheSweetSpot()
        {
            Assert.AreEqual("The smoke is thin: add more", BlendCalculator.SmokeHint(Additive.Cherry, 1));
            Assert.AreEqual("The smoke sparkles: just right", BlendCalculator.SmokeHint(Additive.Cherry, 3));
            Assert.AreEqual("The smoke is thick: too much", BlendCalculator.SmokeHint(Additive.Cherry, 4));
            Assert.AreEqual("The smoke is black and stinks", BlendCalculator.SmokeHint(Additive.Cherry, 6));
        }
    }
}
