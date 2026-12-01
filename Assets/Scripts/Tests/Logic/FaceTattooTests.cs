using System;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class FaceTattooTests
    {
        [Test]
        public void TattooUsesTheLastByteAndKeepsTheOthers()
        {
            var extras = AppearanceExtras.None.WithAccessory(Accessory.GoldEarring).WithHat(Hat.Fez).WithFaceTattoo(FaceTattoo.Anchor);

            Assert.AreEqual(FaceTattoo.Anchor, extras.FaceTattoo);
            Assert.AreEqual(Accessory.GoldEarring, extras.Accessory);
            Assert.AreEqual(Hat.Fez, extras.Hat);
            Assert.AreEqual((ulong)FaceTattoo.Anchor, extras.Packed >> 56);
            Assert.AreEqual(extras, AppearanceExtras.FromPacked(extras.Packed));
        }

        [Test]
        public void OldLooksHaveNoTattoo()
        {
            Assert.AreEqual(FaceTattoo.None, AppearanceExtras.None.FaceTattoo);
            Assert.AreEqual(FaceTattoo.None, AppearanceExtras.FromPacked(0x0006_0105_0403_0102UL).FaceTattoo);
        }

        [Test]
        public void ATattooIsNotDressingUp()
        {
            Assert.IsFalse(AppearanceExtras.None.WithFaceTattoo(FaceTattoo.Teardrop).IsDressedUp);
        }

        [Test]
        public void RandomLooksNeverGetATattoo()
        {
            var random = new Random(3);
            for (var i = 0; i < 200; i++)
            {
                Assert.AreEqual(FaceTattoo.None, AppearanceExtras.Random(random).FaceTattoo);
            }
        }

        [Test]
        public void EveryDesignHasAName()
        {
            Assert.AreEqual(AppearanceExtras.FaceTattooCount, FaceTattooTexts.Names.Length);
            Assert.AreEqual(AppearanceExtras.FaceTattooCount, Enum.GetValues(typeof(FaceTattoo)).Length);
            Assert.AreEqual("None", FaceTattooTexts.Name((FaceTattoo)99));
        }

        [Test]
        public void FirstLookSetsTheTattooThePlayerArrivedWith()
        {
            var ledger = new FaceTattooLedger();
            Assert.AreEqual(FaceTattoo.Teardrop, ledger.Accept(1, FaceTattoo.Teardrop), "saved from an earlier jail stay");
            Assert.AreEqual(FaceTattoo.Teardrop, ledger.Accept(1, FaceTattoo.Teardrop));
            Assert.AreEqual(FaceTattoo.None, ledger.Accept(1, FaceTattoo.Anchor), "can't swap it in the wardrobe");
        }

        [Test]
        public void TakingItOffIsAlwaysAllowed()
        {
            var ledger = new FaceTattooLedger();
            ledger.Accept(1, FaceTattoo.ThreeDots);
            Assert.AreEqual(FaceTattoo.None, ledger.Accept(1, FaceTattoo.None));
            Assert.AreEqual(FaceTattoo.ThreeDots, ledger.AllowedFor(1), "a late look can't lock the player out of it");
        }

        [Test]
        public void APlayerWithoutATattooCantAddOne()
        {
            var ledger = new FaceTattooLedger();
            ledger.Accept(1, FaceTattoo.None);
            Assert.AreEqual(FaceTattoo.None, ledger.Accept(1, FaceTattoo.Lightning));
        }

        [Test]
        public void TheHostGrantLetsThePlayerWearTheNewOne()
        {
            var ledger = new FaceTattooLedger();
            ledger.Accept(1, FaceTattoo.Teardrop);
            ledger.Grant(1, FaceTattoo.CheekStar);

            Assert.AreEqual(FaceTattoo.None, ledger.Accept(1, FaceTattoo.None), "a look sent before the owner heard about it");
            Assert.AreEqual(FaceTattoo.CheekStar, ledger.Accept(1, FaceTattoo.CheekStar));
            Assert.AreEqual(FaceTattoo.None, ledger.Accept(1, FaceTattoo.Teardrop), "the old one is gone");
        }

        [Test]
        public void ForgottenPlayersStartFresh()
        {
            var ledger = new FaceTattooLedger();
            ledger.Accept(1, FaceTattoo.None);
            ledger.Forget(1);
            Assert.AreEqual(FaceTattoo.Anchor, ledger.Accept(1, FaceTattoo.Anchor));
        }

        [Test]
        public void UnknownValuesBecomeNone()
        {
            var ledger = new FaceTattooLedger();
            Assert.AreEqual(FaceTattoo.None, ledger.Accept(1, (FaceTattoo)200));
        }
    }
}
