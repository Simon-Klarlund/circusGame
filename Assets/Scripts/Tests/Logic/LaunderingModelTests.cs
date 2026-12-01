using CircusGame.Coupling;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class LaunderingModelTests
    {
        static readonly CouplingTuning s_Tuning = new CouplingTuning();

        [Test]
        public void CapIsTwiceTicketSalesAfterSuccess()
        {
            Assert.AreEqual(260, LaunderingModel.Cap(130, true));
        }

        [Test]
        public void CapEqualsTicketSalesAfterFailure()
        {
            Assert.AreEqual(130, LaunderingModel.Cap(130, false));
        }

        [Test]
        public void NeverMoreThanTheDirtyMoney()
        {
            Assert.AreEqual(75, LaunderingModel.MaxLaunder(260, 75));
            Assert.AreEqual(260, LaunderingModel.MaxLaunder(260, 1000));
            Assert.AreEqual(0, LaunderingModel.MaxLaunder(260, 0));
            Assert.AreEqual(50, LaunderingModel.Clamp(1000, 260, 50, s_Tuning));
        }

        [Test]
        public void NeverMoreThanTheCap()
        {
            Assert.AreEqual(260, LaunderingModel.Clamp(1000, 260, 5000, s_Tuning));
        }

        [Test]
        public void SliderMovesInStepsOfTenLei()
        {
            Assert.AreEqual(120, LaunderingModel.Snap(123, 260, s_Tuning));
            Assert.AreEqual(130, LaunderingModel.Snap(126, 260, s_Tuning));
            Assert.AreEqual(0, LaunderingModel.Snap(-40, 260, s_Tuning));
        }

        [Test]
        public void TopOfTheSliderIsTheExactMax()
        {
            // 75 lei dirty money: the slider can still reach all of it, not just 70.
            Assert.AreEqual(75, LaunderingModel.Snap(75, 75, s_Tuning));
            Assert.AreEqual(75, LaunderingModel.Snap(200, 75, s_Tuning));
            Assert.AreEqual(70, LaunderingModel.Snap(72, 75, s_Tuning));
        }
    }
}
