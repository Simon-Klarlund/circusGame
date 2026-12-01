using System.Collections.Generic;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class BackRoomFactoryTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;

        [Test]
        public void StartsWithStefansStock()
        {
            var factory = new BackRoomFactory();

            Assert.AreEqual(BackRoomFactory.StartingTobacco, factory.TobaccoStock);
            Assert.AreEqual(BackRoomFactory.StartingPapers, factory.PaperStock);
            Assert.AreEqual(0, factory.Workbench.Count);
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
        }

        [Test]
        public void TakingTobaccoFillsTheHandsAndEmptiesTheShelf()
        {
            var factory = new BackRoomFactory(1, 0);

            Assert.AreEqual(FactoryAction.TakeTobacco, factory.Interact(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual(NightItemKind.DriedTobacco, factory.GetHeld(k_Host).Kind);
            Assert.AreEqual(0, factory.TobaccoStock);

            // The second player finds the shelf empty.
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Client, FactoryTarget.TobaccoShelf));
            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Client, FactoryTarget.TobaccoShelf));
            Assert.IsTrue(factory.GetHeld(k_Client).IsEmpty);
        }

        [Test]
        public void TobaccoCanBePutBackOnTheShelf()
        {
            var factory = new BackRoomFactory(2, 0);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);

            Assert.AreEqual(FactoryAction.ReturnTobacco, factory.Interact(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual(2, factory.TobaccoStock);
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
        }

        [Test]
        public void APlayerCarriesOneThingAtATime()
        {
            var factory = new BackRoomFactory(3, 0);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Host, FactoryTarget.Workbench);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);

            // Hands full: taking from the bench is not possible, putting down is.
            Assert.AreEqual(FactoryAction.PutOnWorkbench, factory.Plan(k_Host, FactoryTarget.Workbench));
            Assert.AreEqual(1, factory.Workbench.Count);
        }

        [Test]
        public void WorkbenchHandsItemsBetweenPlayers()
        {
            var factory = new BackRoomFactory(1, 0);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);

            Assert.AreEqual(FactoryAction.PutOnWorkbench, factory.Interact(k_Host, FactoryTarget.Workbench));
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);

            Assert.AreEqual(FactoryAction.TakeFromWorkbench, factory.Interact(k_Client, FactoryTarget.Workbench));
            Assert.AreEqual(NightItemKind.DriedTobacco, factory.GetHeld(k_Client).Kind);
            Assert.AreEqual(0, factory.Workbench.Count);
        }

        [Test]
        public void WorkbenchHasALimit()
        {
            var factory = new BackRoomFactory(BackRoomFactory.WorkbenchCapacity + 1, 0);
            for (var i = 0; i < BackRoomFactory.WorkbenchCapacity; i++)
            {
                factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
                Assert.AreEqual(FactoryAction.PutOnWorkbench, factory.Interact(k_Host, FactoryTarget.Workbench));
            }

            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Host, FactoryTarget.Workbench));
            Assert.AreEqual(NightItemKind.DriedTobacco, factory.GetHeld(k_Host).Kind);
        }

        [Test]
        public void ALeavingPlayersTobaccoGoesBackOnTheShelfLikeADrop()
        {
            var factory = new BackRoomFactory(1, 0);
            factory.Interact(k_Client, FactoryTarget.TobaccoShelf);
            var changes = 0;
            factory.Changed += () => changes++;

            factory.RemovePlayer(k_Client);

            Assert.IsTrue(factory.GetHeld(k_Client).IsEmpty);
            Assert.AreEqual(1, factory.TobaccoStock);
            Assert.AreEqual(0, factory.Workbench.Count);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void ALeavingPlayersPackIsKeptEvenWhenTheWorkbenchIsFull()
        {
            var factory = new BackRoomFactory(BackRoomFactory.WorkbenchCapacity, 0);
            for (var i = 0; i < BackRoomFactory.WorkbenchCapacity; i++)
            {
                factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
                factory.Interact(k_Host, FactoryTarget.Workbench);
            }

            var pack = new NightItem(NightItemKind.Pack, Additive.Cherry, 80, PackHolder.CigarettesPerPack);
            Assert.IsTrue(factory.TryGiveToHands(k_Client, pack));

            factory.RemovePlayer(k_Client);

            Assert.AreEqual(BackRoomFactory.WorkbenchCapacity + 1, factory.Workbench.Count);
            Assert.AreEqual(pack, factory.Workbench[factory.Workbench.Count - 1]);
        }

        [Test]
        public void ChangedIsRaisedOnlyWhenSomethingHappens()
        {
            var factory = new BackRoomFactory(0, 0);
            var changes = 0;
            factory.Changed += () => changes++;

            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual(0, changes);

            factory.LoadState(false, 1, 0, new List<NightItem>(), new List<KeyValuePair<ulong, NightItem>>());
            Assert.AreEqual(1, changes);

            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void LoadStateMirrorsTheServer()
        {
            var server = new BackRoomFactory(4, 20);
            server.Interact(k_Host, FactoryTarget.TobaccoShelf);
            server.Interact(k_Client, FactoryTarget.TobaccoShelf);
            server.Interact(k_Client, FactoryTarget.Workbench);

            var mirror = new BackRoomFactory(0, 0);
            mirror.LoadState(server.ForcedOpen, server.TobaccoStock, server.PaperStock, server.Workbench, server.Hands);

            Assert.AreEqual(2, mirror.TobaccoStock);
            Assert.AreEqual(20, mirror.PaperStock);
            Assert.AreEqual(server.GetHeld(k_Host), mirror.GetHeld(k_Host));
            Assert.IsTrue(mirror.GetHeld(k_Client).IsEmpty);
            Assert.AreEqual(1, mirror.Workbench.Count);
            Assert.AreEqual(FactoryAction.TakeFromWorkbench, mirror.Plan(k_Client, FactoryTarget.Workbench));
        }

        [Test]
        public void LoadStateMirrorsTheHostsNight()
        {
            // QA #8: a client takes night or day from the host's state, not from its own clock.
            var server = new BackRoomFactory(2, 0);
            server.SetNight(false);

            var mirror = new BackRoomFactory(0, 0);
            mirror.LoadState(server.ForcedOpen, server.TobaccoStock, server.PaperStock, server.Workbench, server.Hands,
                isNight: server.IsNight);

            Assert.IsFalse(mirror.IsNight);
            Assert.IsFalse(mirror.IsOpen);
            Assert.AreEqual("The factory opens when night falls", mirror.Prompt(k_Host, FactoryTarget.TobaccoShelf));
        }

        [Test]
        public void TheFactoryIsClosedByDay()
        {
            var factory = new BackRoomFactory(2, 0);
            factory.SetNight(false);

            Assert.IsFalse(factory.IsOpen);
            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual("The factory opens when night falls", factory.Prompt(k_Host, FactoryTarget.TobaccoShelf));

            factory.SetForcedOpen(true);
            Assert.AreEqual(FactoryAction.TakeTobacco, factory.Interact(k_Host, FactoryTarget.TobaccoShelf));

            // Closed again, but what you carry can always be dropped.
            factory.SetForcedOpen(false);
            Assert.AreEqual(FactoryAction.Drop, factory.Interact(k_Host, FactoryTarget.Hands));
            factory.SetForcedOpen(true);

            factory.SetForcedOpen(false);
            factory.SetNight(true);
            Assert.IsTrue(factory.IsOpen);
        }

        [Test]
        public void SetNightOnlyRaisesChangedOnAChange()
        {
            var factory = new BackRoomFactory();
            var changes = 0;
            factory.Changed += () => changes++;

            factory.SetNight(true);
            factory.SetNight(false);
            factory.SetNight(false);

            Assert.AreEqual(1, changes);
        }

        [Test]
        public void PromptsAreEnglish()
        {
            var factory = new BackRoomFactory(5, 0);

            Assert.AreEqual("Take dried tobacco (5 left)", factory.Prompt(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual("The table is empty", factory.Prompt(k_Host, FactoryTarget.Workbench));

            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual("Put the tobacco back", factory.Prompt(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual("Put dried tobacco on the table", factory.Prompt(k_Host, FactoryTarget.Workbench));
        }

        [Test]
        public void DroppingTobaccoPutsItBackOnTheShelf()
        {
            var factory = new BackRoomFactory(2, 0);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);

            Assert.AreEqual(FactoryAction.Drop, factory.Plan(k_Host, FactoryTarget.Hands));
            Assert.AreEqual(FactoryAction.Drop, factory.Interact(k_Host, FactoryTarget.Hands));
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
            Assert.AreEqual(2, factory.TobaccoStock);
            Assert.AreEqual(0, factory.Workbench.Count);
        }

        [Test]
        public void DroppingWithEmptyHandsDoesNothing()
        {
            var factory = new BackRoomFactory();

            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Client, FactoryTarget.Hands));
            Assert.AreEqual(BackRoomFactory.StartingTobacco, factory.TobaccoStock);
        }

        [Test]
        public void DriedTobaccoHasANextStepHint()
        {
            var tobacco = new NightItem(NightItemKind.DriedTobacco, Additive.None, 60);

            Assert.IsNotEmpty(BackRoomFactory.NextStepHint(tobacco));
            Assert.IsEmpty(BackRoomFactory.NextStepHint(NightItem.Empty));
        }
    }
}
