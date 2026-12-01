using System.Collections.Generic;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class BlendingTableTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;

        static BackRoomFactory WithTobaccoInBowl()
        {
            var factory = new BackRoomFactory(2, 0);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual(FactoryAction.PutTobaccoInBowl, factory.Interact(k_Host, FactoryTarget.BlendBowl));
            return factory;
        }

        [Test]
        public void TobaccoScoopsAndBlendMakeTheFullLoop()
        {
            var factory = WithTobaccoInBowl();
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);

            for (var i = 0; i < BlendCalculator.SweetSpot(Additive.Cherry); i++)
            {
                Assert.AreEqual(FactoryAction.ScoopAdditive, factory.Interact(k_Host, FactoryTarget.CherryJar));
            }

            Assert.AreEqual(FactoryAction.TakeBlend, factory.Interact(k_Host, FactoryTarget.BlendBowl));
            var blend = factory.GetHeld(k_Host);
            Assert.AreEqual(NightItemKind.Blend, blend.Kind);
            Assert.AreEqual(Additive.Cherry, blend.Additive);
            Assert.AreEqual(BackRoomFactory.StartingTobaccoQuality + BlendCalculator.SweetSpotBonus, blend.Quality);
            Assert.IsFalse(factory.Bowl.HasTobacco);
        }

        [Test]
        public void TakingWithoutScoopsGivesPureTobacco()
        {
            var factory = WithTobaccoInBowl();

            factory.Interact(k_Client, FactoryTarget.BlendBowl);

            Assert.AreEqual(Additive.None, factory.GetHeld(k_Client).Additive);
            Assert.AreEqual(BackRoomFactory.StartingTobaccoQuality, factory.GetHeld(k_Client).Quality);
        }

        [Test]
        public void OnlyOneAdditivePerBlend()
        {
            var factory = WithTobaccoInBowl();
            factory.Interact(k_Host, FactoryTarget.ChiliJar);

            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Host, FactoryTarget.CherryJar));
            Assert.AreEqual(Additive.Chili, factory.Bowl.Additive);
            Assert.AreEqual(1, factory.Bowl.Scoops);
        }

        [Test]
        public void ScoopingNeedsTobaccoAFreeHandAndRoom()
        {
            var factory = new BackRoomFactory(2, 0);
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CherryJar), "empty bowl");

            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.CherryJar), "hands full");

            for (var i = 0; i < BlendCalculator.MaxScoops; i++)
            {
                Assert.AreEqual(FactoryAction.ScoopAdditive, factory.Interact(k_Client, FactoryTarget.WizardDustJar));
            }

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Client, FactoryTarget.WizardDustJar), "bowl full");
        }

        [Test]
        public void OnlyDriedTobaccoGoesInAndOnlyWhenTheBowlIsEmpty()
        {
            var factory = WithTobaccoInBowl();
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.BlendBowl));
            Assert.AreEqual("There's already tobacco in the bowl", factory.Prompt(k_Host, FactoryTarget.BlendBowl));
        }

        [Test]
        public void TheBowlIsMirroredToClients()
        {
            var server = WithTobaccoInBowl();
            server.Interact(k_Host, FactoryTarget.ChiliJar);

            var mirror = new BackRoomFactory(0, 0);
            mirror.LoadState(server.ForcedOpen, server.TobaccoStock, server.PaperStock, server.Workbench, server.Hands,
                server.Bowl.Tobacco, server.Bowl.Additive, server.Bowl.Scoops);

            Assert.IsTrue(mirror.Bowl.HasTobacco);
            Assert.AreEqual(Additive.Chili, mirror.Bowl.Additive);
            Assert.AreEqual(1, mirror.Bowl.Scoops);
            Assert.AreEqual(FactoryAction.TakeBlend, mirror.Plan(k_Client, FactoryTarget.BlendBowl));

            mirror.LoadState(false, 0, 0, new List<NightItem>(), new List<KeyValuePair<ulong, NightItem>>());
            Assert.IsFalse(mirror.Bowl.HasTobacco);
        }
    }
}
