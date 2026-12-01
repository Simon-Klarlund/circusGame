using CircusGame.Night;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class StageBlendEffectsTests
    {
        static readonly StageBlendEffects s_Effects = new StageBlendEffects();

        static StageBlendTuning Tuning => s_Effects.Tuning;

        [Test]
        public void StandardPackDoesNothing()
        {
            var pack = s_Effects.For(Additive.None, StageBlendEffects.DefaultPackQuality);
            Assert.IsFalse(pack.HasEffect);
            Assert.AreEqual(1f, pack.SwayFactor);
            Assert.AreEqual(1f, pack.MoveSpeedFactor);
            Assert.AreEqual(1f, pack.JumpHeightFactor);
            Assert.AreEqual(1f, pack.JumpPointsFactor);
            Assert.AreEqual(0f, pack.RingBonusHype);
            Assert.AreEqual(0f, pack.RingCoughChance);
            Assert.AreEqual(0f, pack.CoughIntervalSeconds);
            Assert.AreEqual(0f, pack.StumbleIntervalSeconds);
        }

        [Test]
        public void NoneMatchesTheStandardPack()
        {
            var none = StageBlendModifiers.None;
            Assert.AreEqual(StageBlendEffects.DefaultPackQuality, none.Quality);
            Assert.IsFalse(none.HasEffect);
            Assert.AreEqual(1f, none.SwayFactor);
        }

        [Test]
        public void CherryCalmsTheLadderAndPleasesTheAudience()
        {
            var pack = s_Effects.For(Additive.Cherry, 60);
            Assert.AreEqual(Tuning.CherrySwayFactor, pack.SwayFactor);
            Assert.Less(pack.SwayFactor, 1f);
            Assert.AreEqual(Tuning.CherryRingHype, pack.RingBonusHype);
            Assert.AreEqual(0f, pack.RingCoughChance);
        }

        [Test]
        public void ChiliIsFastButCoughs()
        {
            var pack = s_Effects.For(Additive.Chili, 60);
            Assert.Greater(pack.MoveSpeedFactor, 1f);
            Assert.AreEqual(Tuning.ChiliCoughIntervalSeconds, pack.CoughIntervalSeconds);
            Assert.AreEqual(Tuning.ChiliRingCoughChance, pack.RingCoughChance);
            Assert.AreEqual(1f, pack.SwayFactor);
        }

        [Test]
        public void WizardDustJumpsHighAndScoresDouble()
        {
            var pack = s_Effects.For(Additive.WizardDust, 60);
            Assert.AreEqual(3f, pack.JumpHeightFactor);
            Assert.AreEqual(2f, pack.JumpPointsFactor);
            Assert.AreEqual(Tuning.WizardRingHype, pack.RingBonusHype);
        }

        [Test]
        public void WizardJumpOnlyFromHighUp()
        {
            var pack = s_Effects.For(Additive.WizardDust, 60);
            Assert.AreEqual(1f, s_Effects.JumpHeightFactorAt(pack, 0f));
            Assert.AreEqual(3f, s_Effects.JumpHeightFactorAt(pack, Tuning.HighJumpFromMeters + 0.5f));
        }

        [Test]
        public void TopQualityStartsAtTheNightsLine()
        {
            Assert.AreEqual(RollQuality.TopQualityFrom, Tuning.TopQualityFrom);
            Assert.IsFalse(s_Effects.IsTopQuality(RollQuality.TopQualityFrom - 1));
            Assert.IsTrue(s_Effects.IsTopQuality(RollQuality.TopQualityFrom));
        }

        [Test]
        public void TopQualityDoublesTheSmokeInTheHall()
        {
            var plain = s_Effects.For(Additive.None, 90);
            Assert.IsTrue(plain.IsTopQuality);
            Assert.AreEqual(Tuning.TopQualityRingHype, plain.RingBonusHype);

            // A plain top-quality ring gives +10 in the hall instead of +5 (milestone 4, section 7).
            var model = new HypeModel(new ShowTuning());
            var gain = model.ApplySmokeInHall(plain.RingBonusHype);
            Assert.AreEqual(10f, gain, 0.001f);

            var cherry = s_Effects.For(Additive.Cherry, 90);
            Assert.AreEqual(Tuning.CherryRingHype + Tuning.TopQualityRingHype, cherry.RingBonusHype);
        }

        [Test]
        public void PoorQualityMakesYouCough()
        {
            var pack = s_Effects.For(Additive.Cherry, 35);
            Assert.IsTrue(pack.IsPoorQuality);
            Assert.IsFalse(pack.IsBadBatch);
            Assert.AreEqual(Tuning.PoorRingCoughChance, pack.RingCoughChance);

            // Chili keeps whichever cough chance is higher.
            var chili = s_Effects.For(Additive.Chili, 35);
            Assert.AreEqual(System.Math.Max(Tuning.PoorRingCoughChance, Tuning.ChiliRingCoughChance), chili.RingCoughChance);
        }

        [Test]
        public void BadBatchMatchesTheNightAndTheSicknessRules()
        {
            Assert.AreEqual(BlendCalculator.BadBatchQuality, Tuning.BadBatchQualityAtMost);
            Assert.IsTrue(s_Effects.IsBadBatch(BlendCalculator.BadBatchQuality));
            Assert.IsFalse(s_Effects.IsBadBatch(BlendCalculator.BadBatchQuality + 1));
            Assert.IsFalse(s_Effects.IsPoorQuality(BlendCalculator.BadBatchQuality));
        }

        [Test]
        public void BadBatchWrecksYouAndReplacesTheBlend()
        {
            var pack = s_Effects.For(Additive.WizardDust, 10);
            Assert.IsTrue(pack.IsBadBatch);
            Assert.IsTrue(pack.HasEffect);
            Assert.AreEqual(Tuning.BadBatchHypeLoss, pack.BadBatchHypeLoss);
            Assert.Greater(pack.SwayFactor, 1f);
            Assert.Greater(pack.StumbleIntervalSeconds, 0f);
            Assert.Greater(pack.WobbleDegrees, 0f);
            Assert.AreEqual(1f, pack.JumpHeightFactor);
            Assert.AreEqual(0f, pack.RingBonusHype);
        }

        [Test]
        public void BadBatchCostsHypeAtOnce()
        {
            var model = new HypeModel(new ShowTuning());
            var start = model.Hype;
            var pack = s_Effects.For(Additive.None, 5);
            var applied = model.ApplyBonus(-pack.BadBatchHypeLoss);
            Assert.AreEqual(-10f, applied, 0.001f);
            Assert.AreEqual(start - 10f, model.Hype, 0.001f);
            Assert.AreEqual(-10f, model.FromOther, 0.001f);
        }

        [Test]
        public void QualityIsClamped()
        {
            Assert.AreEqual(100, s_Effects.For(Additive.None, 500).Quality);
            Assert.AreEqual(0, s_Effects.For(Additive.None, -3).Quality);
        }

        [Test]
        public void SwayFactorsMultiplyWithinBounds()
        {
            var cherry = s_Effects.For(Additive.Cherry, 60);
            var bad = s_Effects.For(Additive.None, 5);
            Assert.AreEqual(1f, s_Effects.CombinedSwayFactor(null));
            Assert.AreEqual(1f, s_Effects.CombinedSwayFactor(new StageBlendModifiers[0]));
            Assert.AreEqual(0.49f, s_Effects.CombinedSwayFactor(new[] { cherry, cherry }), 0.001f);
            Assert.AreEqual(Tuning.MinSwayFactor, s_Effects.CombinedSwayFactor(new[] { cherry, cherry, cherry, cherry }), 0.001f);
            Assert.AreEqual(Tuning.MaxSwayFactor, s_Effects.CombinedSwayFactor(new[] { bad, bad, bad }), 0.001f);
        }

        [Test]
        public void TextsAreDanishAndNameTheBlend()
        {
            var label = StageBlendTexts.PackLabel(s_Effects.For(Additive.Cherry, 82));
            Assert.AreEqual("Kirsebær, kvalitet 82 (topkvalitet)", label);
            StringAssert.Contains("BAD BATCH", StageBlendTexts.PackLabel(s_Effects.For(Additive.Chili, 10)));
            StringAssert.Contains("Ro", StageBlendTexts.EffectLine(s_Effects.For(Additive.Cherry, 60)));
            Assert.IsNull(StageBlendTexts.KickedIn("Spiller 1", s_Effects.For(Additive.None, 50)));
            StringAssert.Contains("bad batch", StageBlendTexts.KickedIn("Spiller 1", s_Effects.For(Additive.None, 5)));
        }
    }
}
