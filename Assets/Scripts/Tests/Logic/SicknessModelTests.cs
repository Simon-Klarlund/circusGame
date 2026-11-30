using CircusGame.Character;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class SicknessModelTests
    {
        const ulong k_Player = 1;

        static SicknessModel SmokeMany(int cigarettes, int quality = 50)
        {
            var model = new SicknessModel();

            // Spaced out so it isn't chain smoking and the load hasn't worn off noticeably.
            for (var i = 0; i < cigarettes; i++)
            {
                model.Smoke(k_Player, quality, i * 100.0);
            }

            return model;
        }

        [Test]
        public void NobodyIsSickBeforeSmoking()
        {
            var model = new SicknessModel();
            Assert.IsTrue(model.GetState(k_Player, 0.0).IsHealthy);
        }

        [Test]
        public void OneCigaretteOnlyStartsTheCough()
        {
            var model = SmokeMany(1);
            var state = model.GetState(k_Player, 1000.0);

            Assert.Greater(state.GetLevel(SicknessEffect.CoughCloud), 0);
            Assert.AreEqual(0, state.GetLevel(SicknessEffect.RedNose));
            Assert.AreEqual(0, state.GetLevel(SicknessEffect.Diarrhea));
        }

        [Test]
        public void EffectsEscalateInOrder()
        {
            var model = new SicknessModel();
            Assert.AreEqual(0, model.LevelFromLoad(SicknessEffect.RedNose, 10f));
            Assert.Greater(model.LevelFromLoad(SicknessEffect.RedNose, 30f), 0);
            Assert.AreEqual(0, model.LevelFromLoad(SicknessEffect.BleedingEyes, 60f));
            Assert.Greater(model.LevelFromLoad(SicknessEffect.BleedingEyes, 80f), 0);
            Assert.AreEqual(SicknessState.MaxLevel, model.LevelFromLoad(SicknessEffect.Diarrhea, 100f));
        }

        [Test]
        public void HeavySmokingGivesTheWorstEffects()
        {
            var model = SmokeMany(15);
            var state = model.GetState(k_Player, 1500.0);

            Assert.Greater(state.GetLevel(SicknessEffect.Diarrhea), 0);
            Assert.Greater(state.GetLevel(SicknessEffect.BleedingEyes), 0);
            Assert.Greater(state.GetLevel(SicknessEffect.Obesity), 0);
            Assert.AreEqual(SicknessState.MaxLevel, state.GetLevel(SicknessEffect.LostTooth));
        }

        [Test]
        public void LoadNeverPassesTheMaximum()
        {
            var model = SmokeMany(40);
            Assert.AreEqual(model.Tuning.MaxLoad, model.GetLoad(k_Player), 0.001f);
        }

        [Test]
        public void TopQualityIsGentlerThanPoorQuality()
        {
            var top = SmokeMany(3, 90);
            var poor = SmokeMany(3, 20);
            Assert.Less(top.GetLoad(k_Player), poor.GetLoad(k_Player));
        }

        [Test]
        public void BadBatchHitsAtOnceAndWearsOff()
        {
            var model = new SicknessModel();
            model.Smoke(k_Player, 15, 0.0);

            var now = model.GetState(k_Player, 1.0);
            Assert.AreEqual(SicknessState.MaxLevel, now.GetLevel(SicknessEffect.Diarrhea));
            Assert.Greater(now.GetLevel(SicknessEffect.BleedingEyes), 0);

            var later = model.GetState(k_Player, 120.0);
            Assert.AreEqual(0, later.GetLevel(SicknessEffect.Diarrhea));
            Assert.AreEqual(0, later.GetLevel(SicknessEffect.BleedingEyes));
        }

        [Test]
        public void ChainSmokingGivesASweatyFlare()
        {
            var model = new SicknessModel();
            model.Smoke(k_Player, 50, 0.0);
            model.Smoke(k_Player, 50, 10.0);
            Assert.AreEqual(0, model.GetState(k_Player, 11.0).GetLevel(SicknessEffect.Sweat));

            model.Smoke(k_Player, 50, 20.0);
            var flare = model.GetState(k_Player, 21.0).GetLevel(SicknessEffect.Sweat);
            var fromLoad = model.LevelFromLoad(SicknessEffect.Sweat, model.GetLoad(k_Player));
            Assert.Greater(flare, fromLoad);
            Assert.AreEqual(fromLoad, model.GetState(k_Player, 60.0).GetLevel(SicknessEffect.Sweat));
        }

        [Test]
        public void LoadWearsOffOverTime()
        {
            var model = new SicknessModel();
            model.Tick(0.0);
            model.Smoke(k_Player, 50, 0.0);
            var before = model.GetLoad(k_Player);

            model.Tick(120.0);
            Assert.AreEqual(before - 2f * model.Tuning.LoadDecayPerMinute, model.GetLoad(k_Player), 0.001f);

            model.Tick(100000.0);
            Assert.AreEqual(0f, model.GetLoad(k_Player));
        }

        [Test]
        public void SleepingHalvesTheLoadButTheToothStaysOut()
        {
            var model = SmokeMany(12);
            var before = model.GetLoad(k_Player);
            var fatBefore = model.GetState(k_Player, 2000.0).GetLevel(SicknessEffect.Obesity);

            model.NewDay();

            Assert.AreEqual(before * model.Tuning.LoadKeptOverNight, model.GetLoad(k_Player), 0.001f);
            var after = model.GetState(k_Player, 2000.0);
            Assert.AreEqual(SicknessState.MaxLevel, after.GetLevel(SicknessEffect.LostTooth));
            Assert.Greater(after.GetLevel(SicknessEffect.Obesity), 0);
            Assert.Less(after.GetLevel(SicknessEffect.Obesity), fatBefore);
        }

        [Test]
        public void ObesityDoesNotShrinkDuringTheDay()
        {
            var model = new SicknessModel();
            model.Tick(0.0);
            for (var i = 0; i < 12; i++)
            {
                model.Smoke(k_Player, 50, i * 100.0);
            }

            var fat = model.GetState(k_Player, 1200.0).GetLevel(SicknessEffect.Obesity);
            Assert.Greater(fat, 0);

            model.Tick(5000.0);
            Assert.AreEqual(fat, model.GetState(k_Player, 5000.0).GetLevel(SicknessEffect.Obesity));
        }

        [Test]
        public void FallingCrooksTheFaceForAWhile()
        {
            var model = new SicknessModel();
            model.ShowMishap(k_Player, FailType.FellDown, 0.0);

            Assert.AreEqual(SicknessState.MaxLevel, model.GetState(k_Player, 1.0).GetLevel(SicknessEffect.CrookedFace));
            Assert.AreEqual(0, model.GetState(k_Player, 1.0).GetLevel(SicknessEffect.BleedingEyes));
            Assert.AreEqual(0, model.GetState(k_Player, 20.0).GetLevel(SicknessEffect.CrookedFace));
        }

        [Test]
        public void HeavySmokersBleedFromTheEyesWhenTheyFall()
        {
            var model = SmokeMany(7);
            model.ShowMishap(k_Player, FailType.LandedBadly, 1000.0);
            Assert.Greater(model.GetState(k_Player, 1001.0).GetLevel(SicknessEffect.BleedingEyes), 0);
        }

        [Test]
        public void HitByAPropGivesARedNose()
        {
            var model = new SicknessModel();
            model.ShowMishap(k_Player, FailType.HitByProp, 0.0);
            Assert.AreEqual(SicknessState.MaxLevel, model.GetState(k_Player, 1.0).GetLevel(SicknessEffect.RedNose));
        }

        [Test]
        public void PlayersAreSeparate()
        {
            var model = SmokeMany(10);
            Assert.IsTrue(model.GetState(2, 1000.0).IsHealthy);

            model.Remove(k_Player);
            Assert.IsTrue(model.GetState(k_Player, 1000.0).IsHealthy);
        }

        [Test]
        public void MaxTakesTheStrongerLevelPerEffect()
        {
            var a = SicknessState.Healthy.WithLevel(SicknessEffect.Sweat, 3).WithLevel(SicknessEffect.Obesity, 10);
            var b = SicknessState.Healthy.WithLevel(SicknessEffect.Sweat, 8).WithLevel(SicknessEffect.Diarrhea, 2);
            var max = SicknessState.Max(a, b);

            Assert.AreEqual(8, max.GetLevel(SicknessEffect.Sweat));
            Assert.AreEqual(10, max.GetLevel(SicknessEffect.Obesity));
            Assert.AreEqual(2, max.GetLevel(SicknessEffect.Diarrhea));
        }

        [Test]
        public void EveryEffectHasAnOnsetLineAndAPlaceInTheOrder()
        {
            Assert.AreEqual(SicknessState.EffectCount, SicknessTexts.WildestFirst.Length);
            for (var i = 0; i < SicknessState.EffectCount; i++)
            {
                var effect = (SicknessEffect)i;
                Assert.IsNotEmpty(SicknessTexts.Onset(effect));
                CollectionAssert.Contains(SicknessTexts.WildestFirst, effect);
            }
        }
    }
}
