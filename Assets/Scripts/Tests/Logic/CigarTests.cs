using System;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Cigars from the cigar bench (#46, CG-1 to CG-7).</summary>
    public class CigarTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;
        const int k_LeafQuality = GrowTuning.QualityOnTimeWater;

        static NightItem HomeGrownLeaf(int quality = k_LeafQuality) =>
            new NightItem(NightItemKind.DriedTobacco, Additive.None, quality);

        /// <summary>A factory with the bench bought and a home-grown dried leaf in <paramref name="player"/>'s hands.</summary>
        static BackRoomFactory WithBenchAndLeaf(ulong player, int quality = k_LeafQuality)
        {
            var factory = new BackRoomFactory();
            Assert.IsTrue(ExpansionTestHelper.Extra(factory, Expansion.CigarBench));
            Assert.IsTrue(factory.TryGiveToHands(player, HomeGrownLeaf(quality)));
            return factory;
        }

        /// <summary>Wraps the leaf on the bench with all its turns, resting between them, and presses it until ready.</summary>
        static void WrapAndPress(BackRoomFactory factory, ulong player)
        {
            var random = new Random(1);
            for (var i = 0; i < CigarTuning.WrapTurns; i++)
            {
                Assert.AreEqual(FactoryAction.WrapCigar, factory.Interact(player, FactoryTarget.CigarBench));
                factory.Tick(CigarTuning.WrapCooldownSeconds + 0.01f, random);
            }

            factory.Tick(CigarTuning.PressSeconds, random);
            Assert.AreEqual(CigarBenchState.Ready, factory.Cigars.State);
        }

        static BackRoomFactory WithCigarInHands(ulong player, int quality = k_LeafQuality)
        {
            var factory = WithBenchAndLeaf(player, quality);
            factory.Interact(player, FactoryTarget.CigarBench);
            WrapAndPress(factory, player);
            Assert.AreEqual(FactoryAction.TakeCigar, factory.Interact(player, FactoryTarget.CigarBench));
            return factory;
        }

        [Test]
        public void TheBenchDoesNothingUntilBought()
        {
            var factory = new BackRoomFactory();
            factory.TryGiveToHands(k_Host, HomeGrownLeaf());

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CigarBench));
            Assert.IsTrue(ExpansionTestHelper.Extra(factory, Expansion.CigarBench));
            Assert.IsFalse(ExpansionTestHelper.Extra(factory, Expansion.CigarBench));
            Assert.AreEqual(FactoryAction.PutLeafOnCigarBench, factory.Plan(k_Host, FactoryTarget.CigarBench));
        }

        [Test]
        public void OnlyHomeGrownLeavesCanBeWrapped()
        {
            var factory = new BackRoomFactory();
            ExpansionTestHelper.Extra(factory, Expansion.CigarBench);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);

            Assert.AreEqual(NightItemKind.DriedTobacco, factory.GetHeld(k_Host).Kind);
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CigarBench));
            StringAssert.Contains("home-grown", factory.ExplainNoAction(k_Host, FactoryTarget.CigarBench));
            Assert.IsFalse(CigarBench.IsWrapLeaf(new NightItem(NightItemKind.FreshLeaves, Additive.None, 80, 3)));
            Assert.IsTrue(CigarBench.IsWrapLeaf(HomeGrownLeaf()));
        }

        [Test]
        public void WrappingTakesTurnsWithRestsAndThenThePress()
        {
            var factory = WithBenchAndLeaf(k_Host);
            var random = new Random(1);

            Assert.AreEqual(FactoryAction.PutLeafOnCigarBench, factory.Interact(k_Host, FactoryTarget.CigarBench));
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
            Assert.AreEqual(CigarBenchState.Wrapping, factory.Cigars.State);

            Assert.AreEqual(FactoryAction.WrapCigar, factory.Interact(k_Host, FactoryTarget.CigarBench));
            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Host, FactoryTarget.CigarBench), "the hands rest between turns");
            Assert.AreEqual(1, factory.Cigars.Turns);

            for (var i = 1; i < CigarTuning.WrapTurns; i++)
            {
                factory.Tick(CigarTuning.WrapCooldownSeconds + 0.01f, random);
                Assert.AreEqual(FactoryAction.WrapCigar, factory.Interact(k_Host, FactoryTarget.CigarBench));
            }

            Assert.AreEqual(CigarBenchState.Pressing, factory.Cigars.State);
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CigarBench));

            factory.Tick(CigarTuning.PressSeconds * 0.5f, random);
            Assert.AreEqual(CigarBenchState.Pressing, factory.Cigars.State);
            Assert.AreEqual(50, factory.Cigars.PressPercent);

            factory.Tick(CigarTuning.PressSeconds * 0.5f + 0.01f, random);
            Assert.AreEqual(FactoryAction.TakeCigar, factory.Interact(k_Host, FactoryTarget.CigarBench));

            var cigar = factory.GetHeld(k_Host);
            Assert.AreEqual(NightItemKind.Cigar, cigar.Kind);
            Assert.AreEqual(k_LeafQuality + CigarTuning.QualityBonus, cigar.Quality);
            Assert.IsTrue(factory.Cigars.IsEmpty);
        }

        [Test]
        public void WrappingNeedsBothHandsFree()
        {
            var factory = WithBenchAndLeaf(k_Host);
            factory.Interact(k_Host, FactoryTarget.CigarBench);
            factory.TryGiveToHands(k_Host, new NightItem(NightItemKind.Seed));

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CigarBench));
            Assert.AreEqual(FactoryAction.WrapCigar, factory.Plan(k_Client, FactoryTarget.CigarBench), "anyone may take a turn");
        }

        [Test]
        public void ThePressOnlyWorksWhileTheFactoryIsOpen()
        {
            var factory = WithBenchAndLeaf(k_Host);
            factory.Interact(k_Host, FactoryTarget.CigarBench);
            var random = new Random(1);
            for (var i = 0; i < CigarTuning.WrapTurns; i++)
            {
                factory.Interact(k_Host, FactoryTarget.CigarBench);
                factory.Tick(CigarTuning.WrapCooldownSeconds + 0.01f, random);
            }

            factory.SetNight(false);
            factory.Tick(CigarTuning.PressSeconds * 2f, random);
            Assert.AreEqual(CigarBenchState.Pressing, factory.Cigars.State);

            factory.SetNight(true);
            factory.Tick(CigarTuning.PressSeconds, random);
            Assert.AreEqual(CigarBenchState.Ready, factory.Cigars.State);
        }

        [Test]
        public void ACigarSellsForAboutAWholePackAndTakesOneSale()
        {
            var factory = WithCigarInHands(k_Client);
            var cigar = factory.GetHeld(k_Client);
            var index = CustomerDefinition.IndexOf(FactoryTarget.DropOffBaker);
            var baker = CustomerDefinition.All[index];
            var demand = factory.DemandLeft(index);
            ulong seller = 99;
            var paid = 0;
            factory.Sold += (player, price) =>
            {
                seller = player;
                paid = price;
            };

            Assert.AreEqual(FactoryAction.SellCigar, factory.Plan(k_Client, FactoryTarget.DropOffBaker));
            StringAssert.Contains("Sell the cigar", factory.Prompt(k_Client, FactoryTarget.DropOffBaker));
            Assert.AreEqual(FactoryAction.SellCigar, factory.Interact(k_Client, FactoryTarget.DropOffBaker));

            var samePack = new NightItem(NightItemKind.Pack, Additive.None, cigar.Quality, PackHolder.CigarettesPerPack);
            Assert.AreEqual(k_Client, seller);
            Assert.AreEqual(SalePricing.CigarPrice(baker, cigar), paid);
            Assert.GreaterOrEqual(paid, SalePricing.Price(baker, samePack), "one cigar is worth at least a pack of ten");
            Assert.AreEqual(demand - 1, factory.DemandLeft(index));
            Assert.AreEqual(paid, factory.EarnedTonight);
            Assert.AreEqual(0, factory.PacksSoldTonight, "the pack tally stays packs only");
            Assert.IsTrue(factory.GetHeld(k_Client).IsEmpty);
        }

        [Test]
        public void TheCustomersBlendWishNeverChangesACigarsPrice()
        {
            var cigar = new NightItem(NightItemKind.Cigar, Additive.None, 50);
            foreach (var customer in CustomerDefinition.All)
            {
                Assert.AreEqual((int)Math.Round(customer.BasePrice * customer.RiskFactor * CigarTuning.PriceFactor), SalePricing.CigarPrice(customer, cigar));
            }

            Assert.AreEqual(0, SalePricing.CigarPrice(CustomerDefinition.All[0], new NightItem(NightItemKind.Pack, Additive.None, 50, 10)));
            Assert.AreEqual(0, SalePricing.Price(CustomerDefinition.All[0], cigar));
        }

        [Test]
        public void NoSaleWhenTheCustomerHasHadEnough()
        {
            var factory = WithCigarInHands(k_Host);
            var index = CustomerDefinition.IndexOf(FactoryTarget.DropOffChurch);
            for (var i = 0; i < CustomerDefinition.All[index].DemandPerNight; i++)
            {
                var extra = new NightItem(NightItemKind.Cigar, Additive.None, 60);
                factory.TryGiveToHands(k_Client, extra);
                Assert.AreEqual(FactoryAction.SellCigar, factory.Interact(k_Client, FactoryTarget.DropOffChurch));
            }

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.DropOffChurch));
        }

        [Test]
        public void ACigarIsIllegalAndOnlyFitsInYourHandsOrOnTheWorkbench()
        {
            var factory = WithCigarInHands(k_Host);
            ExpansionTestHelper.Extra(factory, Expansion.SecretRoom);
            var cigar = factory.GetHeld(k_Host);

            Assert.IsTrue(PoliceRules.IsIllegal(cigar));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.PackHolder));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.SecretRoom));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CigarBench));
            Assert.IsFalse(factory.TryTakeHeld(k_Host, NightItemKind.Pack, out _), "the truck crate and the show shelf take packs only");

            Assert.AreEqual(FactoryAction.Drop, factory.Interact(k_Host, FactoryTarget.Hands));
            Assert.AreEqual(cigar, factory.Workbench[factory.Workbench.Count - 1]);
        }

        [Test]
        public void CigarQualityIsTheLeafPlusABonusCappedAtTheTop()
        {
            Assert.AreEqual(GrowTuning.QualityNeglected + CigarTuning.QualityBonus, CigarBench.Quality(GrowTuning.QualityNeglected));
            Assert.AreEqual(NightItem.MaxQuality, CigarBench.Quality(NightItem.MaxQuality - 1));
            Assert.AreEqual(CigarTuning.QualityBonus, CigarBench.Quality(0));
        }

        [Test]
        public void ClientsMirrorTheBenchFromTheState()
        {
            var server = WithBenchAndLeaf(k_Host, 72);
            server.Interact(k_Host, FactoryTarget.CigarBench);
            server.Interact(k_Host, FactoryTarget.CigarBench);
            var bench = server.Cigars;

            var client = new BackRoomFactory(0, 0);
            client.LoadExpansions(server.Expansions.Mask, Array.Empty<NightItem>());
            client.LoadCigarBench(bench.State, bench.LeafQuality, bench.Turns, bench.PressPercent);

            Assert.IsTrue(client.Expansions.Has(Expansion.CigarBench));
            Assert.AreEqual(CigarBenchState.Wrapping, client.Cigars.State);
            Assert.AreEqual(72, client.Cigars.LeafQuality);
            Assert.AreEqual(1, client.Cigars.Turns);
            Assert.AreEqual(FactoryAction.WrapCigar, client.Plan(k_Client, FactoryTarget.CigarBench));

            client.LoadCigarBench(CigarBenchState.Pressing, 72, CigarTuning.WrapTurns, 40);
            Assert.AreEqual(40, client.Cigars.PressPercent);
            client.LoadCigarBench((CigarBenchState)200, 72, 3, 40);
            Assert.IsTrue(client.Cigars.IsEmpty);
        }

        [Test]
        public void TheBenchIsAOneTimeExpansionInTheShopAndOutsideTheBalanceTarget()
        {
            var catalog = ShopCatalog.CreateBraila();

            Assert.IsTrue(catalog.TryGet(ShopCatalog.CigarBenchId, out var item));
            Assert.AreEqual(ShopItemKind.Expansion, item.Kind);
            Assert.AreEqual(1, item.MaxCount);
            Assert.AreEqual(CigarTuning.BenchPrice, item.Price);

            var expansions = new FactoryExpansions();
            expansions.Load((int)(Expansion.CigarBench | Expansion.SecretRoom) | 64);
            Assert.IsTrue(expansions.Has(Expansion.CigarBench));
            Assert.AreEqual((int)(Expansion.CigarBench | Expansion.SecretRoom), expansions.Mask);
        }
    }
}
