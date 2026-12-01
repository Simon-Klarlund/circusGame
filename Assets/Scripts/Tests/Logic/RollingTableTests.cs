using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class RollingTableTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;

        /// <summary>A factory with a cherry blend (quality 90, 10 portions) on the rolling table and one tobacco left.</summary>
        static BackRoomFactory WithBlendOnTable(int papers = 20)
        {
            var factory = new BackRoomFactory(2, papers);
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            for (var i = 0; i < BlendCalculator.SweetSpot(Additive.Cherry); i++)
            {
                factory.Interact(k_Host, FactoryTarget.CherryJar);
            }

            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            Assert.AreEqual(FactoryAction.PutBlendOnRollingTable, factory.Interact(k_Host, FactoryTarget.RollingTable));
            return factory;
        }

        [Test]
        public void RollingStartsOnTheClientAndChangesNothingOnTheHost()
        {
            var factory = WithBlendOnTable();
            var changes = 0;
            factory.Changed += () => changes++;

            Assert.AreEqual(FactoryAction.StartRolling, factory.Interact(k_Client, FactoryTarget.RollingTable));
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void AGoodRollGoesIntoThePackHolder()
        {
            var factory = WithBlendOnTable();

            Assert.AreEqual(RollOutcome.TopQuality, factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.None));

            Assert.AreEqual(19, factory.PaperStock);
            Assert.AreEqual(9, factory.RollingBlend.Count);
            Assert.AreEqual(1, factory.PackHolder.Count);
            Assert.AreEqual(Additive.Cherry, factory.PackHolder.Additive);
            Assert.IsTrue(factory.GetHeld(k_Client).IsEmpty);
            Assert.AreEqual(1, factory.CigarettesRolled);
        }

        [Test]
        public void ABadRollFallsApartAndIsCounted()
        {
            var factory = WithBlendOnTable();

            Assert.AreEqual(RollOutcome.FellApart, factory.SubmitRoll(k_Client, 0.16f, 0f, RollFailure.None));

            Assert.AreEqual(0, factory.PackHolder.Count);
            Assert.AreEqual(1, factory.CigarettesFellApart);
            Assert.AreEqual(9, factory.RollingBlend.Count);
        }

        [Test]
        public void ATornPaperCostsOnlyThePaper()
        {
            var factory = WithBlendOnTable();

            Assert.AreEqual(RollOutcome.Torn, factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.Torn));

            Assert.AreEqual(19, factory.PaperStock);
            Assert.AreEqual(10, factory.RollingBlend.Count);
        }

        [Test]
        public void CancellingCostsNothing()
        {
            var factory = WithBlendOnTable();

            Assert.AreEqual(RollOutcome.Cancelled, factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.Cancelled));

            Assert.AreEqual(20, factory.PaperStock);
            Assert.AreEqual(10, factory.RollingBlend.Count);
        }

        [Test]
        public void NoRollWithoutBlendPaperOrFreeHands()
        {
            Assert.AreEqual(RollOutcome.Rejected, new BackRoomFactory(1, 20).SubmitRoll(k_Host, 0.6f, 1f, RollFailure.None));
            Assert.AreEqual(RollOutcome.Rejected, WithBlendOnTable(0).SubmitRoll(k_Host, 0.6f, 1f, RollFailure.None));

            var factory = WithBlendOnTable();
            factory.Interact(k_Host, FactoryTarget.TobaccoShelf);
            Assert.AreEqual(RollOutcome.Rejected, factory.SubmitRoll(k_Host, 0.6f, 1f, RollFailure.None), "hands full");
        }

        [Test]
        public void TenRollsMakeAPackAndUseUpTheBlend()
        {
            var factory = WithBlendOnTable();
            for (var i = 0; i < PackHolder.CigarettesPerPack; i++)
            {
                factory.SubmitRoll(k_Client, 0.6f, i % 2 == 0 ? 1f : 0.5f, RollFailure.None);
            }

            Assert.IsTrue(factory.RollingBlend.IsEmpty, "one blend is one pack");
            Assert.IsTrue(factory.PackHolder.IsFull);
            Assert.AreEqual(FactoryAction.TakePack, factory.Interact(k_Client, FactoryTarget.PackHolder));

            var pack = factory.GetHeld(k_Client);
            Assert.AreEqual(NightItemKind.Pack, pack.Kind);
            Assert.AreEqual(PackHolder.CigarettesPerPack, pack.Count);
            Assert.AreEqual(Additive.Cherry, pack.Additive);

            // Average of 98 and 78 (blend 90: 22.5 + 35 + 40 or 20).
            Assert.AreEqual(88, pack.Quality);
            Assert.AreEqual(0, factory.PackHolder.Count);
        }

        [Test]
        public void ACigaretteOfAnotherBlendStaysInTheHand()
        {
            var factory = WithBlendOnTable();
            factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.None);

            var holder = factory.PackHolder;
            Assert.IsFalse(holder.CanAdd(new NightItem(NightItemKind.Cigarette, Additive.Chili, 50)));
            Assert.IsTrue(holder.CanAdd(new NightItem(NightItemKind.Cigarette, Additive.Cherry, 50)));
        }

        [Test]
        public void APartialPackCanBeTakenOutSoAnotherBlendFits()
        {
            var factory = WithBlendOnTable();
            for (var i = 0; i < 4; i++)
            {
                factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.None);
            }

            Assert.AreEqual(FactoryAction.TakePack, factory.Interact(k_Client, FactoryTarget.PackHolder));

            var pack = factory.GetHeld(k_Client);
            Assert.AreEqual(NightItemKind.Pack, pack.Kind);
            Assert.AreEqual(4, pack.Count);
            Assert.AreEqual(0, factory.PackHolder.Count);
            Assert.IsTrue(factory.PackHolder.CanAdd(new NightItem(NightItemKind.Cigarette, Additive.Chili, 50)));
        }

        [Test]
        public void AnEmptyPackHolderHasNothingToTake()
        {
            var factory = WithBlendOnTable();

            Assert.AreEqual(FactoryAction.None, factory.Interact(k_Client, FactoryTarget.PackHolder));
        }

        [Test]
        public void WithRollStartsRequiredARollNeedsAStartAndTime()
        {
            var factory = WithBlendOnTable();
            factory.RequireRollStart = true;

            Assert.AreEqual(RollOutcome.Rejected, factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.None), "never started");

            Assert.AreEqual(FactoryAction.StartRolling, factory.Interact(k_Client, FactoryTarget.RollingTable));
            Assert.AreEqual(RollOutcome.Rejected, factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.None), "too fast");

            factory.Tick(BackRoomFactory.MinRollSeconds, new System.Random(1));
            Assert.AreNotEqual(RollOutcome.Rejected, factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.None));
            Assert.AreEqual(1, factory.PackHolder.Count);

            factory.Tick(BackRoomFactory.MinRollSeconds, new System.Random(1));
            Assert.AreEqual(RollOutcome.Rejected, factory.SubmitRoll(k_Client, 0.6f, 1f, RollFailure.None), "one roll per start");
        }

        [Test]
        public void WithRollStartsRequiredAQuickTearIsAccepted()
        {
            var factory = WithBlendOnTable();
            factory.RequireRollStart = true;
            factory.Interact(k_Client, FactoryTarget.RollingTable);

            Assert.AreEqual(RollOutcome.Torn, factory.SubmitRoll(k_Client, 0.3f, 1f, RollFailure.Torn));
        }

        [Test]
        public void OutOfPaperTheBlendCanBeTakenBack()
        {
            var factory = WithBlendOnTable(0);

            Assert.AreEqual(FactoryAction.TakeBlendFromRollingTable, factory.Interact(k_Client, FactoryTarget.RollingTable));
            Assert.AreEqual(NightItemKind.Blend, factory.GetHeld(k_Client).Kind);
            Assert.IsTrue(factory.RollingBlend.IsEmpty);
        }
    }
}
