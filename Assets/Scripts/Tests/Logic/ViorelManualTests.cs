using CircusGame.Manual;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class ViorelManualTests
    {
        [Test]
        public void ManualHasAtMostFivePages()
        {
            Assert.That(ViorelManual.PageCount, Is.InRange(1, 5));
        }

        [Test]
        public void EveryPageHasAHeadingAndLines()
        {
            foreach (var page in ViorelManual.Pages)
            {
                Assert.IsFalse(string.IsNullOrEmpty(page.Heading));
                Assert.Greater(page.Lines.Length, 0);
            }
        }

        [Test]
        public void ManualCoversTheRules()
        {
            var doodles = new System.Collections.Generic.HashSet<ManualDoodle>();
            foreach (var page in ViorelManual.Pages)
            {
                doodles.Add(page.Doodle);
            }

            Assert.IsTrue(doodles.Contains(ManualDoodle.Debt));
            Assert.IsTrue(doodles.Contains(ManualDoodle.DayAndNight));
            Assert.IsTrue(doodles.Contains(ManualDoodle.Money));
            Assert.IsTrue(doodles.Contains(ManualDoodle.Hiring));
            Assert.IsTrue(doodles.Contains(ManualDoodle.DontGetCaught));
        }

        [Test]
        public void ClampKeepsThePageInsideTheBook()
        {
            Assert.AreEqual(0, ViorelManual.Clamp(-3));
            Assert.AreEqual(ViorelManual.PageCount - 1, ViorelManual.Clamp(99));
            Assert.AreEqual(2, ViorelManual.Clamp(2));
        }
    }
}
