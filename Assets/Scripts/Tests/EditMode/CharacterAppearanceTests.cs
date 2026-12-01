using System;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CharacterAppearanceTests
    {
        [Test]
        public void DefaultHasEverySliderInTheMiddle()
        {
            var appearance = CharacterAppearance.Default;
            for (var i = 0; i < CharacterAppearance.SliderCount; i++)
            {
                Assert.AreEqual(0.5f, appearance.Get((AppearanceSlider)i), 0.01f);
            }

            Assert.AreEqual(HairStyle.Short, appearance.Hair);
            Assert.AreEqual(FacialHair.None, appearance.Beard);
        }

        [Test]
        public void ChangingOneSliderLeavesTheOthers()
        {
            var appearance = CharacterAppearance.Default.With(AppearanceSlider.NoseSize, 1f);

            Assert.AreEqual(1f, appearance.Get(AppearanceSlider.NoseSize), 0.001f);
            Assert.AreEqual(0.5f, appearance.Get(AppearanceSlider.Weight), 0.01f);
            Assert.AreEqual(0.5f, appearance.Get(AppearanceSlider.EarSize), 0.01f);
        }

        [Test]
        public void SlidersAreClamped()
        {
            var appearance = CharacterAppearance.Default.With(AppearanceSlider.Weight, 3f).With(AppearanceSlider.EarSize, -1f);

            Assert.AreEqual(1f, appearance.Get(AppearanceSlider.Weight), 0.001f);
            Assert.AreEqual(0f, appearance.Get(AppearanceSlider.EarSize), 0.001f);
        }

        [Test]
        public void ChoicesOutOfRangeAreClamped()
        {
            var appearance = CharacterAppearance.Default.With(AppearanceChoice.HairStyle, 99).With(AppearanceChoice.SkinTone, -4);

            Assert.AreEqual(HairStyle.Ponytail, appearance.Hair);
            Assert.AreEqual(0, appearance.GetChoice(AppearanceChoice.SkinTone));
        }

        [Test]
        public void PackedRoundTripKeepsTheLook()
        {
            var appearance = CharacterAppearance.Default
                .With(AppearanceSlider.BrowAngle, 0.9f)
                .With(AppearanceChoice.FacialHair, (int)FacialHair.Beard);

            var copy = CharacterAppearance.FromPacked(appearance.PackedSliders, appearance.PackedChoices);

            Assert.AreEqual(appearance, copy);
        }

        [Test]
        public void PackedDataFromABadClientIsClamped()
        {
            var appearance = CharacterAppearance.FromPacked(ulong.MaxValue, uint.MaxValue);

            for (var i = 0; i < CharacterAppearance.ChoiceCount; i++)
            {
                var choice = (AppearanceChoice)i;
                Assert.Less(appearance.GetChoice(choice), CharacterAppearance.OptionCount(choice));
            }
        }

        [Test]
        public void SerializeRoundTrip()
        {
            var appearance = CharacterAppearance.Random(new Random(42));

            Assert.IsTrue(CharacterAppearance.TryDeserialize(appearance.Serialize(), out var copy));
            Assert.AreEqual(appearance, copy);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("2:0000000000000000:00000000")]
        [TestCase("1:XYZ0000000000000:00000000")]
        [TestCase("3:0000000000000000:00000000:00000000")]
        public void DeserializeRejectsBadTextAndGivesTheDefault(string text)
        {
            Assert.IsFalse(CharacterAppearance.TryDeserialize(text, out var appearance));
            Assert.AreEqual(CharacterAppearance.Default, appearance);
        }

        [Test]
        public void RandomStaysInRange()
        {
            var random = new Random(7);
            for (var n = 0; n < 50; n++)
            {
                var appearance = CharacterAppearance.Random(random);
                for (var i = 0; i < CharacterAppearance.ChoiceCount; i++)
                {
                    var choice = (AppearanceChoice)i;
                    Assert.Less(appearance.GetChoice(choice), CharacterAppearance.OptionCount(choice));
                }
            }
        }

        [Test]
        public void VersionOneSavesStillLoadWithoutExtras()
        {
            var old = CharacterAppearance.Default.With(AppearanceChoice.HairStyle, (int)HairStyle.Long);
            var text = $"1:{old.PackedSliders:X16}:{old.PackedChoices:X8}";

            Assert.IsTrue(CharacterAppearance.TryDeserialize(text, out var loaded));
            Assert.AreEqual(old, loaded);
            Assert.IsFalse(loaded.Extras.IsDressedUp);
        }

        [Test]
        public void ExtrasSurviveSerializeAndPacking()
        {
            var extras = AppearanceExtras.None.WithPaint(FacePaint.PierrotTear).WithCostume(Costume.StrongmanSuit).WithCostumeColor(4);
            var appearance = CharacterAppearance.Default.With(extras);

            Assert.IsTrue(CharacterAppearance.TryDeserialize(appearance.Serialize(), out var copy));
            Assert.AreEqual(appearance, copy);
            Assert.AreEqual(appearance, CharacterAppearance.FromPacked(appearance.PackedSliders, appearance.PackedChoices, appearance.PackedExtras));
            Assert.AreNotEqual(CharacterAppearance.Default, appearance);
        }

        [Test]
        public void FaceTattooSurvivesSavingInFormatThree()
        {
            var appearance = CharacterAppearance.Default.With(AppearanceExtras.None.WithHat(Hat.Beanie).WithFaceTattoo(FaceTattoo.Anchor));

            StringAssert.StartsWith("3:", appearance.Serialize());
            Assert.IsTrue(CharacterAppearance.TryDeserialize(appearance.Serialize(), out var copy));
            Assert.AreEqual(FaceTattoo.Anchor, copy.Extras.FaceTattoo);
            Assert.AreEqual(appearance, copy);
        }

        [Test]
        public void VersionTwoSavesStillLoadWithoutHats()
        {
            var extras = AppearanceExtras.None.WithPaint(FacePaint.TigerStripes).WithCostume(Costume.RingmasterCoat);
            var old = CharacterAppearance.Default.With(extras);
            var text = $"2:{old.PackedSliders:X16}:{old.PackedChoices:X8}:{(uint)old.PackedExtras:X8}";

            Assert.IsTrue(CharacterAppearance.TryDeserialize(text, out var loaded));
            Assert.AreEqual(old, loaded);
            Assert.AreEqual(Hat.None, loaded.Extras.Hat);
        }

        [Test]
        public void HatsAndAccessoriesSurviveSerializeAndPacking()
        {
            var extras = AppearanceExtras.None.WithHat(Hat.Fez).WithHatColor(3).WithAccessory(Accessory.EyePatch);
            var appearance = CharacterAppearance.Default.With(AppearanceChoice.HairStyle, (int)HairStyle.Curly).With(extras);

            Assert.IsTrue(CharacterAppearance.TryDeserialize(appearance.Serialize(), out var copy));
            Assert.AreEqual(appearance, copy);
            Assert.AreEqual(appearance, CharacterAppearance.FromPacked(appearance.PackedSliders, appearance.PackedChoices, appearance.PackedExtras));
        }

        [Test]
        public void EveryPresetIsValidAndNamed()
        {
            Assert.AreEqual(CharacterPresets.Count, CharacterPresets.Names.Length);
            for (var i = 0; i < CharacterPresets.Count; i++)
            {
                var preset = CharacterPresets.Get(i);
                Assert.AreEqual(preset, CharacterAppearance.FromPacked(preset.PackedSliders, preset.PackedChoices, preset.PackedExtras));
            }
        }

        [Test]
        public void EveryChoiceHasADanishName()
        {
            Assert.AreEqual(CharacterPalette.SkinToneCount, CharacterPalette.SkinToneNames.Length);
            Assert.AreEqual(CharacterPalette.HairStyleCount, CharacterPalette.HairStyleNames.Length);
            Assert.AreEqual(CharacterPalette.HairColorCount, CharacterPalette.HairColorNames.Length);
            Assert.AreEqual(CharacterPalette.FacialHairCount, CharacterPalette.FacialHairNames.Length);
            Assert.AreEqual(CharacterPalette.HairStyleCount, System.Enum.GetValues(typeof(HairStyle)).Length);
            Assert.AreEqual(CharacterPalette.FacialHairCount, System.Enum.GetValues(typeof(FacialHair)).Length);
        }
    }
}
