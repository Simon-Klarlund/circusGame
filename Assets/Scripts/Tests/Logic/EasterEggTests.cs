using CircusGame.EasterEggs;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class EasterEggTests
    {
        static NightItem Pack(int quality) => new NightItem(NightItemKind.Pack, Additive.None, quality, 10);

        static void Press(PressurePlate plate)
        {
            for (var i = 0; i < 20; i++)
            {
                plate.Tick(0.25f, true);
            }
        }

        [Test]
        public void NightDoorOnlyOpensAtNight()
        {
            var rules = new EasterEggRules();
            Assert.AreEqual(EasterEggResult.DoorLockedByDay, rules.TryKnock(1, EasterEggHouse.NightDoor, false, NightItem.Empty));
            Assert.IsFalse(rules.HasClaimed(1, EasterEggHouse.NightDoor));
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(1, EasterEggHouse.NightDoor, true, NightItem.Empty));
        }

        [Test]
        public void EachHouseGivesOncePerPlayer()
        {
            var rules = new EasterEggRules();
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(1, EasterEggHouse.NightDoor, true, NightItem.Empty));
            Assert.AreEqual(EasterEggResult.AlreadyClaimed, rules.TryKnock(1, EasterEggHouse.NightDoor, true, NightItem.Empty));
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(2, EasterEggHouse.NightDoor, true, NightItem.Empty), "another player still gets theirs");
        }

        [Test]
        public void ClaimsAreSeparatePerHouse()
        {
            var rules = new EasterEggRules();
            Press(rules.Plate);
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(1, EasterEggHouse.NightDoor, true, NightItem.Empty));
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(1, EasterEggHouse.HiddenPlate, false, NightItem.Empty));
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(1, EasterEggHouse.FortuneTeller, false, Pack(90)));
        }

        [Test]
        public void HatchStaysShutUntilThePlateHasBeenStoodOn()
        {
            var rules = new EasterEggRules();
            Assert.AreEqual(EasterEggResult.HatchShut, rules.TryKnock(1, EasterEggHouse.HiddenPlate, true, NightItem.Empty));
            Press(rules.Plate);
            Assert.IsTrue(rules.Plate.IsOpen);
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(1, EasterEggHouse.HiddenPlate, true, NightItem.Empty));
        }

        [Test]
        public void OpenHatchIsOpenForTheWholeCrew()
        {
            var rules = new EasterEggRules();
            Press(rules.Plate);
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(3, EasterEggHouse.HiddenPlate, false, NightItem.Empty));
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(4, EasterEggHouse.HiddenPlate, false, NightItem.Empty));
        }

        [Test]
        public void PlateOpensAfterEnoughSecondsAndTickReportsItOnce()
        {
            var plate = new PressurePlate();
            Assert.IsFalse(plate.Tick(EasterEggTuning.PlateSecondsToOpen * 0.5f, true));
            Assert.IsFalse(plate.IsOpen);
            Assert.IsTrue(plate.Tick(EasterEggTuning.PlateSecondsToOpen, true));
            Assert.IsTrue(plate.IsOpen);
            Assert.IsFalse(plate.Tick(1f, true), "the click happens only once");
        }

        [Test]
        public void PlateDrainsWhenNobodyStandsOnIt()
        {
            var plate = new PressurePlate();
            plate.Tick(1f, true);
            Assert.AreEqual(1f, plate.Progress, 0.001f);
            plate.Tick(0.25f, false);
            Assert.AreEqual(1f - 0.25f * EasterEggTuning.PlateDrainFactor, plate.Progress, 0.001f);
            plate.Tick(10f, false);
            Assert.AreEqual(0f, plate.Progress, 0.001f);
            Assert.IsFalse(plate.IsOpen);
        }

        [Test]
        public void QuickWalkOverThePlateDoesNotOpenIt()
        {
            var plate = new PressurePlate();
            for (var i = 0; i < 10; i++)
            {
                plate.Tick(0.5f, true);
                plate.Tick(1.5f, false);
            }

            Assert.IsFalse(plate.IsOpen);
        }

        [Test]
        public void OpenPlateNeverClosesAndCanBeLoadedOnAClient()
        {
            var plate = new PressurePlate();
            plate.Load(true);
            plate.Tick(30f, false);
            Assert.IsTrue(plate.IsOpen);
            plate.Reset();
            Assert.IsFalse(plate.IsOpen);
            Assert.AreEqual(0f, plate.Progress);
        }

        [Test]
        public void FortuneTellerWantsATopQualityPack()
        {
            var rules = new EasterEggRules();
            Assert.AreEqual(EasterEggResult.NoPack, rules.TryKnock(1, EasterEggHouse.FortuneTeller, false, NightItem.Empty));
            Assert.AreEqual(EasterEggResult.NoPack, rules.TryKnock(1, EasterEggHouse.FortuneTeller, false,
                new NightItem(NightItemKind.Cigarette, Additive.None, 95)));
            Assert.AreEqual(EasterEggResult.PackTooPoor, rules.TryKnock(1, EasterEggHouse.FortuneTeller, false, Pack(EasterEggTuning.MinPackQuality - 1)));
            Assert.IsFalse(rules.HasClaimed(1, EasterEggHouse.FortuneTeller), "a refused pack costs nothing and claims nothing");
            Assert.AreEqual(EasterEggResult.Granted, rules.TryKnock(1, EasterEggHouse.FortuneTeller, false, Pack(EasterEggTuning.MinPackQuality)));
        }

        [Test]
        public void FortuneTellerLimitIsTheShowsTopQualityLine()
        {
            Assert.IsTrue(RollQuality.IsTopQuality(EasterEggTuning.MinPackQuality));
            Assert.IsFalse(RollQuality.IsTopQuality(EasterEggTuning.MinPackQuality - 1));
        }

        [Test]
        public void ForgetAndResetClearClaims()
        {
            var rules = new EasterEggRules();
            rules.TryKnock(1, EasterEggHouse.NightDoor, true, NightItem.Empty);
            rules.TryKnock(2, EasterEggHouse.NightDoor, true, NightItem.Empty);
            rules.Forget(1);
            Assert.IsFalse(rules.HasClaimed(1, EasterEggHouse.NightDoor));
            Assert.IsTrue(rules.HasClaimed(2, EasterEggHouse.NightDoor));
            Press(rules.Plate);
            rules.Reset();
            Assert.IsFalse(rules.HasClaimed(2, EasterEggHouse.NightDoor));
            Assert.IsFalse(rules.Plate.IsOpen);
        }

        [Test]
        public void EveryHouseAndResultHasAnEnglishLine()
        {
            foreach (EasterEggHouse house in System.Enum.GetValues(typeof(EasterEggHouse)))
            {
                Assert.IsNotEmpty(EasterEggLines.Name(house));
                Assert.IsNotEmpty(EasterEggLines.Prompt(house));
                foreach (EasterEggResult result in System.Enum.GetValues(typeof(EasterEggResult)))
                {
                    Assert.IsNotEmpty(EasterEggLines.For(house, result));
                }
            }
        }
    }
}
