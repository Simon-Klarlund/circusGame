using CircusGame.Night;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class ShowShelfTests
    {
        static NightItem Pack(Additive additive, int quality) => new NightItem(NightItemKind.Pack, additive, quality, PackHolder.CigarettesPerPack);

        [Test]
        public void OnlyPacksFit()
        {
            var shelf = new ShowShelf();
            Assert.IsFalse(shelf.TryPut(new NightItem(NightItemKind.Cigarette, Additive.Cherry, 60)));
            Assert.IsFalse(shelf.TryPut(NightItem.Empty));
            Assert.IsTrue(shelf.TryPut(Pack(Additive.Cherry, 60)));
            Assert.AreEqual(1, shelf.Count);
        }

        [Test]
        public void HoldsSixPacks()
        {
            var shelf = new ShowShelf();
            Assert.AreEqual(ShowShelf.DefaultCapacity, shelf.Capacity);
            for (var i = 0; i < ShowShelf.DefaultCapacity; i++)
            {
                Assert.IsTrue(shelf.TryPut(Pack(Additive.Chili, 40 + i)));
            }

            Assert.IsTrue(shelf.IsFull);
            Assert.IsFalse(shelf.TryPut(Pack(Additive.Chili, 50)));
            Assert.AreEqual(ShelfAction.Full, shelf.Plan(false, false, false, Pack(Additive.None, 50)));
        }

        [Test]
        public void TakeDownGivesTheNewestBack()
        {
            var shelf = new ShowShelf();
            shelf.TryPut(Pack(Additive.Cherry, 60));
            shelf.TryPut(Pack(Additive.Chili, 70));
            Assert.AreEqual(Pack(Additive.Chili, 70), shelf.PackFor(ShelfAction.TakeDown));
            Assert.IsTrue(shelf.TryTakeLast(out var pack));
            Assert.AreEqual(Additive.Chili, pack.Additive);
            Assert.AreEqual(1, shelf.Count);
        }

        [Test]
        public void PerformerStepsThroughTheShelf()
        {
            var shelf = new ShowShelf();
            var cherry = Pack(Additive.Cherry, 60);
            var wizard = Pack(Additive.WizardDust, 80);
            shelf.TryPut(cherry);
            shelf.TryPut(wizard);

            Assert.AreEqual(cherry, shelf.PackFor(ShelfAction.ChooseForShow));
            Assert.IsTrue(shelf.TryCycle(NightItem.Empty, out var first));
            Assert.AreEqual(cherry, first);
            Assert.AreEqual(1, shelf.Count);

            // Pressing again puts the cherry pack back and hands out the next one.
            Assert.IsTrue(shelf.TryCycle(first, out var second));
            Assert.AreEqual(wizard, second);
            Assert.AreEqual(1, shelf.Count);
            Assert.AreEqual(cherry, shelf.Packs[0]);
        }

        [Test]
        public void CycleOnEmptyShelfDoesNothing()
        {
            var shelf = new ShowShelf();
            Assert.IsFalse(shelf.TryCycle(Pack(Additive.Cherry, 60), out var next));
            Assert.IsTrue(next.IsEmpty);
            Assert.AreEqual(0, shelf.Count);
        }

        [Test]
        public void ReturnIgnoresCapacitySoNoPackIsLost()
        {
            var shelf = new ShowShelf(1);
            shelf.TryPut(Pack(Additive.Cherry, 60));
            shelf.Return(Pack(Additive.Chili, 60));
            Assert.AreEqual(2, shelf.Count);
            shelf.Return(new NightItem(NightItemKind.Cigarette, Additive.Chili, 60));
            Assert.AreEqual(2, shelf.Count);
        }

        [Test]
        public void PlanForPlayersOutsideTheShow()
        {
            var shelf = new ShowShelf();
            Assert.AreEqual(ShelfAction.Empty, shelf.Plan(false, false, false, NightItem.Empty));
            Assert.AreEqual(ShelfAction.Put, shelf.Plan(false, false, false, Pack(Additive.Cherry, 60)));
            Assert.AreEqual(ShelfAction.None, shelf.Plan(false, false, false, new NightItem(NightItemKind.DriedTobacco, Additive.None, 60)));
            shelf.TryPut(Pack(Additive.Cherry, 60));
            Assert.AreEqual(ShelfAction.TakeDown, shelf.Plan(false, false, false, NightItem.Empty));
        }

        [Test]
        public void PlanForPerformersInTheShow()
        {
            var shelf = new ShowShelf();
            Assert.AreEqual(ShelfAction.Empty, shelf.Plan(true, true, false, NightItem.Empty));
            shelf.TryPut(Pack(Additive.Cherry, 60));
            Assert.AreEqual(ShelfAction.ChooseForShow, shelf.Plan(true, true, false, Pack(Additive.Chili, 60)));
            Assert.AreEqual(ShelfAction.AlreadySmoked, shelf.Plan(true, true, true, NightItem.Empty));
            Assert.AreEqual(ShelfAction.None, shelf.Plan(true, false, false, NightItem.Empty));
        }

        [Test]
        public void LoadKeepsOnlyPacksAndRaisesChanged()
        {
            var shelf = new ShowShelf();
            var changed = 0;
            shelf.Changed += () => changed++;
            shelf.Load(new[] { Pack(Additive.Cherry, 60), new NightItem(NightItemKind.Blend, Additive.Chili, 60, 3) });
            Assert.AreEqual(1, shelf.Count);
            Assert.AreEqual(1, changed);
            shelf.Load(null);
            Assert.AreEqual(0, shelf.Count);
        }
    }
}
