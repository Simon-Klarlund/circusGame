using CircusGame.Economy;
using CircusGame.Progress;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The finale (#9, FN-1 to FN-6): win the finale show, then pay the last instalment.</summary>
    public class FinaleTests
    {
        static TobaccoDebt FinaleDebt()
        {
            var debt = new TobaccoDebt();
            FinaleRun.PrepareDebt(debt);
            return debt;
        }

        [Test]
        public void PrepareDebtLeavesOnlyTheLastInstalment()
        {
            var debt = FinaleDebt();

            Assert.AreEqual(BrailaEconomy.FirstDebtPaymentLei, debt.RemainingLei);
            Assert.IsFalse(debt.IsPaidOff);
        }

        [Test]
        public void TheBaronWantsAShowBeforeTheMoney()
        {
            var debt = FinaleDebt();
            var finale = new FinaleRun();
            var wallet = new SharedWallet(new WalletBalance(0, 5000));

            Assert.AreEqual(DebtPaymentResult.ShowFirst, finale.TryPayFinal(debt, wallet));
            Assert.AreEqual(5000, wallet.Clean);
            Assert.IsFalse(finale.IsOver);
        }

        [Test]
        public void AFailedShowCostsNothingButADay()
        {
            var finale = new FinaleRun();

            finale.RecordShow(false);
            finale.RecordShow(false);

            Assert.AreEqual(FinalePhase.WaitingForShow, finale.Phase);
            Assert.AreEqual(2, finale.ShowsFailed);
            StringAssert.Contains("2 mislykkede", FinaleTexts.Status(finale));

            finale.RecordShow(true);
            Assert.AreEqual(FinalePhase.ShowWon, finale.Phase);
            Assert.AreEqual(3, finale.ShowsPlayed);
            Assert.AreEqual(2, finale.ShowsFailed);
        }

        [Test]
        public void PayingAfterAWonShowEndsTheGame()
        {
            var debt = FinaleDebt();
            var finale = new FinaleRun();
            var wallet = new SharedWallet(new WalletBalance(300, 1000));
            var changes = 0;
            finale.Changed += () => changes++;

            finale.RecordShow(true);
            Assert.AreEqual(DebtPaymentResult.Paid, finale.TryPayFinal(debt, wallet));

            Assert.IsTrue(debt.IsPaidOff);
            Assert.IsTrue(finale.IsOver);
            Assert.AreEqual(1000 - BrailaEconomy.FirstDebtPaymentLei, wallet.Clean);
            Assert.AreEqual(300, wallet.Dirty);
            Assert.AreEqual(2, changes);
            Assert.AreEqual(DebtPaymentResult.NothingToPay, finale.TryPayFinal(debt, wallet));
        }

        [Test]
        public void DirtyMoneyDoesNotPayTheBaron()
        {
            var debt = FinaleDebt();
            var finale = new FinaleRun();
            var wallet = new SharedWallet(new WalletBalance(10000, 799));

            finale.RecordShow(true);

            Assert.AreEqual(DebtPaymentResult.NotEnoughCleanMoney, finale.TryPayFinal(debt, wallet));
            Assert.AreEqual(799, wallet.Clean);
            Assert.IsFalse(debt.IsPaidOff);
            Assert.AreEqual(FinalePhase.ShowWon, finale.Phase);
        }

        [Test]
        public void TheWholeRestIsTakenInOneGoOrNotAtAll()
        {
            var debt = new TobaccoDebt(3000, 800);
            var finale = new FinaleRun();
            finale.RecordShow(true);

            var poor = new SharedWallet(new WalletBalance(0, 2000));
            Assert.AreEqual(DebtPaymentResult.NotEnoughCleanMoney, finale.TryPayFinal(debt, poor));
            Assert.AreEqual(0, debt.PaidLei);
            Assert.AreEqual(2000, poor.Clean);

            var rich = new SharedWallet(new WalletBalance(0, 3500));
            Assert.AreEqual(DebtPaymentResult.Paid, finale.TryPayFinal(debt, rich));
            Assert.IsTrue(debt.IsPaidOff);
            Assert.AreEqual(500, rich.Clean);
        }

        [Test]
        public void ShowsAfterTheEndAreIgnored()
        {
            var debt = FinaleDebt();
            var finale = new FinaleRun();
            finale.RecordShow(true);
            finale.TryPayFinal(debt, new SharedWallet(new WalletBalance(0, 5000)));

            finale.RecordShow(false);

            Assert.AreEqual(1, finale.ShowsPlayed);
            Assert.AreEqual(FinalePhase.PaidOff, finale.Phase);
        }

        [Test]
        public void ClientsTakeOverTheHostState()
        {
            var finale = new FinaleRun();

            finale.SetState(FinalePhase.ShowWon, 3, 9);

            Assert.AreEqual(FinalePhase.ShowWon, finale.Phase);
            Assert.AreEqual(3, finale.ShowsPlayed);
            Assert.AreEqual(3, finale.ShowsFailed);

            finale.Reset();
            Assert.AreEqual(FinalePhase.WaitingForShow, finale.Phase);
            Assert.AreEqual(0, finale.ShowsPlayed);
        }

        [Test]
        public void EveryPhaseHasAStatusLineAndTheEpilogueIsWritten()
        {
            var finale = new FinaleRun();
            foreach (FinalePhase phase in System.Enum.GetValues(typeof(FinalePhase)))
            {
                finale.SetState(phase, 1, 0);
                Assert.IsNotEmpty(FinaleTexts.Status(finale));
            }

            Assert.IsNotEmpty(FinaleTexts.Epilogue);
            Assert.IsNotEmpty(TobaccoDebt.Describe(DebtPaymentResult.ShowFirst, 800));
        }
    }
}
