using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CharacterLookTests
    {
        [Test]
        public void HealthyCharacterShowsNoSickness()
        {
            var look = CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy);

            Assert.AreEqual(0f, look.FaceTilt);
            Assert.AreEqual(0f, look.HandShake);
            Assert.AreEqual(0, look.SweatDrops);
            Assert.AreEqual(0f, look.BleedLength);
            Assert.IsFalse(look.ToothGap);
            Assert.AreEqual(0f, look.CoughsPerMinute);
            Assert.AreEqual(0f, look.SplatsPerMinute);
            Assert.AreEqual(look.Skin, look.Nose);
        }

        [Test]
        public void NicotineStainYellowsOnlyTheHands()
        {
            var clean = CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy);
            var stained = CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy.WithStainLevel(SicknessState.MaxLevel));

            Assert.AreEqual(0f, clean.NicotineStain);
            Assert.AreEqual(clean.Skin, clean.HandSkin);
            Assert.AreEqual(1f, stained.NicotineStain, 0.001f);
            Assert.AreEqual(clean.Skin, stained.Skin, "the face stays as it was");
            Assert.AreNotEqual(stained.Skin, stained.HandSkin);
            Assert.Less(stained.HandSkin.b, clean.HandSkin.b, "yellow has less blue");
        }

        [Test]
        public void HeavierSliderGivesAWiderBody()
        {
            var thin = CharacterLook.Resolve(CharacterAppearance.Default.With(AppearanceSlider.Weight, 0f), SicknessState.Healthy);
            var round = CharacterLook.Resolve(CharacterAppearance.Default.With(AppearanceSlider.Weight, 1f), SicknessState.Healthy);

            Assert.Greater(round.BodyWidth, thin.BodyWidth);
            Assert.Greater(round.BellySize, thin.BellySize);
            Assert.AreEqual(CharacterLook.SliderMaxFatness, round.Fatness, 0.001f);
        }

        [Test]
        public void ObesityGoesPastTheSliderMaximum()
        {
            var heaviest = CharacterAppearance.Default.With(AppearanceSlider.Weight, 1f);
            var normal = CharacterLook.Resolve(heaviest, SicknessState.Healthy);
            var megaFat = CharacterLook.Resolve(heaviest, SicknessState.Healthy.With(SicknessEffect.Obesity, 1f));

            Assert.AreEqual(CharacterLook.MaxFatness, megaFat.Fatness, 0.001f);
            Assert.Greater(megaFat.BodyWidth, normal.BodyWidth);
        }

        [Test]
        public void GreenFaceTintsTheSkinGreen()
        {
            var healthy = CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy);
            var sick = CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy.With(SicknessEffect.GreenFace, 1f));

            Assert.Greater(sick.Skin.g - sick.Skin.r, healthy.Skin.g - healthy.Skin.r);
        }

        [Test]
        public void RedNoseIsRedderAndBigger()
        {
            var healthy = CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy);
            var sick = CharacterLook.Resolve(CharacterAppearance.Default, SicknessState.Healthy.With(SicknessEffect.RedNose, 1f));

            Assert.Greater(sick.NoseScale, healthy.NoseScale);
            Assert.Less(sick.Nose.g, healthy.Nose.g);
        }

        [Test]
        public void FullSicknessTurnsOnEveryVisibleEffect()
        {
            var sickness = SicknessState.Healthy;
            for (var i = 0; i < SicknessState.EffectCount; i++)
            {
                sickness = sickness.WithLevel((SicknessEffect)i, SicknessState.MaxLevel);
            }

            var look = CharacterLook.Resolve(CharacterAppearance.Default, sickness);

            Assert.Greater(look.FaceTilt, 0f);
            Assert.Greater(look.HandShake, 0f);
            Assert.AreEqual(4, look.SweatDrops);
            Assert.Greater(look.BleedLength, 0f);
            Assert.IsTrue(look.ToothGap);
            Assert.Greater(look.CoughsPerMinute, 0f);
            Assert.Greater(look.SplatsPerMinute, 0f);
            Assert.AreEqual(1f, look.Hoarseness, 0.001f);
            Assert.AreEqual(1f, look.CoughStrength, 0.001f);
            Assert.AreEqual(1f, look.DiarrheaStrength, 0.001f);
            Assert.AreEqual(1f, look.BleedStrength, 0.001f);
            Assert.AreEqual(1f, look.SweatStrength, 0.001f);
            Assert.AreEqual(1f, look.GreenFaceStrength, 0.001f);
        }

        [Test]
        public void BrowSliderGoesFromSadToAngry()
        {
            var sad = CharacterLook.Resolve(CharacterAppearance.Default.With(AppearanceSlider.BrowAngle, 0f), SicknessState.Healthy);
            var angry = CharacterLook.Resolve(CharacterAppearance.Default.With(AppearanceSlider.BrowAngle, 1f), SicknessState.Healthy);

            Assert.Less(sad.BrowAngle, 0f);
            Assert.Greater(angry.BrowAngle, 0f);
        }
    }
}
