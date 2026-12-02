using CircusGame.Night;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TobaccoGrowingTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;

        static BackRoomFactory Open()
        {
            var factory = new BackRoomFactory();
            factory.UnlockExpansion(Expansion.BigTopRoom);
            return factory;
        }

        static void PlantAndGrow(BackRoomFactory factory, FactoryTarget box, bool water, float seconds)
        {
            factory.Interact(k_Host, FactoryTarget.SeedTray);
            Assert.AreEqual(FactoryAction.PlantSeed, factory.Interact(k_Host, box));
            if (water)
            {
                Assert.AreEqual(FactoryAction.WaterPlant, factory.Interact(k_Host, box));
            }

            factory.Tick(seconds, new System.Random(1));
        }

        [Test]
        public void SeedsComeFromTheTrayAndCanBeDropped()
        {
            var factory = Open();

            Assert.AreEqual(FactoryAction.TakeSeed, factory.Interact(k_Host, FactoryTarget.SeedTray));
            Assert.AreEqual(NightItemKind.Seed, factory.GetHeld(k_Host).Kind);
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.SeedTray));

            Assert.AreEqual(FactoryAction.Drop, factory.Interact(k_Host, FactoryTarget.Hands));
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
            Assert.AreEqual(0, factory.Workbench.Count);
        }

        [Test]
        public void PlantingNeedsASeedAndAnEmptyBox()
        {
            var factory = Open();

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.PlantBox1));
            factory.Interact(k_Host, FactoryTarget.SeedTray);
            Assert.AreEqual(FactoryAction.PlantSeed, factory.Interact(k_Host, FactoryTarget.PlantBox1));
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
            Assert.AreEqual(PlantState.Growing, factory.PlantBoxes[0].State);

            factory.Interact(k_Client, FactoryTarget.SeedTray);
            Assert.AreEqual(FactoryAction.WaterPlant, factory.Plan(k_Client, FactoryTarget.PlantBox1), "A growing box can only be watered");
            Assert.AreEqual(FactoryAction.PlantSeed, factory.Plan(k_Client, FactoryTarget.PlantBox2));
        }

        [Test]
        public void WateredPlantGrowsInSixMinutesAndGivesBundles()
        {
            var factory = Open();
            PlantAndGrow(factory, FactoryTarget.PlantBox1, true, GrowTuning.GrowSeconds);

            var box = factory.PlantBoxes[0];
            Assert.AreEqual(PlantState.Ready, box.State);
            Assert.AreEqual(3, box.Stage);
            Assert.AreEqual(FactoryAction.HarvestPlant, factory.Interact(k_Host, FactoryTarget.PlantBox1));

            var leaves = factory.GetHeld(k_Host);
            Assert.AreEqual(NightItemKind.FreshLeaves, leaves.Kind);
            Assert.AreEqual(GrowTuning.BundlesPerHarvest, leaves.Count);
            Assert.AreEqual(GrowTuning.QualityOnTimeWater, leaves.Quality);
            Assert.AreEqual(PlantState.Empty, box.State);
        }

        [Test]
        public void UnwateredPlantGrowsAtHalfSpeed()
        {
            var factory = Open();
            PlantAndGrow(factory, FactoryTarget.PlantBox1, false, GrowTuning.GrowSeconds);

            Assert.AreEqual(PlantState.Growing, factory.PlantBoxes[0].State);
            Assert.AreEqual(50, factory.PlantBoxes[0].Percent);

            factory.Tick(GrowTuning.GrowSeconds, new System.Random(1));
            Assert.AreEqual(PlantState.Ready, factory.PlantBoxes[0].State);
            Assert.AreEqual(FactoryAction.HarvestPlant, factory.Interact(k_Host, FactoryTarget.PlantBox1));
            Assert.AreEqual(GrowTuning.QualityNeglected, factory.GetHeld(k_Host).Quality);
        }

        [Test]
        public void WateringOnTimeBeatsWateringLateBeatsNeverWatering()
        {
            var box = new PlantBox();
            box.Plant();
            Assert.IsTrue(box.TryWater());
            Assert.AreEqual(WaterCare.OnTime, box.Water);
            Assert.IsFalse(box.TryWater(), "Only one watering");

            var late = new PlantBox();
            late.Plant();
            late.Tick(GrowTuning.WaterWindowSeconds * 4f);
            late.TryWater();
            Assert.AreEqual(WaterCare.Late, late.Water);

            Assert.Greater(GrowTuning.QualityOnTimeWater, GrowTuning.QualityLateWater);
            Assert.Greater(GrowTuning.QualityLateWater, GrowTuning.QualityNeglected);
        }

        [Test]
        public void PlantsOnlyGrowWhileTheFactoryIsOpen()
        {
            var factory = Open();
            PlantAndGrow(factory, FactoryTarget.PlantBox1, true, 10f);
            var before = factory.PlantBoxes[0].Percent;

            factory.SetNight(false);
            factory.Tick(120f, new System.Random(1));
            Assert.AreEqual(before, factory.PlantBoxes[0].Percent);
        }

        [Test]
        public void HarvestNeedsFreeHands()
        {
            var factory = Open();
            PlantAndGrow(factory, FactoryTarget.PlantBox1, true, GrowTuning.GrowSeconds);
            factory.Interact(k_Host, FactoryTarget.SeedTray);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.PlantBox1));
        }

        [Test]
        public void FullLoopGivesDriedTobaccoThatFeedsTheBowl()
        {
            var factory = Open();
            PlantAndGrow(factory, FactoryTarget.PlantBox1, true, GrowTuning.GrowSeconds);
            factory.Interact(k_Host, FactoryTarget.PlantBox1);

            // Hang the three bundles one by one; the leftover stays in the hands.
            Assert.AreEqual(FactoryAction.HangLeaves, factory.Interact(k_Host, FactoryTarget.DryingRack));
            Assert.AreEqual(2, factory.GetHeld(k_Host).Count);
            factory.Interact(k_Host, FactoryTarget.DryingRack);
            factory.Interact(k_Host, FactoryTarget.DryingRack);
            Assert.IsTrue(factory.GetHeld(k_Host).IsEmpty);
            Assert.AreEqual(GrowTuning.DryingHooks - 3, factory.Rack.FreeHookCount);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.DryingRack), "Not dry yet");
            factory.Tick(GrowTuning.DrySeconds, new System.Random(1));
            Assert.AreEqual(FactoryAction.TakeDried, factory.Interact(k_Host, FactoryTarget.DryingRack));

            var dried = factory.GetHeld(k_Host);
            Assert.AreEqual(NightItemKind.DriedTobacco, dried.Kind);
            Assert.AreEqual(GrowTuning.QualityOnTimeWater, dried.Quality);
            Assert.Greater(dried.Quality, BackRoomFactory.StartingTobaccoQuality);

            Assert.AreEqual(FactoryAction.PutTobaccoInBowl, factory.Interact(k_Host, FactoryTarget.BlendBowl));
        }

        [Test]
        public void LeavesHungTooLongTurnBrittleAndLoseQuality()
        {
            var rack = new DryingRack();
            rack.TryHang(80);

            rack.Tick(GrowTuning.DrySeconds + 1f);
            Assert.AreEqual(HookState.Dried, rack.StateOf(0));

            rack.Tick(GrowTuning.CrispAfterSeconds);
            Assert.AreEqual(HookState.Crisp, rack.StateOf(0));

            var dried = rack.TakeFinished();
            Assert.AreEqual(NightItemKind.DriedTobacco, dried.Kind);
            Assert.AreEqual(80 - GrowTuning.CrispQualityPenalty, dried.Quality);
            Assert.AreEqual(HookState.Empty, rack.StateOf(0));
        }

        [Test]
        public void RackHasSixHooks()
        {
            var rack = new DryingRack();
            for (var i = 0; i < GrowTuning.DryingHooks; i++)
            {
                Assert.IsTrue(rack.TryHang(50));
            }

            Assert.IsFalse(rack.TryHang(50));
            Assert.IsFalse(rack.HasFreeHook);
        }

        [Test]
        public void HomeGrownTobaccoNeverGoesBackOnTheShelf()
        {
            var factory = Open();
            var grown = new NightItem(NightItemKind.DriedTobacco, Additive.None, 80);
            factory.TryGiveToHands(k_Host, grown);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual(FactoryAction.Drop, factory.Interact(k_Host, FactoryTarget.Hands));
            Assert.AreEqual(BackRoomFactory.StartingTobacco, factory.TobaccoStock);
            Assert.AreEqual(grown, factory.Workbench[0]);
        }

        [Test]
        public void StarterTobaccoStillWorksLikeBefore()
        {
            var factory = Open();

            Assert.AreEqual(FactoryAction.TakeTobacco, factory.Interact(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual(FactoryAction.ReturnTobacco, factory.Interact(k_Host, FactoryTarget.TobaccoShelf));
            Assert.AreEqual(BackRoomFactory.StartingTobacco, factory.TobaccoStock);
        }

        [Test]
        public void StationsAreClosedByDay()
        {
            var factory = Open();
            factory.SetNight(false);

            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.SeedTray));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.DryingRack));
        }

        [Test]
        public void ClientMirrorLoadsPlantAndHookState()
        {
            var box = new PlantBox();
            box.Load(PlantState.Growing, WaterCare.OnTime, 40);
            Assert.AreEqual(40, box.Percent);
            Assert.AreEqual(WaterCare.OnTime, box.Water);
            Assert.AreEqual(1, box.Stage);

            box.Load(PlantState.Ready, WaterCare.Late, 100);
            Assert.AreEqual(3, box.Stage);
            Assert.AreEqual(GrowTuning.QualityLateWater, box.LeafQuality);

            var rack = new DryingRack();
            rack.Load(2, HookState.Crisp, 70, 100);
            Assert.AreEqual(HookState.Crisp, rack.StateOf(2));
            Assert.AreEqual(70, rack.LeafQualityOf(2));
            Assert.AreEqual(2, rack.FinishedHook());
        }

        [Test]
        public void TickReportsVisibleChangesOnly()
        {
            var box = new PlantBox();
            box.Plant();
            box.TryWater();

            Assert.IsFalse(box.Tick(0.1f));
            Assert.IsTrue(box.Tick(GrowTuning.GrowSeconds / 100f));
        }

        [Test]
        public void FreshLeavesAreIllegalToCarry()
        {
            Assert.IsTrue(PoliceRules.IsIllegal(new NightItem(NightItemKind.FreshLeaves, Additive.None, 50, 3)));
            Assert.IsFalse(PoliceRules.IsIllegal(new NightItem(NightItemKind.Seed)));
        }
    }
}
