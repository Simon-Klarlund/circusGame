using System;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class AppearanceExtrasTests
    {
        [Test]
        public void NoneIsZeroSoOldSavesLoadUnchanged()
        {
            Assert.AreEqual(0UL, AppearanceExtras.None.Packed);
            Assert.AreEqual(Hat.None, AppearanceExtras.None.Hat);
            Assert.AreEqual(Accessory.None, AppearanceExtras.None.Accessory);
            Assert.AreEqual(FacePaint.None, AppearanceExtras.None.Paint);
            Assert.AreEqual(Costume.Everyday, AppearanceExtras.None.Costume);
            Assert.IsFalse(AppearanceExtras.None.IsDressedUp);
        }

        [Test]
        public void EachFieldKeepsItsOwnByte()
        {
            var extras = AppearanceExtras.None
                .WithPaint(FacePaint.StarAroundEye)
                .WithPaintColor(3)
                .WithCostume(Costume.SequinVest)
                .WithCostumeColor(5);

            Assert.AreEqual(FacePaint.StarAroundEye, extras.Paint);
            Assert.AreEqual(3, extras.PaintColor);
            Assert.AreEqual(Costume.SequinVest, extras.Costume);
            Assert.AreEqual(5, extras.CostumeColor);
            Assert.IsTrue(extras.IsDressedUp);
        }

        [Test]
        public void PackedRoundTripKeepsTheLook()
        {
            var extras = AppearanceExtras.None.WithPaint(FacePaint.TigerStripes).WithCostume(Costume.RingmasterCoat).WithCostumeColor(2);

            Assert.AreEqual(extras, AppearanceExtras.FromPacked(extras.Packed));
        }

        [Test]
        public void BadPackedDataIsClamped()
        {
            var extras = AppearanceExtras.FromPacked(ulong.MaxValue);

            Assert.AreEqual(AppearanceExtras.FacePaintCount - 1, (int)extras.Paint);
            Assert.AreEqual(AppearanceExtras.ColorCount - 1, extras.PaintColor);
            Assert.AreEqual(AppearanceExtras.CostumeCount - 1, (int)extras.Costume);
            Assert.AreEqual(AppearanceExtras.ColorCount - 1, extras.CostumeColor);
            Assert.AreEqual(AppearanceExtras.HatCount - 1, (int)extras.Hat);
            Assert.AreEqual(AppearanceExtras.ColorCount - 1, extras.HatColor);
            Assert.AreEqual(AppearanceExtras.AccessoryCount - 1, (int)extras.Accessory);
            Assert.AreEqual(AppearanceExtras.FaceTattooCount - 1, (int)extras.FaceTattoo);
        }

        [Test]
        public void HatAndAccessoryKeepTheirOwnBytes()
        {
            var extras = AppearanceExtras.None
                .WithPaint(FacePaint.Skull)
                .WithCostume(Costume.MagicianCape)
                .WithHat(Hat.TopHat)
                .WithHatColor(6)
                .WithAccessory(Accessory.Monocle);

            Assert.AreEqual(FacePaint.Skull, extras.Paint);
            Assert.AreEqual(Costume.MagicianCape, extras.Costume);
            Assert.AreEqual(Hat.TopHat, extras.Hat);
            Assert.AreEqual(6, extras.HatColor);
            Assert.AreEqual(Accessory.Monocle, extras.Accessory);
            Assert.AreEqual(extras, AppearanceExtras.FromPacked(extras.Packed));
        }

        [Test]
        public void OldThirtyTwoBitLooksMeanTheSame()
        {
            // Saved before hats existed: paint 2, paint colour 1, costume 3, costume colour 4.
            const uint old = 0x04030102u;
            var extras = AppearanceExtras.FromPacked(old);

            Assert.AreEqual(FacePaint.PierrotTear, extras.Paint);
            Assert.AreEqual(1, extras.PaintColor);
            Assert.AreEqual(Costume.SequinVest, extras.Costume);
            Assert.AreEqual(4, extras.CostumeColor);
            Assert.AreEqual(Hat.None, extras.Hat);
            Assert.AreEqual(Accessory.None, extras.Accessory);
        }

        [Test]
        public void OnlyCircusHatsCountAsDressedUp()
        {
            Assert.IsTrue(AppearanceExtras.None.WithHat(Hat.TopHat).IsDressedUp);
            Assert.IsTrue(AppearanceExtras.None.WithHat(Hat.ClownCone).IsDressedUp);
            Assert.IsFalse(AppearanceExtras.None.WithHat(Hat.FlatCap).IsDressedUp);
            Assert.IsFalse(AppearanceExtras.None.WithAccessory(Accessory.Monocle).IsDressedUp);
        }

        [Test]
        public void SettersClampOutOfRangeValues()
        {
            var extras = AppearanceExtras.None.WithPaintColor(-3).WithCostumeColor(99);

            Assert.AreEqual(0, extras.PaintColor);
            Assert.AreEqual(AppearanceExtras.ColorCount - 1, extras.CostumeColor);
        }

        [Test]
        public void RandomStaysInRange()
        {
            var random = new Random(11);
            for (var i = 0; i < 100; i++)
            {
                var extras = AppearanceExtras.Random(random);
                Assert.AreEqual(extras, AppearanceExtras.FromPacked(extras.Packed));
            }
        }

        [Test]
        public void EveryOptionHasAnEnglishName()
        {
            Assert.AreEqual(AppearanceExtras.FacePaintCount, AppearanceExtras.FacePaintNames.Length);
            Assert.AreEqual(AppearanceExtras.CostumeCount, AppearanceExtras.CostumeNames.Length);
            Assert.AreEqual(AppearanceExtras.ColorCount, AppearanceExtras.ColorNames.Length);
            Assert.AreEqual(AppearanceExtras.HatCount, AppearanceExtras.HatNames.Length);
            Assert.AreEqual(AppearanceExtras.AccessoryCount, AppearanceExtras.AccessoryNames.Length);
            Assert.AreEqual(AppearanceExtras.FacePaintCount, Enum.GetValues(typeof(FacePaint)).Length);
            Assert.AreEqual(AppearanceExtras.CostumeCount, Enum.GetValues(typeof(Costume)).Length);
            Assert.AreEqual(AppearanceExtras.HatCount, Enum.GetValues(typeof(Hat)).Length);
            Assert.AreEqual(AppearanceExtras.AccessoryCount, Enum.GetValues(typeof(Accessory)).Length);
        }
    }
}
