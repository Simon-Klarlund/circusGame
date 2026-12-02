using CircusGame.Economy;
using CircusGame.Progress;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The tobacco debt (#5), crew levels (#60) and the requirement for leaving Braila (#6, Q36).</summary>
    public class BrailaProgressTests
    {
        [Test]
        public void DebtStartsUnpaidWithTheFirstPaymentFromBrailaEconomy()
        {
            var debt = new TobaccoDebt();

            Assert.AreEqual(BrailaEconomy.TotalDebtLei, debt.TotalLei);
            Assert.AreEqual(BrailaEconomy.FirstDebtPaymentLei, debt.NextPaymentLei);
            Assert.IsFalse(debt.FirstPaymentMade);
            Assert.AreEqual(debt.TotalLei, debt.RemainingLei);
        }

        [Test]
        public void PayingTakesCleanMoneyOnly()
        {
            var debt = new TobaccoDebt();
            var wallet = new SharedWallet(new WalletBalance(5000, 799));

            Assert.AreEqual(DebtPaymentResult.NotEnoughCleanMoney, debt.TryPayInstallment(wallet));
            Assert.AreEqual(0, debt.PaidLei);
            Assert.AreEqual(799, wallet.Clean);

            wallet.AddClean(1);
            Assert.AreEqual(DebtPaymentResult.Paid, debt.TryPayInstallment(wallet));
            Assert.IsTrue(debt.FirstPaymentMade);
            Assert.AreEqual(0, wallet.Clean);
            Assert.AreEqual(5000, wallet.Dirty);
        }

        [Test]
        public void ShortfallSaysHowManyCleanLeiAreMissing()
        {
            var debt = new TobaccoDebt();

            Assert.AreEqual(debt.NextPaymentLei - 150, debt.ShortfallLei(150));
            Assert.AreEqual(0, debt.ShortfallLei(debt.NextPaymentLei));
            Assert.AreEqual(0, debt.ShortfallLei(debt.NextPaymentLei + 1000));
        }

        [Test]
        public void LastInstallmentIsWhatIsLeft()
        {
            var debt = new TobaccoDebt(1000, 800);
            var wallet = new SharedWallet(new WalletBalance(0, 5000));

            debt.TryPayInstallment(wallet);
            Assert.AreEqual(200, debt.NextPaymentLei);
            Assert.AreEqual(DebtPaymentResult.Paid, debt.TryPayInstallment(wallet));
            Assert.IsTrue(debt.IsPaidOff);
            Assert.AreEqual(4000, wallet.Clean);
            Assert.AreEqual(DebtPaymentResult.NothingToPay, debt.TryPayInstallment(wallet));
        }

        [Test]
        public void NullWalletIsNotAvailable()
        {
            Assert.AreEqual(DebtPaymentResult.NotAvailable, new TobaccoDebt().TryPayInstallment(null));
        }

        [Test]
        public void CrewLevelsFollowTheXpThresholds()
        {
            var crew = new CrewLevels();
            Assert.AreEqual(1, crew.Level);

            crew.AddXp(CrewLevels.LevelTwoAtXp - 1);
            Assert.AreEqual(1, crew.Level);
            Assert.AreEqual(1, crew.XpToNextLevel);

            crew.AddXp(1);
            Assert.AreEqual(2, crew.Level);
            Assert.IsFalse(crew.CanLeaveBraila);

            crew.AddXp(1000);
            Assert.AreEqual(CrewLevels.MaxLevel, crew.Level);
            Assert.IsTrue(crew.CanLeaveBraila);
            Assert.AreEqual(0, crew.XpToNextLevel);
        }

        [Test]
        public void SuccessfulShowsGiveMoreXpThanFailedOnes()
        {
            var crew = new CrewLevels();
            crew.AwardShow(false);
            var failed = crew.Xp;
            crew.SetXp(0);
            crew.AwardShow(true);

            Assert.Greater(crew.Xp, failed);
            Assert.Greater(failed, 0, "Failing is content: it still gives something.");
        }

        [Test]
        public void GoodCrewReachesLevelThreeBeforeTheMoneyIsReady()
        {
            // One show and one night a day.
            var day = DayReachingLevelThree(true);
            Assert.That(day, Is.InRange(3, BrailaEconomy.TargetDays - 1), $"day {day}");
        }

        [Test]
        public void StrugglingCrewReachesLevelThreeBeforeDayEight()
        {
            // ØK-6: a crew that fails can still leave around day 8, so crew level must not hold them back longer.
            var day = DayReachingLevelThree(false);
            Assert.That(day, Is.InRange(1, 8), $"day {day}");
        }

        [Test]
        public void LeaveRequirementChecksEachPartSeparately()
        {
            var none = LeaveTownRequirement.ForBraila(1, 1, false);
            Assert.IsFalse(none.AllMet);

            var truckOnly = LeaveTownRequirement.ForBraila(2, 1, false);
            Assert.IsTrue(truckOnly.TruckMet);
            Assert.IsFalse(truckOnly.CrewMet);
            Assert.IsFalse(truckOnly.PaymentMet);

            var crewAndPayment = LeaveTownRequirement.ForBraila(1, 3, true);
            Assert.IsFalse(crewAndPayment.TruckMet);
            Assert.IsTrue(crewAndPayment.CrewMet);
            Assert.IsTrue(crewAndPayment.PaymentMet);
            Assert.IsFalse(crewAndPayment.AllMet);

            Assert.IsTrue(LeaveTownRequirement.ForBraila(2, 3, true).AllMet);
        }

        [Test]
        public void LeaveRequirementLinesAreInEnglish()
        {
            var open = LeaveTownRequirement.ForBraila(1, 2, false);
            StringAssert.Contains("Truck", open.TruckLine);
            StringAssert.Contains("Crew", open.CrewLine);
            StringAssert.Contains("instalment", open.PaymentLine);
            StringAssert.Contains("n't", open.PaymentLine);

            var done = LeaveTownRequirement.ForBraila(2, 3, true);
            StringAssert.Contains("ready", done.TruckLine);
            StringAssert.Contains("ready", done.CrewLine);
            StringAssert.Contains("ready", done.PaymentLine);
        }

        static int DayReachingLevelThree(bool goodCrew)
        {
            var crew = new CrewLevels();
            for (var day = 1; day <= 20; day++)
            {
                crew.AwardShow(goodCrew);
                crew.AwardNight();
                if (crew.CanLeaveBraila)
                {
                    return day;
                }
            }

            return -1;
        }
    }
}
