using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Handing goods between a player's hands and stores outside the back room, like the truck's hidden crate.</summary>
    public class BackRoomFactoryHandoffTests
    {
        const ulong k_Player = 1;

        static readonly NightItem k_Pack = new NightItem(NightItemKind.Pack, Additive.Cherry, 75, 10);

        [Test]
        public void GiveFillsEmptyHands()
        {
            var factory = new BackRoomFactory();
            var changes = 0;
            factory.Changed += () => changes++;

            Assert.IsTrue(factory.TryGiveToHands(k_Player, k_Pack));
            Assert.AreEqual(k_Pack, factory.GetHeld(k_Player));
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void GiveNeverReplacesWhatYouCarry()
        {
            var factory = new BackRoomFactory();
            factory.Interact(k_Player, FactoryTarget.TobaccoShelf);

            Assert.IsFalse(factory.TryGiveToHands(k_Player, k_Pack));
            Assert.AreEqual(NightItemKind.DriedTobacco, factory.GetHeld(k_Player).Kind);
            Assert.IsFalse(factory.TryGiveToHands(2, NightItem.Empty));
        }

        [Test]
        public void TakeHeldOnlyTakesTheRightKind()
        {
            var factory = new BackRoomFactory();
            factory.Interact(k_Player, FactoryTarget.TobaccoShelf);

            Assert.IsFalse(factory.TryTakeHeld(k_Player, NightItemKind.Pack, out var item));
            Assert.IsTrue(item.IsEmpty);
            Assert.AreEqual(NightItemKind.DriedTobacco, factory.GetHeld(k_Player).Kind);
        }

        [Test]
        public void TakeHeldEmptiesTheHands()
        {
            var factory = new BackRoomFactory();
            factory.TryGiveToHands(k_Player, k_Pack);
            var changes = 0;
            factory.Changed += () => changes++;

            Assert.IsTrue(factory.TryTakeHeld(k_Player, NightItemKind.Pack, out var item));
            Assert.AreEqual(k_Pack, item);
            Assert.IsTrue(factory.GetHeld(k_Player).IsEmpty);
            Assert.AreEqual(1, changes);
            Assert.IsFalse(factory.TryTakeHeld(k_Player, NightItemKind.Pack, out _), "nothing left to take");
        }
    }
}
