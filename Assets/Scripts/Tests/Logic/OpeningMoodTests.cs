using CircusGame.Travel;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class OpeningMoodTests
    {
        [Test]
        public void WantedDuringArrivalOrHire()
        {
            Assert.IsTrue(OpeningMood.IsWanted(true, false));
            Assert.IsTrue(OpeningMood.IsWanted(false, true));
            Assert.IsFalse(OpeningMood.IsWanted(false, false));
        }

        [Test]
        public void StepFadesInAndOutAndClamps()
        {
            var level = OpeningMood.Step(0f, true, OpeningMood.FadeSeconds / 2f);
            Assert.AreEqual(0.5f, level, 0.001f);
            Assert.AreEqual(1f, OpeningMood.Step(level, true, 100f), 0.001f);
            Assert.AreEqual(0f, OpeningMood.Step(level, false, 100f), 0.001f);
        }
    }
}
