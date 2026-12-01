using System;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Edge cases for the economy and truck rules: zero amounts, limits, overflow and failing effects.</summary>
    public class EconomyEdgeCaseTests
    {
        static PhoneShop CreateShop() => new PhoneShop(new ShopCatalog(new[]
        {
            new ShopItem("ladder", "Ladder", "Test", 100, ShopItemKind.Tool, 1),
        }));

        static NightItem Pack() => new NightItem(NightItemKind.Pack, Additive.None, 50, 10);

        [Test]
        public void ClientCheckSkipsEffectPredicatesButServerCheckKeepsThem()
        {
            var shop = CreateShop();
            var balance = new WalletBalance(0, 100);
            var items = new CrewItems();
            shop.SetEffect("ladder", () => false, () => true);

            Assert.AreEqual(PurchaseResult.Bought, shop.Check("ladder", balance, items, false));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.Check("ladder", balance, items, true));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.Check("ladder", balance, items));
        }

        [Test]
        public void ClientCheckStillRespectsMoneyLimitAndUnknownItems()
        {
            var shop = CreateShop();
            var items = new CrewItems();
            shop.SetEffect("ladder", () => false, () => true);

            Assert.AreEqual(PurchaseResult.NotEnoughCleanMoney, shop.Check("ladder", new WalletBalance(500, 99), items, false));
            Assert.AreEqual(PurchaseResult.UnknownItem, shop.Check("nope", new WalletBalance(0, 999), items, false));
            items.Add("ladder");
            Assert.AreEqual(PurchaseResult.LimitReached, shop.Check("ladder", new WalletBalance(0, 999), items, false));
        }

        [Test]
        public void MoneyIsRefundedAndExceptionRethrownIfEffectThrows()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(7, 100));
            var items = new CrewItems();
            shop.SetEffect("ladder", () => true, () => throw new InvalidOperationException("boom"));

            Assert.Throws<InvalidOperationException>(() => shop.TryBuy("ladder", wallet, items));

            Assert.AreEqual(new WalletBalance(7, 100), wallet.Balance);
            Assert.IsFalse(items.Owns("ladder"));
        }

        [Test]
        public void BuyingWithExactBalanceLeavesZero()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 100));

            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("ladder", wallet, new CrewItems()));

            Assert.AreEqual(0, wallet.Clean);
        }

        [Test]
        public void BuyingANullItemIdIsUnknownItem()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 100));

            Assert.AreEqual(PurchaseResult.UnknownItem, shop.TryBuy(null, wallet, new CrewItems()));
            Assert.AreEqual(100, wallet.Clean);
        }

        [Test]
        public void TotalSaturatesInsteadOfOverflowing()
        {
            Assert.AreEqual(long.MaxValue, new WalletBalance(long.MaxValue, long.MaxValue).Total);
            Assert.AreEqual(long.MaxValue, new WalletBalance(long.MaxValue, 1).Total);
            Assert.AreEqual(long.MaxValue, new WalletBalance(0, long.MaxValue).Total);
            Assert.AreEqual(30, new WalletBalance(10, 20).Total);
        }

        [Test]
        public void NegativeBalanceIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WalletBalance(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WalletBalance(0, -1));
        }

        [Test]
        public void ZeroAmountsDoNotRaiseChanged()
        {
            var wallet = new SharedWallet(new WalletBalance(5, 5));
            var changes = 0;
            wallet.Changed += _ => changes++;

            wallet.AddDirty(0);
            wallet.AddClean(0);
            Assert.IsTrue(wallet.TrySpendDirty(0));
            Assert.IsTrue(wallet.TrySpendClean(0));
            Assert.IsTrue(wallet.TryLaunder(0));

            Assert.AreEqual(0, changes);
            Assert.AreEqual(new WalletBalance(5, 5), wallet.Balance);
        }

        [Test]
        public void CanSpendIsFalseForNegativeAmounts()
        {
            var wallet = new SharedWallet(new WalletBalance(5, 5));

            Assert.IsFalse(wallet.CanSpendDirty(-1));
            Assert.IsFalse(wallet.CanSpendClean(-1));
            Assert.IsTrue(wallet.CanSpendDirty(5));
            Assert.IsFalse(wallet.CanSpendClean(6));
        }

        [Test]
        public void UsingAnUnknownItemFailsWithoutChanged()
        {
            var items = new CrewItems();
            var changes = 0;
            items.Changed += () => changes++;

            Assert.IsFalse(items.TryUse("ghost"));
            Assert.IsFalse(items.TryUse(null));

            Assert.AreEqual(0, changes);
        }

        [Test]
        public void ReleasingTheEmptyMarkerChangesNothing()
        {
            var seats = new TruckSeats(2);
            seats.TryTake(7, true, out _);

            Assert.IsFalse(seats.Release(TruckSeats.Empty, out var seat));

            Assert.AreEqual(-1, seat);
            Assert.AreEqual(7UL, seats[TruckSeats.DriverSeat]);
        }

        [Test]
        public void ShrinkingCapacitiesBelowTheCountKeepsThePacks()
        {
            var stash = new TruckStash(4, 6);
            for (var i = 0; i < 4; i++)
            {
                Assert.IsTrue(stash.TryAdd(Pack()));
            }

            stash.SetCapacities(2, 3);

            Assert.AreEqual(4, stash.Count);
            Assert.AreEqual(2, stash.Capacity);
            Assert.IsTrue(stash.IsFull);
            Assert.IsFalse(stash.TryAdd(Pack()));
        }

        [Test]
        public void LevelLookupIsClampedToTheTable()
        {
            var levels = new TruckLevels();

            Assert.AreEqual(1, levels.Get(-5).Level);
            Assert.AreEqual(1, levels.Get(0).Level);
            Assert.AreEqual(levels.MaxLevel, levels.Get(99).Level);
        }
    }
}
