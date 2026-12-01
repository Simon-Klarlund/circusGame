using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class NightItemTests
    {
        [Test]
        public void NoneOrZeroCountIsEmpty()
        {
            Assert.IsTrue(new NightItem(NightItemKind.None, Additive.Cherry, 50).IsEmpty);
            Assert.IsTrue(new NightItem(NightItemKind.Blend, Additive.Cherry, 50, 0).IsEmpty);
            Assert.AreEqual(NightItem.Empty, new NightItem(NightItemKind.Pack, Additive.None, 10, -3));
        }

        [Test]
        public void QualityAndCountAreClamped()
        {
            var item = new NightItem(NightItemKind.Cigarette, Additive.Chili, 140, 999);

            Assert.AreEqual(NightItem.MaxQuality, item.Quality);
            Assert.AreEqual(NightItem.MaxCount, item.Count);
            Assert.AreEqual(0, new NightItem(NightItemKind.Cigarette, Additive.Chili, -5).Quality);
        }

        [Test]
        public void WithCountKeepsTheRest()
        {
            var blend = new NightItem(NightItemKind.Blend, Additive.WizardDust, 72, 10);
            var used = blend.WithCount(9);

            Assert.AreEqual(9, used.Count);
            Assert.AreEqual(Additive.WizardDust, used.Additive);
            Assert.AreEqual(72, used.Quality);
            Assert.IsTrue(blend.WithCount(0).IsEmpty);
        }

        [Test]
        public void DisplayNamesAreEnglish()
        {
            Assert.AreEqual("Dried tobacco", new NightItem(NightItemKind.DriedTobacco).DisplayName);
            Assert.AreEqual("Cigarette (cherry, quality 74)",
                new NightItem(NightItemKind.Cigarette, Additive.Cherry, 74).DisplayName);
            Assert.AreEqual("Blend (plain tobacco, 10 portions)",
                new NightItem(NightItemKind.Blend, Additive.None, 60, 10).DisplayName);
        }
    }
}
