using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TruckDriveModelTests
    {
        const float k_Step = 1f / 60f;
        const float k_Tolerance = 1e-3f;

        static TruckDriveModel NewModel() => new TruckDriveModel(new TruckDriveSettings());

        static void Run(TruckDriveModel model, float seconds, float throttle, float steer = 0f, bool handbrake = false)
        {
            for (var t = 0f; t < seconds; t += k_Step)
            {
                model.Step(throttle, steer, handbrake, k_Step, out _);
            }
        }

        [Test]
        public void AcceleratesForwardUpToTopSpeed()
        {
            var settings = new TruckDriveSettings();
            var model = new TruckDriveModel(settings);

            Run(model, 1f, 1f);
            Assert.That(model.Speed, Is.GreaterThan(0f).And.LessThan(settings.MaxForwardSpeed));

            Run(model, 30f, 1f);
            Assert.AreEqual(settings.MaxForwardSpeed, model.Speed, k_Tolerance);
        }

        [Test]
        public void AccelerationEasesOffNearTopSpeed()
        {
            var settings = new TruckDriveSettings();
            var model = new TruckDriveModel(settings);

            var fromStop = model.Step(1f, 0f, false, k_Step, out _) / k_Step / k_Step;
            Run(model, 30f, 1f);
            model.Step(0f, 0f, false, k_Step, out _);
            var before = model.Speed;
            model.Step(1f, 0f, false, k_Step, out _);
            var nearTop = (model.Speed - before) / k_Step;

            Assert.AreEqual(settings.Acceleration, fromStop, 0.01f);
            Assert.That(nearTop, Is.LessThan(settings.Acceleration * 0.5f));
        }

        [Test]
        public void ReversesUpToReverseTopSpeed()
        {
            var settings = new TruckDriveSettings();
            var model = new TruckDriveModel(settings);

            Run(model, 30f, -1f);
            Assert.AreEqual(-settings.MaxReverseSpeed, model.Speed, k_Tolerance);
        }

        [Test]
        public void PressingBackWhileDrivingForwardBrakesBeforeReversing()
        {
            var settings = new TruckDriveSettings();
            var model = new TruckDriveModel(settings);
            Run(model, 30f, 1f);

            model.Step(-1f, 0f, false, k_Step, out _);

            var expected = settings.MaxForwardSpeed - settings.BrakeDeceleration * k_Step;
            Assert.AreEqual(expected, model.Speed, k_Tolerance);
        }

        [Test]
        public void CoastsToAStopWithoutThrottle()
        {
            var model = NewModel();
            Run(model, 5f, 1f);

            Run(model, 30f, 0f);
            Assert.AreEqual(0f, model.Speed, k_Tolerance);
        }

        [Test]
        public void HandbrakeStopsFasterThanCoasting()
        {
            var coasting = NewModel();
            var braking = NewModel();
            Run(coasting, 5f, 1f);
            Run(braking, 5f, 1f);

            Run(coasting, 0.5f, 0f);
            Run(braking, 0.5f, 1f, handbrake: true);

            Assert.That(braking.Speed, Is.LessThan(coasting.Speed));
        }

        [Test]
        public void DoesNotTurnWhileStandingStill()
        {
            var model = NewModel();

            var distance = model.Step(0f, 1f, false, k_Step, out var yaw);

            Assert.AreEqual(0f, distance, k_Tolerance);
            Assert.AreEqual(0f, yaw, k_Tolerance);
            Assert.That(model.SteerAngle, Is.GreaterThan(0f), "the wheels still turn");
        }

        [Test]
        public void SteeringRightWhileDrivingForwardTurnsRight()
        {
            var model = NewModel();
            Run(model, 3f, 1f);

            var totalYaw = 0f;
            for (var i = 0; i < 60; i++)
            {
                model.Step(1f, 1f, false, k_Step, out var yaw);
                totalYaw += yaw;
            }

            Assert.That(totalYaw, Is.GreaterThan(0f));
        }

        [Test]
        public void SteeringRightWhileReversingTurnsTheOtherWay()
        {
            var model = NewModel();
            Run(model, 3f, -1f);

            var totalYaw = 0f;
            for (var i = 0; i < 60; i++)
            {
                model.Step(-1f, 1f, false, k_Step, out var yaw);
                totalYaw += yaw;
            }

            Assert.That(totalYaw, Is.LessThan(0f));
        }

        [Test]
        public void WheelsTurnLessAtTopSpeed()
        {
            var settings = new TruckDriveSettings();
            var slow = new TruckDriveModel(settings);
            var fast = new TruckDriveModel(settings);
            Run(fast, 30f, 1f);

            Run(slow, 2f, 0f, steer: 1f);
            Run(fast, 2f, 1f, steer: 1f);

            Assert.AreEqual(settings.MaxSteerAngle, slow.SteerAngle, k_Tolerance);
            Assert.AreEqual(settings.SteerAngleAtTopSpeed, fast.SteerAngle, k_Tolerance);
        }

        [Test]
        public void DistanceIsSpeedTimesTime()
        {
            var model = NewModel();
            Run(model, 2f, 1f);

            var distance = model.Step(1f, 0f, false, k_Step, out _);

            Assert.AreEqual(model.Speed * k_Step, distance, k_Tolerance);
        }

        [Test]
        public void StopAndResetKillTheSpeed()
        {
            var model = NewModel();
            Run(model, 2f, 1f, steer: 1f);

            model.Stop();
            Assert.AreEqual(0f, model.Speed);
            Assert.That(model.SteerAngle, Is.GreaterThan(0f));

            model.Reset();
            Assert.AreEqual(0f, model.SteerAngle);
        }

        [Test]
        public void TopSpeedScaleMakesABiggerTruckFaster()
        {
            var settings = new TruckDriveSettings();
            var model = new TruckDriveModel(settings) { TopSpeedScale = 1.25f };

            Run(model, 30f, 1f);
            Assert.AreEqual(settings.MaxForwardSpeed * 1.25f, model.Speed, k_Tolerance);

            Run(model, 30f, -1f);
            Assert.AreEqual(-settings.MaxReverseSpeed * 1.25f, model.Speed, k_Tolerance);
        }

        [Test]
        public void ZeroTimeStepDoesNothing()
        {
            var model = NewModel();

            var distance = model.Step(1f, 1f, false, 0f, out var yaw);

            Assert.AreEqual(0f, distance);
            Assert.AreEqual(0f, yaw);
            Assert.AreEqual(0f, model.Speed);
        }
    }
}
