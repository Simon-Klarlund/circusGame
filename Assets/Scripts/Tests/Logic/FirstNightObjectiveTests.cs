using CircusGame.Progress;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class FirstNightObjectiveTests
    {
        [Test]
        public void PointsToTheCaravanAfterTheFirstShowAndAtNight()
        {
            Assert.IsNull(FirstNightObjective.For(1, false, false, false));
            Assert.AreEqual(FirstNightObjective.AfterShow, FirstNightObjective.For(1, false, true, false));
            Assert.AreEqual(FirstNightObjective.AtNight, FirstNightObjective.For(1, false, true, true));
        }

        [Test]
        public void StaysQuietOnLaterDaysAndDuringOtherGuidedSteps()
        {
            Assert.IsNull(FirstNightObjective.For(2, false, true, true));
            Assert.IsNull(FirstNightObjective.For(1, true, true, true));
        }
    }
}
