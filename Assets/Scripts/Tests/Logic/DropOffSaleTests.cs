using System.Collections.Generic;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class DropOffSaleTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;

        /// <summary>A factory where <paramref name="player"/> carries a full cherry pack of quality 90 or so.</summary>
        static BackRoomFactory WithPackInHands(ulong player, Additive additive = Additive.Cherry)
        {
            var factory = new BackRoomFactory(1, 20);
            factory.Interact(player, FactoryTarget.TobaccoShelf);
            factory.Interact(player, FactoryTarget.BlendBowl);
            var jar = additive == Additive.Chili ? FactoryTarget.ChiliJar : FactoryTarget.CherryJar;
            for (var i = 0; i < BlendCalculator.SweetSpot(additive); i++)
            {
                factory.Interact(player, jar);
            }

            factory.Interact(player, FactoryTarget.BlendBowl);
            factory.Interact(player, FactoryTarget.RollingTable);
            for (var i = 0; i < PackHolder.CigarettesPerPack; i++)
            {
                factory.SubmitRoll(player, 0.6f, 1f, RollFailure.None);
            }

            Assert.AreEqual(FactoryAction.TakePack, factory.Interact(player, FactoryTarget.PackHolder));
            return factory;
        }

        [Test]
        public void SellingAPackPaysAndEmptiesTheHands()
        {
            var factory = WithPackInHands(k_Client);
            var pack = factory.GetHeld(k_Client);
            var church = CustomerDefinition.All[CustomerDefinition.IndexOf(FactoryTarget.DropOffChurch)];
            ulong seller = 99;
            var paid = 0;
            factory.Sold += (player, price) =>
            {
                seller = player;
                paid = price;
            };

            Assert.AreEqual(FactoryAction.SellPack, factory.Interact(k_Client, FactoryTarget.DropOffChurch));

            Assert.AreEqual(k_Client, seller);
            Assert.AreEqual(SalePricing.Price(church, pack), paid);
            Assert.IsTrue(factory.GetHeld(k_Client).IsEmpty);
            Assert.AreEqual(1, factory.PacksSoldTonight);
            Assert.AreEqual(paid, factory.EarnedTonight);
            Assert.AreEqual(church.DemandPerNight - 1, factory.DemandLeft(CustomerDefinition.IndexOf(FactoryTarget.DropOffChurch)));
        }

        [Test]
        public void ACustomerBuysAtMostTheirDemandPerNight()
        {
            var factory = WithPackInHands(k_Host);
            var index = CustomerDefinition.IndexOf(FactoryTarget.DropOffBaker);
            factory.LoadMarket(new[] { 0, 2, 3 }, 0, 0);

            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Host, FactoryTarget.DropOffBaker));
            Assert.AreEqual("\"Jeg har nok for i nat.\"", factory.Prompt(k_Host, FactoryTarget.DropOffBaker));

            factory.StartNewNight();
            Assert.AreEqual(CustomerDefinition.All[index].DemandPerNight, factory.DemandLeft(index));
            Assert.AreEqual(FactoryAction.SellPack, factory.Interact(k_Host, FactoryTarget.DropOffBaker));
        }

        [Test]
        public void OnlyAPackInTheHandsCanBeSold()
        {
            var factory = new BackRoomFactory(1, 0);
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.DropOffDocks));

            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.DropOffDocks));
            StringAssert.StartsWith("Vil have: chili", factory.Prompt(k_Host, FactoryTarget.DropOffDocks));
        }

        [Test]
        public void NoSalesByDay()
        {
            var factory = WithPackInHands(k_Host);
            factory.SetNight(false);

            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Host, FactoryTarget.DropOffBaker));
        }

        [Test]
        public void TheWrongBlendGetsTheSourLine()
        {
            var factory = WithPackInHands(k_Host, Additive.Chili);

            StringAssert.Contains("Kirsebær, sagde jeg!", factory.Prompt(k_Host, FactoryTarget.DropOffChurch));
            StringAssert.Contains("Det brænder. Godt.", factory.Prompt(k_Host, FactoryTarget.DropOffDocks));
        }

        [Test]
        public void TheMarketIsMirroredToClients()
        {
            var server = WithPackInHands(k_Host);
            server.Interact(k_Host, FactoryTarget.DropOffChurch);

            var mirror = new BackRoomFactory(0, 0);
            var demand = new List<int>();
            for (var i = 0; i < CustomerDefinition.All.Count; i++)
            {
                demand.Add(server.DemandLeft(i));
            }

            mirror.LoadMarket(demand, server.PacksSoldTonight, server.EarnedTonight);

            Assert.AreEqual(server.EarnedTonight, mirror.EarnedTonight);
            Assert.AreEqual(1, mirror.PacksSoldTonight);
            Assert.AreEqual(server.DemandLeft(1), mirror.DemandLeft(1));
        }
    }
}
