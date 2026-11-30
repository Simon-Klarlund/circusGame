using CircusGame.Audio;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class EngineSoundModelTests
    {
        const float k_Dt = 0.02f;
        const float k_Top = 11f;

        static void Run(EngineSoundModel model, float speed, bool engineOn, float seconds)
        {
            for (var t = 0f; t < seconds; t += k_Dt)
            {
                model.Step(speed, k_Top, engineOn, k_Dt);
            }
        }

        static void Brake(EngineSoundModel model, float fromSpeed, float deceleration, int steps)
        {
            var speed = fromSpeed;
            for (var i = 0; i < steps; i++)
            {
                speed -= deceleration * k_Dt;
                model.Step(speed, k_Top, true, k_Dt);
            }
        }

        [Test]
        public void IdlesAudiblyWhenOnAndStandingStill()
        {
            var model = new EngineSoundModel();

            Run(model, 0f, true, 3f);

            Assert.AreEqual(AudioTuning.EnginePitchIdle, model.Pitch, 0.02f);
            Assert.AreEqual(AudioTuning.EngineVolumeIdle, model.Volume, 0.02f);
            Assert.IsFalse(model.IsSkidding);
        }

        [Test]
        public void PitchAndVolumeRiseWithSpeed()
        {
            var model = new EngineSoundModel();
            Run(model, 0f, true, 2f);
            var idlePitch = model.Pitch;
            var idleVolume = model.Volume;

            Run(model, k_Top, true, 3f);

            Assert.Greater(model.Pitch, idlePitch + 0.5f);
            Assert.Greater(model.Volume, idleVolume + 0.2f);
            Assert.AreEqual(AudioTuning.EnginePitchTop, model.Pitch, 0.1f);
        }

        [Test]
        public void SpeedingUpGivesLoadAndCruisingDoesNot()
        {
            var model = new EngineSoundModel();
            var speed = 0f;
            for (var i = 0; i < 100; i++)
            {
                speed += 4.5f * k_Dt;
                model.Step(speed, k_Top, true, k_Dt);
            }

            Assert.Greater(model.Load, 0.7f);

            Run(model, speed, true, 3f);

            Assert.Less(model.Load, 0.05f);
        }

        [Test]
        public void SwitchedOffFallsSilent()
        {
            var model = new EngineSoundModel();
            Run(model, 5f, true, 2f);

            Run(model, 0f, false, 4f);

            Assert.AreEqual(0f, model.Volume);
            Assert.Less(model.Pitch, AudioTuning.EnginePitchOff + 0.05f);
        }

        [Test]
        public void HandbrakeAtSpeedSkids()
        {
            var model = new EngineSoundModel();
            Run(model, 10f, true, 1f);

            Brake(model, 10f, 8f, 20);

            Assert.IsTrue(model.IsSkidding);
        }

        [Test]
        public void GentleCoastingNeverSkids()
        {
            var model = new EngineSoundModel();
            var speed = 10f;
            for (var i = 0; i < 200; i++)
            {
                speed = System.Math.Max(0f, speed - 2.5f * k_Dt);
                model.Step(speed, k_Top, true, k_Dt);
                Assert.IsFalse(model.IsSkidding);
            }
        }

        [Test]
        public void StoppingFromWalkingPaceDoesNotSkid()
        {
            var model = new EngineSoundModel();
            Run(model, 2f, true, 1f);

            Brake(model, 2f, 8f, 10);

            Assert.IsFalse(model.IsSkidding);
        }

        [Test]
        public void SkidFadesOutAfterTheTruckStops()
        {
            var model = new EngineSoundModel();
            Run(model, 10f, true, 1f);
            Brake(model, 10f, 8f, 20);

            Run(model, 0f, true, 3f);

            Assert.AreEqual(0f, model.SkidVolume);
        }

        [Test]
        public void ReversingPitchesUpLikeDrivingForwards()
        {
            var model = new EngineSoundModel();

            Run(model, -4f, true, 3f);

            Assert.Greater(model.Pitch, AudioTuning.EnginePitchIdle + 0.3f);
        }

        [Test]
        public void ZeroDeltaTimeChangesNothing()
        {
            var model = new EngineSoundModel();
            Run(model, 5f, true, 1f);
            var pitch = model.Pitch;

            model.Step(11f, k_Top, true, 0f);

            Assert.AreEqual(pitch, model.Pitch);
        }
    }
}
