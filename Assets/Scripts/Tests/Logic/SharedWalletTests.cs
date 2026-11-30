using System;
using System.Collections.Generic;
using CircusGame.Economy;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class SharedWalletTests
    {
        [Test]
        public void NewWalletIsEmpty()
        {
            var wallet = new SharedWallet();

            Assert.AreEqual(WalletBalance.Empty, wallet.Balance);
            Assert.AreEqual(0, wallet.Balance.Total);
        }

        [Test]
        public void KeepsDirtyAndCleanMoneyApart()
        {
            var wallet = new SharedWallet();

            wallet.AddDirty(300);
            wallet.AddClean(50);

            Assert.AreEqual(300, wallet.Dirty);
            Assert.AreEqual(50, wallet.Clean);
            Assert.AreEqual(350, wallet.Balance.Total);
        }

        [Test]
        public void SpendingTakesFromTheRightPot()
        {
            var wallet = new SharedWallet(new WalletBalance(100, 80));

            Assert.IsTrue(wallet.TrySpendClean(30));
            Assert.IsTrue(wallet.TrySpendDirty(100));

            Assert.AreEqual(new WalletBalance(0, 50), wallet.Balance);
        }

        [Test]
        public void CannotSpendMoreThanThePotHolds()
        {
            var wallet = new SharedWallet(new WalletBalance(500, 20));

            // Plenty of dirty money doesn't pay for something that needs clean money.
            Assert.IsFalse(wallet.TrySpendClean(21));
            Assert.IsFalse(wallet.TrySpendDirty(501));
            Assert.AreEqual(new WalletBalance(500, 20), wallet.Balance);
        }

        [Test]
        public void LaunderingMovesDirtyMoneyToClean()
        {
            var wallet = new SharedWallet(new WalletBalance(200, 10));

            Assert.IsTrue(wallet.TryLaunder(150));

            Assert.AreEqual(new WalletBalance(50, 160), wallet.Balance);
        }

        [Test]
        public void CannotLaunderMoreThanTheDirtyMoney()
        {
            var wallet = new SharedWallet(new WalletBalance(40, 0));

            Assert.IsFalse(wallet.TryLaunder(41));
            Assert.AreEqual(new WalletBalance(40, 0), wallet.Balance);
        }

        [Test]
        public void NegativeAmountsAreRejected()
        {
            var wallet = new SharedWallet(new WalletBalance(10, 10));

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.AddDirty(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.AddClean(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.TrySpendDirty(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.TrySpendClean(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.TryLaunder(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WalletBalance(-1, 0));
            Assert.AreEqual(new WalletBalance(10, 10), wallet.Balance);
        }

        [Test]
        public void ChangedFiresOncePerChangeWithTheNewBalance()
        {
            var wallet = new SharedWallet();
            var seen = new List<WalletBalance>();
            wallet.Changed += seen.Add;

            wallet.AddDirty(100);
            wallet.TryLaunder(60);
            wallet.TrySpendClean(10);

            CollectionAssert.AreEqual(
                new[] { new WalletBalance(100, 0), new WalletBalance(40, 60), new WalletBalance(40, 50) },
                seen);
        }

        [Test]
        public void ChangedDoesNotFireWhenNothingMoves()
        {
            var wallet = new SharedWallet(new WalletBalance(5, 5));
            var count = 0;
            wallet.Changed += _ => count++;

            wallet.AddDirty(0);
            wallet.TrySpendClean(0);
            wallet.TryLaunder(0);
            wallet.TrySpendClean(6);
            wallet.TryLaunder(6);

            Assert.AreEqual(0, count);
        }

        [Test]
        public void OverflowThrowsAndKeepsTheBalance()
        {
            var wallet = new SharedWallet(new WalletBalance(long.MaxValue, long.MaxValue));

            Assert.Throws<OverflowException>(() => wallet.AddDirty(1));
            Assert.Throws<OverflowException>(() => wallet.TryLaunder(1));
            Assert.AreEqual(new WalletBalance(long.MaxValue, long.MaxValue), wallet.Balance);
        }
    }
}
