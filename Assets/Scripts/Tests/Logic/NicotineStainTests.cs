using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class NicotineStainTests
    {
        const ulong k_Player = 1;

        [Test]
        public void StainRidesInTheStateWithoutTouchingEffects()
        {
            var state = SicknessState.Healthy.WithLevel(SicknessEffect.Sweat, 5).WithStainLevel(9);

            Assert.AreEqual(9, state.StainLevel);
            Assert.AreEqual(5, state.GetLevel(SicknessEffect.Sweat));
            Assert.AreEqual(9f / 15f, state.Stain, 0.0001f);
            Assert.AreEqual(state, SicknessState.FromPacked(state.Packed));
        }

        [Test]
        public void StainAloneIsStillHealthy()
        {
            var state = SicknessState.Healthy.WithStainLevel(15);

            Assert.IsTrue(state.IsHealthy);
            Assert.AreNotEqual(SicknessState.Healthy, state, "but it differs, so avatars refresh");
        }

        [Test]
        public void StainLevelIsClampedAndRounded()
        {
            Assert.AreEqual(15, SicknessState.Healthy.WithStainLevel(99).StainLevel);
            Assert.AreEqual(0, SicknessState.Healthy.WithStainLevel(-3).StainLevel);
            Assert.AreEqual(15, SicknessState.Healthy.WithStain(2f).StainLevel);
            Assert.AreEqual(8, SicknessState.Healthy.WithStain(0.5f).StainLevel);
        }

        [Test]
        public void MaxKeepsTheStrongerStain()
        {
            var a = SicknessState.Healthy.WithStainLevel(4);
            var b = SicknessState.Healthy.WithStainLevel(11).WithLevel(SicknessEffect.RedNose, 3);

            var max = SicknessState.Max(a, b);

            Assert.AreEqual(11, max.StainLevel);
            Assert.AreEqual(3, max.GetLevel(SicknessEffect.RedNose));
        }

        [Test]
        public void UnusedBitsAboveTheStainAreDropped()
        {
            var state = SicknessState.FromPacked(ulong.MaxValue);

            Assert.AreEqual(15, state.StainLevel);
            Assert.AreEqual(0UL, state.Packed >> (SicknessState.EffectCount * 4 + 4));
        }

        [Test]
        public void NobodyIsStainedBeforeSmoking()
        {
            var model = new SicknessModel();

            Assert.AreEqual(0, model.GetState(k_Player, 0.0).StainLevel);
            Assert.AreEqual(0f, model.GetStain(k_Player));
        }

        [Test]
        public void OneCigaretteAlreadyShows()
        {
            var model = new SicknessModel();
            model.Smoke(k_Player, 50, 0.0);

            Assert.AreEqual(1, model.GetState(k_Player, 0.0).StainLevel);
        }

        [Test]
        public void AboutSixtyCigarettesOverAChapterMakeTheFingersFullyStained()
        {
            var model = new SicknessModel();

            // 60 ordinary cigarettes, one every four minutes: the four-hour chapter. Ticks run every second.
            double now = 0.0;
            for (var i = 0; i < 60; i++)
            {
                for (var t = 0; t < 240; t++)
                {
                    now += 1.0;
                    model.Tick(now);
                }

                model.Smoke(k_Player, 50, now);
            }

            Assert.AreEqual(SicknessState.MaxLevel, model.GetState(k_Player, now).StainLevel);
        }

        [Test]
        public void HalfTheChapterIsAboutHalfStained()
        {
            var model = new SicknessModel();
            for (var i = 0; i < 30; i++)
            {
                model.Smoke(k_Player, 50, i * 240.0);
            }

            var level = model.GetState(k_Player, 30 * 240.0).StainLevel;
            Assert.That(level, Is.InRange(6, 10));
        }

        [Test]
        public void StainNeverPassesTheMaximum()
        {
            var model = new SicknessModel();
            for (var i = 0; i < 500; i++)
            {
                model.Smoke(k_Player, 50, i * 100.0);
            }

            Assert.AreEqual(model.Tuning.Stain.MaxStain, model.GetStain(k_Player), 0.0001f);
        }

        [Test]
        public void TopQualityStainsLessThanOrdinary()
        {
            var ordinary = new SicknessModel();
            var top = new SicknessModel();
            ordinary.Smoke(k_Player, 50, 0.0);
            top.Smoke(k_Player, 90, 0.0);

            Assert.Less(top.GetStain(k_Player), ordinary.GetStain(k_Player));
        }

        [Test]
        public void StainHardlyFadesWhileTheLoadWearsOff()
        {
            var model = new SicknessModel();
            for (var i = 0; i < 20; i++)
            {
                model.Smoke(k_Player, 50, i * 100.0);
            }

            var before = model.GetStain(k_Player);
            var load = model.GetLoad(k_Player);
            model.Tick(1000.0);
            model.Tick(1000.0 + 3600.0);

            Assert.Less(model.GetLoad(k_Player), load - 1f, "the load is gone");
            Assert.AreEqual(before, model.GetStain(k_Player), 1f, "an hour only takes a little");
            Assert.Less(model.GetStain(k_Player), before, "but it is not exactly zero");
        }

        [Test]
        public void StainSurvivesTheNightMostly()
        {
            var model = new SicknessModel();
            for (var i = 0; i < 30; i++)
            {
                model.Smoke(k_Player, 50, i * 100.0);
            }

            var before = model.GetStain(k_Player);
            model.NewDay();

            Assert.AreEqual(before * model.Tuning.Stain.KeptOverNight, model.GetStain(k_Player), 0.001f);
            Assert.Greater(model.GetStain(k_Player), before * 0.9f);
        }

        [Test]
        public void StainIsPerPlayerAndForgottenWhenAPlayerLeaves()
        {
            var model = new SicknessModel();
            model.Smoke(1, 50, 0.0);

            Assert.AreEqual(0, model.GetState(2, 0.0).StainLevel);

            model.Remove(1);
            Assert.AreEqual(0f, model.GetStain(1));
        }

        [Test]
        public void LevelFromStainCoversTheWholeRange()
        {
            var tuning = new NicotineStainTuning();

            Assert.AreEqual(0, tuning.LevelFromStain(0f));
            Assert.AreEqual(1, tuning.LevelFromStain(0.1f));
            Assert.AreEqual(SicknessState.MaxLevel, tuning.LevelFromStain(tuning.MaxStain));
            Assert.AreEqual(SicknessState.MaxLevel, tuning.LevelFromStain(tuning.MaxStain * 3f));
        }
    }
}
