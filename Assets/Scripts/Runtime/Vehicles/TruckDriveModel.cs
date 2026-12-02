using System;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Arcade driving for the truck: speed along its own forward axis and a simple bicycle model for turning.
    /// No physics engine, no tyre grip, no damage, so it behaves the same on every machine and is easy to tune.
    /// <see cref="TruckController"/> runs it on whichever machine owns the truck and handles collisions.
    /// </summary>
    public sealed class TruckDriveModel
    {
        readonly TruckDriveSettings m_Settings;

        public TruckDriveModel(TruckDriveSettings settings)
        {
            m_Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Signed speed in m/s along the truck's forward axis; negative is reversing.</summary>
        public float Speed { get; private set; }

        /// <summary>Multiplies top speed forwards and backwards; a bigger truck (#76) is a bit faster.</summary>
        public float TopSpeedScale { get; set; } = 1f;

        /// <summary>Current front-wheel angle in degrees; positive turns right.</summary>
        public float SteerAngle { get; private set; }

        /// <summary>
        /// Advances the truck by <paramref name="deltaTime"/>.
        /// </summary>
        /// <param name="throttle">-1 (reverse / brake) to 1 (forward). Pressing against the direction of travel brakes first.</param>
        /// <param name="steer">-1 (left) to 1 (right).</param>
        /// <param name="handbrake">Brakes hard and ignores the throttle.</param>
        /// <param name="yawDegrees">How far the truck turns this step, in degrees around up (positive is right).</param>
        /// <returns>How far the truck moves along its forward axis this step, in metres (negative is backwards).</returns>
        public float Step(float throttle, float steer, bool handbrake, float deltaTime, out float yawDegrees)
        {
            yawDegrees = 0f;
            if (deltaTime <= 0f)
            {
                return 0f;
            }

            throttle = Mathf.Clamp(throttle, -1f, 1f);
            steer = Mathf.Clamp(steer, -1f, 1f);

            Speed = NextSpeed(throttle, handbrake, deltaTime);

            var speedFraction = Mathf.Clamp01(Mathf.Abs(Speed) / MaxForwardSpeed);
            var maxAngle = Mathf.Lerp(m_Settings.MaxSteerAngle, m_Settings.SteerAngleAtTopSpeed, speedFraction);
            SteerAngle = Mathf.MoveTowards(SteerAngle, steer * maxAngle, m_Settings.SteerSpeed * deltaTime);

            var distance = Speed * deltaTime;

            // Bicycle model: yaw rate = speed / wheelbase * tan(wheel angle). Reversing turns the other way by itself.
            yawDegrees = distance / m_Settings.Wheelbase * Mathf.Tan(SteerAngle * Mathf.Deg2Rad) * Mathf.Rad2Deg;
            return distance;
        }

        /// <summary>Kills the speed, for example when the truck hits a wall. The wheels stay turned.</summary>
        public void Stop()
        {
            Speed = 0f;
        }

        /// <summary>Back to standing still with straight wheels, for example when someone else takes over driving.</summary>
        public void Reset()
        {
            Speed = 0f;
            SteerAngle = 0f;
        }

        float SpeedScale => Mathf.Max(0.1f, TopSpeedScale);

        float MaxForwardSpeed => m_Settings.MaxForwardSpeed * SpeedScale;

        float NextSpeed(float throttle, bool handbrake, float deltaTime)
        {
            var speed = Speed;

            if (handbrake)
            {
                return Mathf.MoveTowards(speed, 0f, m_Settings.HandbrakeDeceleration * deltaTime);
            }

            if (Mathf.Approximately(throttle, 0f))
            {
                return Mathf.MoveTowards(speed, 0f, m_Settings.RollingDeceleration * deltaTime);
            }

            // Pressing against the direction of travel brakes to a stop before the truck changes direction.
            if (speed * throttle < 0f)
            {
                return Mathf.MoveTowards(speed, 0f, m_Settings.BrakeDeceleration * deltaTime);
            }

            var target = throttle > 0f ? throttle * MaxForwardSpeed : throttle * m_Settings.MaxReverseSpeed * SpeedScale;
            if (Mathf.Abs(speed) > Mathf.Abs(target))
            {
                return Mathf.MoveTowards(speed, target, m_Settings.RollingDeceleration * deltaTime);
            }

            // POL-21: a heavy truck pulls hard from a stop and eases into its top speed instead of hitting it.
            var rate = m_Settings.Acceleration * Mathf.Lerp(1f, 0.35f, Mathf.Abs(speed) / Mathf.Abs(target));
            return Mathf.MoveTowards(speed, target, rate * deltaTime);
        }
    }
}
