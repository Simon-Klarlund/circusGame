using CircusGame.Economy;
using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class TruckStyleTests
    {
        [Test]
        public void NoItemsGiveThePlainTruck()
        {
            Assert.AreEqual(TruckStyle.Default, TruckStyle.Resolve(new CrewItems()));
            Assert.AreEqual(TruckStyle.Default, TruckStyle.Resolve(null));
        }

        [Test]
        public void OwnedCosmeticsShowUp()
        {
            var items = new CrewItems();
            items.Add(ShopCatalog.TruckSignId);
            items.Add(ShopCatalog.TruckLightsId);
            items.Add(ShopCatalog.TruckHornId);
            items.Add(ShopCatalog.PaintGreenId);

            var style = TruckStyle.Resolve(items);

            Assert.AreEqual(TruckPaint.Green, style.Paint);
            Assert.IsTrue(style.HasSign);
            Assert.IsTrue(style.HasLights);
            Assert.IsTrue(style.HasCircusHorn);
        }

        [Test]
        public void LastPaintOnTheListWins()
        {
            var items = new CrewItems();
            items.Add(ShopCatalog.PaintYellowId);
            items.Add(ShopCatalog.PaintBlueId);

            Assert.AreEqual(TruckPaint.Yellow, TruckStyle.Resolve(items).Paint);
        }

        [Test]
        public void CosmeticsAreInTheShopAndBoughtWithCleanMoney()
        {
            var shop = new PhoneShop(ShopCatalog.CreateBraila());
            var wallet = new SharedWallet();
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.NotEnoughCleanMoney, shop.TryBuy(ShopCatalog.TruckSignId, wallet, items));
            wallet.AddClean(TruckStyleTuning.SignPrice);
            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy(ShopCatalog.TruckSignId, wallet, items));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.TryBuy(ShopCatalog.TruckSignId, wallet, items));
            Assert.IsTrue(TruckStyle.Resolve(items).HasSign);
        }

        [Test]
        public void CosmeticsDoNotMoveTheBalanceTarget()
        {
            var catalog = ShopCatalog.CreateBraila();
            var without = new ShopCatalog(System.Linq.Enumerable.ToList(
                System.Linq.Enumerable.Where(catalog.Items, i => i.Kind != ShopItemKind.Cosmetic)));

            Assert.AreEqual(EconomyProjection.CleanForAllUpgradesAndLeaving(without),
                EconomyProjection.CleanForAllUpgradesAndLeaving(catalog));
        }
    }
}
