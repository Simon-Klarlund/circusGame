using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class WizardDustTests
    {
        static readonly WizardDust s_Dust = new WizardDust();
        static readonly StageBlendEffects s_Effects = new StageBlendEffects();
        static readonly WizardEffect[] s_Rolled = { WizardEffect.MegaJump, WizardEffect.MeltingFace, WizardEffect.Bear, WizardEffect.Paranoia };

        [Test]
        public void RollFollowsTheWeightsInOrder()
        {
            // Default weights 3, 2, 2, 2 out of 9.
            Assert.AreEqual(WizardEffect.MegaJump, s_Dust.Roll(0.0));
            Assert.AreEqual(WizardEffect.MegaJump, s_Dust.Roll(0.33));
            Assert.AreEqual(WizardEffect.MeltingFace, s_Dust.Roll(0.34));
            Assert.AreEqual(WizardEffect.Bear, s_Dust.Roll(0.6));
            Assert.AreEqual(WizardEffect.Paranoia, s_Dust.Roll(0.9));
            Assert.AreEqual(WizardEffect.Paranoia, s_Dust.Roll(1.0));
            Assert.AreEqual(WizardEffect.MegaJump, s_Dust.Roll(-1.0));
        }

        [Test]
        public void ZeroWeightEffectsNeverRoll()
        {
            var dust = new WizardDust(new WizardDustTuning { MegaJumpWeight = 0f, ParanoiaWeight = 0f });
            for (var i = 0; i < 100; i++)
            {
                var effect = dust.Roll(i / 100.0);
                Assert.IsTrue(effect == WizardEffect.MeltingFace || effect == WizardEffect.Bear, effect.ToString());
            }
        }

        [Test]
        public void AllZeroWeightsFallBackToMegaJump()
        {
            var tuning = new WizardDustTuning { MegaJumpWeight = 0f, MeltingFaceWeight = 0f, BearWeight = 0f, ParanoiaWeight = 0f };
            Assert.AreEqual(WizardEffect.MegaJump, new WizardDust(tuning).Roll(0.5));
        }

        [Test]
        public void EveryEffectCanRoll()
        {
            var seen = new HashSet<WizardEffect>();
            for (var i = 0; i < 100; i++)
            {
                seen.Add(s_Dust.Roll(i / 100.0));
            }

            Assert.AreEqual(4, seen.Count);
            Assert.IsFalse(seen.Contains(WizardEffect.None));
        }

        [Test]
        public void EffectsLastTheirDurationThenStop()
        {
            foreach (var effect in s_Rolled)
            {
                var seconds = s_Dust.Duration(effect);
                Assert.Greater(seconds, 0f, effect.ToString());
                Assert.IsTrue(s_Dust.IsActive(effect, 100, 100 + seconds - 0.1), effect.ToString());
                Assert.IsFalse(s_Dust.IsActive(effect, 100, 100 + seconds), effect.ToString());
            }

            Assert.IsFalse(s_Dust.IsActive(WizardEffect.None, 0, 0));
            Assert.AreEqual(0f, s_Dust.Duration(WizardEffect.None));
        }

        [Test]
        public void MeltEasesInAndRunsOffAgain()
        {
            var t = s_Dust.Tuning;
            Assert.AreEqual(0f, s_Dust.MeltAmount(10, 10), 0.001f);
            Assert.AreEqual(0.5f, s_Dust.MeltAmount(10, 10 + t.MeltInSeconds / 2), 0.001f);
            Assert.AreEqual(1f, s_Dust.MeltAmount(10, 10 + t.MeltInSeconds + 1), 0.001f);
            var end = 10 + s_Dust.Duration(WizardEffect.MeltingFace);
            Assert.AreEqual(0.5f, s_Dust.MeltAmount(10, end - t.MeltOutSeconds / 2), 0.001f);
            Assert.AreEqual(0f, s_Dust.MeltAmount(10, end), 0.001f);
        }

        [Test]
        public void OnlyMegaJumpGivesTheHighJump()
        {
            var t = s_Effects.Tuning;
            var jump = s_Effects.For(Additive.WizardDust, 60, WizardEffect.MegaJump);
            Assert.AreEqual(t.WizardJumpHeightFactor, jump.JumpHeightFactor);
            Assert.AreEqual(t.WizardJumpPointsFactor, jump.JumpPointsFactor);
            foreach (var other in new[] { WizardEffect.None, WizardEffect.MeltingFace, WizardEffect.Bear, WizardEffect.Paranoia })
            {
                var pack = s_Effects.For(Additive.WizardDust, 60, other);
                Assert.AreEqual(1f, pack.JumpHeightFactor, other.ToString());
                Assert.AreEqual(1f, pack.JumpPointsFactor, other.ToString());
            }
        }

        [Test]
        public void BearIsSlowerAndOtherEffectsAreNot()
        {
            Assert.AreEqual(s_Dust.Tuning.BearMoveFactor, s_Effects.For(Additive.WizardDust, 60, WizardEffect.Bear).MoveSpeedFactor);
            Assert.Less(s_Dust.Tuning.BearMoveFactor, 1f);
            Assert.AreEqual(1f, s_Effects.For(Additive.WizardDust, 60, WizardEffect.Paranoia).MoveSpeedFactor);
        }

        [Test]
        public void ADefaultCallStillGivesTheHighJump()
        {
            Assert.AreEqual(s_Effects.Tuning.WizardJumpHeightFactor, s_Effects.For(Additive.WizardDust, 60).JumpHeightFactor);
        }

        [Test]
        public void NextDelayStaysInRange()
        {
            Assert.AreEqual(6f, WizardDust.NextDelay(6f, 12f, 0.0), 0.001f);
            Assert.AreEqual(12f, WizardDust.NextDelay(6f, 12f, 1.0), 0.001f);
            Assert.AreEqual(9f, WizardDust.NextDelay(12f, 6f, 0.5), 0.001f);
        }

        [Test]
        public void WhispersWrapAndEveryEffectHasEnglishText()
        {
            Assert.AreEqual(WizardDustTexts.Whisper(0), WizardDustTexts.Whisper(WizardDustTexts.WhisperCount));
            Assert.IsNotNull(WizardDustTexts.Whisper(-1));
            foreach (var effect in s_Rolled)
            {
                Assert.IsFalse(string.IsNullOrEmpty(WizardDustTexts.EffectLine(effect)));
                StringAssert.Contains("Spiller", WizardDustTexts.KickedIn("Spiller", effect));
            }
        }
    }
}
