using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The six-slot bag (BAG-1 to BAG-3): the selected slot is the hands, the rest ride along.</summary>
    public class PlayerBagTests
    {
        const ulong k_Player = 1;

        static readonly NightItem k_Pack = new NightItem(NightItemKind.Pack, Additive.Cherry, 75, 10);

        [Test]
        public void SelectedSlotIsTheHands()
        {
            var bag = new PlayerBag();
            bag.Held = k_Pack;
            Assert.AreEqual(k_Pack, bag.Get(0));
            Assert.IsTrue(bag.Select(3));
            Assert.IsTrue(bag.Held.IsEmpty);
            Assert.IsFalse(bag.Select(3), "already selected");
            Assert.IsFalse(bag.Select(PlayerBag.SlotCount));
            Assert.AreEqual(1, bag.Count);
            Assert.AreEqual(1, bag.FirstEmpty());
            Assert.AreEqual(0, bag.IndexOf(NightItemKind.Pack));
        }

        [Test]
        public void SwitchingSlotsKeepsWhatYouCarried()
        {
            var factory = new BackRoomFactory();
            factory.Interact(k_Player, FactoryTarget.TobaccoShelf);
            Assert.IsTrue(factory.SelectSlot(k_Player, 1));
            Assert.IsTrue(factory.GetHeld(k_Player).IsEmpty);

            Assert.AreEqual(FactoryAction.TakeTobacco, factory.Interact(k_Player, FactoryTarget.TobaccoShelf));
            Assert.AreEqual(2, factory.BagOf(k_Player).Count);
            Assert.AreEqual(NightItemKind.DriedTobacco, factory.BagOf(k_Player).Get(0).Kind);
        }

        [Test]
        public void AnySlotPicksUpIntoAFreeSlot()
        {
            var factory = new BackRoomFactory();
            factory.TryGiveToHands(k_Player, k_Pack);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Player, FactoryTarget.TobaccoShelf), "the hand is full");
            Assert.AreEqual(FactoryAction.TakeTobacco, factory.PlanAnySlot(k_Player, FactoryTarget.TobaccoShelf, out var slot));
            Assert.AreEqual(1, slot);
            Assert.AreEqual(0, factory.BagOf(k_Player).Selected, "planning never changes the selection");
            StringAssert.StartsWith("Take dried tobacco", factory.PromptAnySlot(k_Player, FactoryTarget.TobaccoShelf));
        }

        [Test]
        public void AFullBagCanStillUseTheRightSlot()
        {
            var factory = new BackRoomFactory();
            for (var i = 0; i < PlayerBag.SlotCount; i++)
            {
                factory.SelectSlot(k_Player, i);
                factory.TryGiveToHands(k_Player, k_Pack);
            }

            factory.SelectSlot(k_Player, 0);
            Assert.AreEqual(FactoryAction.None, factory.PlanAnySlot(k_Player, FactoryTarget.TobaccoShelf, out _), "no room");
        }

        [Test]
        public void StationsOutsideFindThePackInTheBag()
        {
            var factory = new BackRoomFactory();
            factory.Interact(k_Player, FactoryTarget.TobaccoShelf);
            factory.SelectSlot(k_Player, 2);
            factory.TryGiveToHands(k_Player, k_Pack);
            factory.SelectSlot(k_Player, 0);

            Assert.AreEqual(k_Pack, factory.HeldFor(k_Player, NightItemKind.Pack));
            factory.PrepareHands(k_Player, NightItemKind.Pack);
            Assert.AreEqual(2, factory.BagOf(k_Player).Selected);
            Assert.IsTrue(factory.TryTakeHeld(k_Player, NightItemKind.Pack, out _));

            // No pack left and tobacco in slot 0: a free slot is offered for taking one out.
            factory.SelectSlot(k_Player, 0);
            Assert.IsTrue(factory.HeldFor(k_Player, NightItemKind.Pack).IsEmpty);
            factory.PrepareHands(k_Player, NightItemKind.Pack);
            Assert.AreEqual(1, factory.BagOf(k_Player).Selected);
        }

        [Test]
        public void ThePoliceFindAndTakeEverythingIllegal()
        {
            var factory = new BackRoomFactory();
            factory.TryGiveToHands(k_Player, new NightItem(NightItemKind.Seed));
            Assert.IsFalse(factory.Carries(k_Player, PoliceRules.IsIllegal), "a seed is legal");

            factory.SelectSlot(k_Player, 4);
            factory.TryGiveToHands(k_Player, k_Pack);
            factory.SelectSlot(k_Player, 0);
            Assert.IsTrue(factory.Carries(k_Player, PoliceRules.IsIllegal), "the pack in slot 5 counts");

            var taken = factory.TakeWhere(k_Player, PoliceRules.IsIllegal);
            CollectionAssert.AreEqual(new[] { k_Pack }, taken);
            Assert.AreEqual(NightItemKind.Seed, factory.GetHeld(k_Player).Kind);
            Assert.IsFalse(factory.Carries(k_Player, PoliceRules.IsIllegal));
        }

        [Test]
        public void ALeavingPlayerEmptiesTheWholeBag()
        {
            var factory = new BackRoomFactory();
            factory.Interact(k_Player, FactoryTarget.TobaccoShelf);
            var stock = factory.TobaccoStock;
            factory.SelectSlot(k_Player, 3);
            factory.TryGiveToHands(k_Player, k_Pack);

            factory.RemovePlayer(k_Player);
            Assert.AreEqual(stock + 1, factory.TobaccoStock);
            CollectionAssert.Contains(factory.Workbench, k_Pack);
            Assert.IsNull(factory.BagOf(k_Player));
        }

        [Test]
        public void ClientsMirrorEveryBag()
        {
            var server = new BackRoomFactory();
            server.Interact(k_Player, FactoryTarget.TobaccoShelf);
            server.SelectSlot(k_Player, 2);
            server.TryGiveToHands(k_Player, k_Pack);

            var mirror = new BackRoomFactory();
            mirror.LoadState(server.ForcedOpen, server.TobaccoStock, server.PaperStock, server.Workbench, server.Hands);
            mirror.LoadBags(server.Bags);

            var bag = mirror.BagOf(k_Player);
            Assert.AreEqual(2, bag.Selected);
            Assert.AreEqual(k_Pack, mirror.GetHeld(k_Player));
            Assert.AreEqual(NightItemKind.DriedTobacco, bag.Get(0).Kind);
            Assert.AreEqual(new KeyValuePair<ulong, NightItem>(k_Player, k_Pack), new List<KeyValuePair<ulong, NightItem>>(mirror.Hands)[0]);
        }
    }
}
