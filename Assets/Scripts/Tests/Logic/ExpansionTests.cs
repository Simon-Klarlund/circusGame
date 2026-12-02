using System;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The three back room expansions from the phone shop (#38, UD-1 to UD-6).</summary>
    public class ExpansionTests
    {
        const ulong k_Host = 0;

        static BackRoomFactory WithBlendOnRollingTable()
        {
            var factory = new BackRoomFactory(1, 20);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            factory.Interact(k_Host, FactoryTarget.RollingTable);
            Assert.IsFalse(factory.RollingBlend.IsEmpty);
            return factory;
        }

        [Test]
        public void ExpansionsAreOneTimePurchases()
        {
            var factory = new BackRoomFactory();

            Assert.IsTrue(ExpansionTestHelper.Extra(factory, Expansion.SecretRoom));
            Assert.IsFalse(ExpansionTestHelper.Extra(factory, Expansion.SecretRoom));
            Assert.IsTrue(factory.Expansions.Has(Expansion.SecretRoom));
            Assert.IsFalse(factory.Expansions.Has(Expansion.RollingMachine));
        }

        [Test]
        public void TheMachineDoesNothingUntilBought()
        {
            var factory = WithBlendOnRollingTable();

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.RollingMachine));
            ExpansionTestHelper.Extra(factory, Expansion.RollingMachine);
            Assert.AreEqual(FactoryAction.MachineRoll, factory.Plan(k_Host, FactoryTarget.RollingMachine));
        }

        [Test]
        public void TheMachineRollsSteadyQualityInsideTheCap()
        {
            var factory = WithBlendOnRollingTable();
            ExpansionTestHelper.Extra(factory, Expansion.RollingMachine);

            Assert.AreEqual(FactoryAction.MachineRoll, factory.Interact(k_Host, FactoryTarget.RollingMachine));

            Assert.AreEqual(1, factory.PackHolder.Count);
            Assert.AreEqual(19, factory.PaperStock);
            Assert.AreEqual(9, factory.RollingBlend.Count);
            for (var blend = 0; blend <= 100; blend += 5)
            {
                var quality = RollQuality.MachineQuality(blend);
                Assert.GreaterOrEqual(quality, ExpansionTuning.MachineMinQuality);
                Assert.LessOrEqual(quality, ExpansionTuning.MachineMaxQuality);
                Assert.IsFalse(RollQuality.FallsApart(quality));
            }
        }

        [Test]
        public void ThePlayerMustWaitForTheMachineCooldown()
        {
            var factory = WithBlendOnRollingTable();
            ExpansionTestHelper.Extra(factory, Expansion.RollingMachine);
            factory.Interact(k_Host, FactoryTarget.RollingMachine);

            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Host, FactoryTarget.RollingMachine));
            factory.Tick(ExpansionTuning.MachineCooldownSeconds + 0.1f, new Random(1));
            Assert.AreEqual(FactoryAction.MachineRoll, factory.Interact(k_Host, FactoryTarget.RollingMachine));
        }

        [Test]
        public void CrewAtTheMachineRollFasterAndNeverFallApart()
        {
            var factory = WithBlendOnRollingTable();
            ExpansionTestHelper.Extra(factory, Expansion.RollingMachine);
            factory.HireCrew(CrewId.Mouse);
            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Host, FactoryTarget.CrewMouse));
            Assert.AreEqual(FactoryAction.AssignCrew, factory.Interact(k_Host, FactoryTarget.RollingMachine));

            var mouse = CrewDefinition.Get(CrewId.Mouse);
            var random = new Random(3);
            var seconds = 0f;
            while (factory.CigarettesRolled < 6 && seconds < 600f)
            {
                factory.Tick(0.5f, random);
                seconds += 0.5f;
            }

            Assert.AreEqual(0, factory.CigarettesFellApart);
            Assert.AreEqual(6, factory.CigarettesRolled);
            // Six at half the mouse's normal job time: well under what the table would need.
            Assert.Less(seconds, 6 * mouse.JobSeconds);
        }

        [Test]
        public void CrewCannotBePutAtAMachineTheCrewDoesNotHave()
        {
            var factory = WithBlendOnRollingTable();
            factory.Interact(k_Host, FactoryTarget.CrewStefan);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.RollingMachine));
        }

        [Test]
        public void TheBiggerRackHasMoreHooksAndDriesFaster()
        {
            var normal = new DryingRack();
            var bigger = new DryingRack();
            bigger.MakeBigger();

            Assert.AreEqual(GrowTuning.DryingHooks, normal.HookCount);
            Assert.AreEqual(ExpansionTuning.BiggerRackHooks, bigger.HookCount);
            for (var i = 0; i < ExpansionTuning.BiggerRackHooks; i++)
            {
                Assert.IsTrue(bigger.TryHang(60));
            }

            Assert.IsFalse(bigger.TryHang(60));
            for (var i = 0; i < GrowTuning.DryingHooks; i++)
            {
                Assert.IsTrue(normal.TryHang(60));
            }

            Assert.IsFalse(normal.TryHang(60));

            var seconds = GrowTuning.DrySeconds / ExpansionTuning.BiggerRackDrySpeed + 0.5f;
            bigger.Tick(seconds);
            normal.Tick(seconds);
            Assert.AreEqual(HookState.Dried, bigger.StateOf(0));
            Assert.AreEqual(HookState.Drying, normal.StateOf(0));
        }

        [Test]
        public void ExpansionsLoadOnAClientAndTheRackGrows()
        {
            var client = new BackRoomFactory(0, 0);

            client.LoadExpansions((int)(Expansion.BiggerRack | Expansion.SecretRoom), new[] { new NightItem(NightItemKind.Pack, Additive.None, 70, 10) });
            client.Rack.Load(8, HookState.Dried, 60, 100);

            Assert.IsTrue(client.Expansions.Has(Expansion.BiggerRack));
            Assert.AreEqual(ExpansionTuning.BiggerRackHooks, client.Rack.HookCount);
            Assert.AreEqual(HookState.Dried, client.Rack.StateOf(8));
            Assert.AreEqual(1, client.Secret.Count);
        }

        [Test]
        public void ThePackCanBeHiddenInTheSecretRoomAndTakenBack()
        {
            var factory = new BackRoomFactory();
            factory.Interact(k_Host, FactoryTarget.Hands);
            var pack = new NightItem(NightItemKind.Pack, Additive.Cherry, 70, 10);

            Assert.IsTrue(factory.TryGiveToHands(k_Host, pack));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.SecretRoom));

            ExpansionTestHelper.Extra(factory, Expansion.SecretRoom);
            Assert.AreEqual(FactoryAction.StashPack, factory.Interact(k_Host, FactoryTarget.SecretRoom));
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
            Assert.AreEqual(1, factory.Secret.Count);

            Assert.AreEqual(FactoryAction.TakeStashedPack, factory.Interact(k_Host, FactoryTarget.SecretRoom));
            Assert.AreEqual(pack, factory.GetHeld(k_Host));
            Assert.AreEqual(0, factory.Secret.Count);
        }

        [Test]
        public void TheSecretRoomOnlyTakesPacksAndHasRoomForFour()
        {
            var stash = new SecretStash();

            Assert.IsFalse(stash.TryAdd(new NightItem(NightItemKind.Cigarette, Additive.None, 60)));
            for (var i = 0; i < ExpansionTuning.SecretRoomPacks; i++)
            {
                Assert.IsTrue(stash.TryAdd(new NightItem(NightItemKind.Pack, Additive.None, 60, 10)));
            }

            Assert.IsTrue(stash.IsFull);
            Assert.IsFalse(stash.TryAdd(new NightItem(NightItemKind.Pack, Additive.None, 60, 10)));
        }

        [Test]
        public void TheSecretRoomLowersTheFine()
        {
            Assert.AreEqual(200, PoliceRules.PenaltyFor(NightItem.Empty, 1000, false).Fine);
            Assert.AreEqual(150, PoliceRules.PenaltyFor(NightItem.Empty, 1000, true).Fine);
            Assert.AreEqual(PoliceRules.FineFor(1000), PoliceRules.PenaltyFor(NightItem.Empty, 1000).Fine);
        }

        [Test]
        public void TheShopSellsEachExpansionOnceForCleanMoney()
        {
            var shop = new PhoneShop(ShopCatalog.CreateBraila());
            var wallet = new SharedWallet();
            wallet.AddClean(5000);
            var items = new CrewItems();

            Assert.AreEqual(PurchaseResult.Bought, shop.TryBuy(ShopCatalog.RollingMachineId, wallet, items));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.TryBuy(ShopCatalog.RollingMachineId, wallet, items));
            Assert.AreEqual(5000 - ExpansionTuning.MachinePrice, wallet.Clean);

            var dirtyOnly = new SharedWallet();
            dirtyOnly.AddDirty(5000);
            Assert.AreEqual(PurchaseResult.NotEnoughCleanMoney, shop.TryBuy(ShopCatalog.SecretRoomId, dirtyOnly, new CrewItems()));
        }
    }
}
