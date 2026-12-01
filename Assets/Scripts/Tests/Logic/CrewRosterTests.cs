using CircusGame.Economy;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CrewRosterTests
    {
        [Test]
        public void TheCrewStartsWithStefanOnly()
        {
            var roster = new CrewRoster();

            Assert.IsTrue(roster.IsHired(CrewId.Stefan));
            Assert.IsFalse(roster.IsHired(CrewId.Mouse));
            Assert.IsFalse(roster.IsHired(CrewId.BlindMan));
            Assert.IsFalse(roster.IsHired(CrewId.SnakeMan));
            Assert.AreEqual(1, roster.Count);
        }

        [Test]
        public void HiringAddsTheArtistOnlyOnce()
        {
            var roster = new CrewRoster();

            Assert.AreEqual(HireResult.Hired, roster.TryHire(CrewId.Mouse));
            Assert.AreEqual(HireResult.AlreadyHired, roster.TryHire(CrewId.Mouse));
            Assert.AreEqual(2, roster.Count);
        }

        [Test]
        public void StefanIsNotForHire()
        {
            Assert.AreEqual(HireResult.NotForHire, new CrewRoster().TryHire(CrewId.Stefan));
        }

        [Test]
        public void TheMouseIsCheapAndTheOthersCostMore()
        {
            Assert.Less(CrewRoster.Price(CrewId.Mouse), CrewRoster.Price(CrewId.BlindMan));
            Assert.Less(CrewRoster.Price(CrewId.Mouse), CrewRoster.Price(CrewId.SnakeMan));
            Assert.AreEqual(0, CrewRoster.Price(CrewId.Stefan));
        }

        [Test]
        public void TheWholeDemoCrewFitsInTheMaximumButNotEveryArtist()
        {
            var roster = new CrewRoster();
            Assert.AreEqual(HireResult.Hired, roster.TryHire(CrewId.Mouse));
            Assert.AreEqual(HireResult.Hired, roster.TryHire(CrewId.BlindMan));
            Assert.AreEqual(HireResult.Hired, roster.TryHire(CrewId.SnakeMan));
            Assert.LessOrEqual(roster.Count, CrewRoster.MaxCrew);

            // CA-1: room for 5 artists besides Stefan, so the crew has to choose.
            Assert.Greater(CrewDefinition.All.Count, CrewRoster.MaxCrew);
            Assert.AreEqual(HireResult.Hired, roster.TryHire(CrewId.Bear));
            Assert.AreEqual(HireResult.Hired, roster.TryHire(CrewId.Tiger));
            Assert.AreEqual(CrewRoster.MaxCrew, roster.Count);
            Assert.AreEqual(HireResult.CrewFull, roster.TryHire(CrewId.Dwarf));
        }

        [Test]
        public void ARosterLoadsFromTheServersMaskAndKeepsStefan()
        {
            var server = new CrewRoster();
            server.TryHire(CrewId.SnakeMan);
            var client = new CrewRoster();

            client.Load(server.Mask);
            Assert.IsTrue(client.IsHired(CrewId.SnakeMan));
            Assert.IsFalse(client.IsHired(CrewId.Mouse));

            client.Load(0);
            Assert.IsTrue(client.IsHired(CrewId.Stefan));
            Assert.AreEqual(1, client.Count);
        }

        [Test]
        public void ShopItemIdsMapBackToTheCrewMember()
        {
            Assert.IsTrue(CrewRoster.TryFromShopItem(CrewRoster.ShopItemId(CrewId.BlindMan), out var id));
            Assert.AreEqual(CrewId.BlindMan, id);
            Assert.IsFalse(CrewRoster.TryFromShopItem(ShopCatalog.PostersId, out _));
        }

        [Test]
        public void HiresAreInTheShopAtTheRosterPricesAndOnceEach()
        {
            var catalog = ShopCatalog.CreateBraila();
            for (var i = 1; i < CrewDefinition.All.Count; i++)
            {
                var id = (CrewId)i;
                Assert.IsTrue(catalog.TryGet(CrewRoster.ShopItemId(id), out var item), id.ToString());
                Assert.AreEqual(CrewRoster.Price(id), item.Price);
                Assert.AreEqual(ShopItemKind.Crew, item.Kind);
                Assert.AreEqual(1, item.MaxCount);
            }
        }

        [Test]
        public void HiringThroughTheShopPaysCleanMoneyAndHiresOnce()
        {
            var factory = new BackRoomFactory();
            var shop = new PhoneShop(ShopCatalog.CreateBraila());
            var itemId = CrewRoster.ShopItemId(CrewId.Mouse);
            shop.SetEffect(itemId, () => factory.Roster.Check(CrewId.Mouse) == HireResult.Hired,
                () => factory.HireCrew(CrewId.Mouse) == HireResult.Hired);
            var wallet = new SharedWallet(new WalletBalance(1000, 100));
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.NotEnoughCleanMoney, shop.TryBuy(itemId, wallet, items), "Dirty money doesn't count");
            Assert.IsFalse(factory.Roster.IsHired(CrewId.Mouse));

            wallet.AddClean(50);
            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy(itemId, wallet, items));
            Assert.IsTrue(factory.Roster.IsHired(CrewId.Mouse));
            Assert.AreEqual(150 - CrewRoster.MousePrice, wallet.Balance.Clean);
            Assert.AreEqual(1000, wallet.Balance.Dirty);

            Assert.AreEqual(PurchaseResult.LimitReached, shop.TryBuy(itemId, wallet, items));
            Assert.AreEqual(150 - CrewRoster.MousePrice, wallet.Balance.Clean, "No second charge");
        }

        [Test]
        public void ACrewMemberWhoIsNotHiredCannotBeCalled()
        {
            var factory = new BackRoomFactory();

            Assert.AreEqual(FactoryAction.None, factory.Plan(0, FactoryTarget.CrewMouse));
            Assert.AreEqual(FactoryAction.None, factory.Plan(0, FactoryTarget.CrewSnakeMan));
            Assert.AreEqual(FactoryAction.CallCrew, factory.Plan(0, FactoryTarget.CrewStefan));

            Assert.AreEqual(HireResult.Hired, factory.HireCrew(CrewId.SnakeMan));
            Assert.AreEqual(FactoryAction.CallCrew, factory.Plan(0, FactoryTarget.CrewSnakeMan));
        }

        [Test]
        public void HiringTellsListenersAndALateJoinerGetsTheRosterWithTheCrew()
        {
            var server = new BackRoomFactory();
            var changed = 0;
            server.Changed += () => changed++;
            server.HireCrew(CrewId.BlindMan);
            server.HireCrew(CrewId.BlindMan);
            Assert.AreEqual(1, changed, "A failed hire is silent");

            var mirror = new BackRoomFactory(0, 0);
            var posts = new FactoryTarget[CrewDefinition.All.Count];
            var following = new ulong[CrewDefinition.All.Count];
            for (var i = 0; i < following.Length; i++)
            {
                following[i] = CrewMemberState.NoPlayer;
            }

            mirror.LoadCrew(posts, following, Additive.None, 0, null, null, server.Roster.Mask);
            Assert.IsTrue(mirror.Roster.IsHired(CrewId.BlindMan));
            Assert.IsFalse(mirror.Roster.IsHired(CrewId.Mouse));
        }

        [Test]
        public void TheSnakeManIsQuickerThanTheBlindManButSloppier()
        {
            var snake = CrewDefinition.Get(CrewId.SnakeMan);
            var blind = CrewDefinition.Get(CrewId.BlindMan);

            Assert.Less(snake.JobSeconds, blind.JobSeconds);
            Assert.Less(snake.RollQualityMax, blind.RollQualityMax);
            Assert.AreEqual(snake, CrewDefinition.ForTarget(FactoryTarget.CrewSnakeMan));
        }
    }
}
