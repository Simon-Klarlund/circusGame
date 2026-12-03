using System;
using System.Collections.Generic;
using CircusGame.Economy;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class PhoneShopTests
    {
        static PhoneShop CreateShop() => new PhoneShop(new ShopCatalog(new[]
        {
            new ShopItem("ladder", "Ladder", "Test", 100, ShopItemKind.Tool, 1),
            new ShopItem("bench", "Bench", "Test", 50, ShopItemKind.Upgrade, 2),
            new ShopItem("chicken", "Gummikylling", "Test", 10, ShopItemKind.Consumable, 0),
        }));

        [Test]
        public void TheRentMoneyIsReservedUntilItIsPaid()
        {
            var shop = CreateShop();
            long reserved = 150;
            shop.ReservedClean = () => reserved;
            var wallet = new SharedWallet(new WalletBalance(0, 150));
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.RentReserved, shop.TryBuy("chicken", wallet, items));
            Assert.AreEqual(new WalletBalance(0, 150), wallet.Balance);

            wallet.AddClean(10);
            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("chicken", wallet, items));

            reserved = 0;
            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("ladder", wallet, items));
        }

        [Test]
        public void BuyingPaysWithCleanMoneyAndGivesTheCrewTheItem()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 150));
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("ladder", wallet, items));

            Assert.AreEqual(new WalletBalance(0, 50), wallet.Balance);
            Assert.IsTrue(items.Owns("ladder"));
        }

        [Test]
        public void DirtyMoneyDoesNotPay()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(10000, 99));
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.NotEnoughCleanMoney, shop.TryBuy("ladder", wallet, items));

            Assert.AreEqual(new WalletBalance(10000, 99), wallet.Balance);
            Assert.IsFalse(items.Owns("ladder"));
        }

        [Test]
        public void ItemsWithALimitOfOneCanOnlyBeBoughtOnce()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 1000));
            var items = new CrewItems();

            shop.TryBuy("ladder", wallet, items);

            Assert.AreEqual(PurchaseResult.LimitReached, shop.TryBuy("ladder", wallet, items));
            Assert.AreEqual(900, wallet.Clean);
            Assert.AreEqual(1, items.Count("ladder"));
        }

        [Test]
        public void ItemsStopAtTheirLimit()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 1000));
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("bench", wallet, items));
            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("bench", wallet, items));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.TryBuy("bench", wallet, items));

            Assert.AreEqual(2, items.Count("bench"));
            Assert.AreEqual(900, wallet.Clean);
        }

        [Test]
        public void BrailaShopHasTheSixItemsFromM4_3TruckLevelTwoAndThreeHires()
        {
            var catalog = ShopCatalog.CreateBraila();

            Assert.AreEqual(38, catalog.Items.Count);
            Assert.IsTrue(catalog.TryGet(ShopCatalog.TruckLevelTwoId, out var truck));
            Assert.AreEqual(ShopItemKind.Upgrade, truck.Kind);
            Assert.AreEqual(1, truck.MaxCount);
            Assert.IsTrue(catalog.TryGet(ShopCatalog.ExtraBenchId, out var bench));
            Assert.AreEqual(2, bench.MaxCount);
            Assert.IsTrue(catalog.TryGet(ShopCatalog.CrewCoffeeId, out var coffee));
            Assert.AreEqual(ShopItemKind.Consumable, coffee.Kind);
            Assert.IsFalse(coffee.HasLimit);
        }

        [Test]
        public void EffectRunsAfterPaying()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 100));
            var items = new CrewItems();
            var applied = 0;
            shop.SetEffect("ladder", () => true, () => { applied++; return true; });

            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("ladder", wallet, items));

            Assert.AreEqual(1, applied);
            Assert.AreEqual(0, wallet.Clean);
            Assert.IsTrue(items.Owns("ladder"));
        }

        [Test]
        public void ItemIsNotForSaleWhenItsEffectCannotApply()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 100));
            var items = new CrewItems();
            shop.SetEffect("ladder", () => false, () => true);

            Assert.AreEqual(PurchaseResult.LimitReached, shop.Check("ladder", wallet.Balance, items));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.TryBuy("ladder", wallet, items));
            Assert.AreEqual(100, wallet.Clean);
        }

        [Test]
        public void FailedEffectRefundsTheMoney()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 100));
            var items = new CrewItems();
            shop.SetEffect("ladder", () => true, () => false);

            Assert.AreEqual(PurchaseResult.LimitReached, shop.TryBuy("ladder", wallet, items));

            Assert.AreEqual(100, wallet.Clean);
            Assert.IsFalse(items.Owns("ladder"));
        }

        [Test]
        public void ConsumablesStack()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 30));
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("chicken", wallet, items));
            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy("chicken", wallet, items));

            Assert.AreEqual(2, items.Count("chicken"));
            Assert.AreEqual(10, wallet.Clean);
        }

        [Test]
        public void UnknownItemsChangeNothing()
        {
            var shop = CreateShop();
            var wallet = new SharedWallet(new WalletBalance(0, 1000));
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.UnknownItem, shop.TryBuy("snus", wallet, items));
            Assert.AreEqual(PurchaseResult.UnknownItem, shop.TryBuy(null, wallet, items));
            Assert.AreEqual(1000, wallet.Clean);
            Assert.AreEqual(0, items.Counts.Count);
        }

        [Test]
        public void CheckMatchesTryBuyWithoutChangingAnything()
        {
            var shop = CreateShop();
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.Bought, shop.Check("ladder", new WalletBalance(0, 100), items));
            Assert.AreEqual(PurchaseResult.NotEnoughCleanMoney, shop.Check("ladder", new WalletBalance(500, 0), items));
            Assert.AreEqual(0, items.Counts.Count);
        }

        [Test]
        public void BrailaCatalogIsValid()
        {
            var catalog = ShopCatalog.CreateBraila();

            Assert.Greater(catalog.Items.Count, 0);
            foreach (var item in catalog.Items)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.Name), item.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.Description), item.Id);
                Assert.Greater(item.Price, 0, item.Id);
                Assert.IsTrue(catalog.TryGet(item.Id, out var found));
                Assert.AreSame(item, found);
            }
        }

        [Test]
        public void CatalogRejectsDuplicateIds()
        {
            Assert.Throws<ArgumentException>(() => new ShopCatalog(new[]
            {
                new ShopItem("a", "A", "A", 1, ShopItemKind.Tool, 1),
                new ShopItem("a", "B", "B", 2, ShopItemKind.Tool, 1),
            }));
        }

        [Test]
        public void CrewItemsCanBeUsedUpAndReplaced()
        {
            var items = new CrewItems();
            items.Add("chicken", 2);

            Assert.IsTrue(items.TryUse("chicken"));
            Assert.IsTrue(items.TryUse("chicken"));
            Assert.IsFalse(items.TryUse("chicken"));
            Assert.IsFalse(items.Owns("chicken"));

            items.ReplaceAll(new[]
            {
                new KeyValuePair<string, int>("ladder", 1),
                new KeyValuePair<string, int>("broken", 0),
            });

            Assert.IsTrue(items.Owns("ladder"));
            Assert.IsFalse(items.Owns("broken"));
            Assert.AreEqual(1, items.Counts.Count);
        }
    }
}
