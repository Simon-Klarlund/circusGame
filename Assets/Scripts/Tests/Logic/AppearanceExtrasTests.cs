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
            Assert.AreEqual(0u, AppearanceExtras.None.Packed);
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
            var extras = AppearanceExtras.FromPacked(uint.MaxValue);

            Assert.AreEqual(AppearanceExtras.FacePaintCount - 1, (int)extras.Paint);
            Assert.AreEqual(AppearanceExtras.ColorCount - 1, extras.PaintColor);
            Assert.AreEqual(AppearanceExtras.CostumeCount - 1, (int)extras.Costume);
            Assert.AreEqual(AppearanceExtras.ColorCount - 1, extras.CostumeColor);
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
        public void EveryOptionHasADanishName()
        {
            Assert.AreEqual(AppearanceExtras.FacePaintCount, AppearanceExtras.FacePaintNames.Length);
            Assert.AreEqual(AppearanceExtras.CostumeCount, AppearanceExtras.CostumeNames.Length);
            Assert.AreEqual(AppearanceExtras.ColorCount, AppearanceExtras.ColorNames.Length);
        }
    }
}
