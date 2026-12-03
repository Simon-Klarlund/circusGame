using System;

namespace CircusGame.Art
{
    /// <summary>
    /// The cab's moving bits (#452), engine-free: how far the speedometer needle turns for a speed, how a needle follows it, how the truck's
    /// speed is read from how far it moved, and the spring the hanging charm swings on. Local to each machine; nothing is networked.
    /// </summary>
    public static class CabGaugeMath
    {
        /// <summary>The speedometer's last mark (km/h). The truck tops out at about 40 km/h, 50 with the level 2 engine.</summary>
        public const float TopKmh = 60f;

        /// <summary>Half the speedometer's sweep: the needle goes from minus this to plus this degrees clockwise from straight up.</summary>
        public const float SpeedoHalfSweep = 55f;

        /// <summary>Half the sweep of the small fuel and temperature dials (degrees).</summary>
        public const float SmallHalfSweep = 40f;

        /// <summary>A speed this fast between two frames is a teleport (the road trip moves the truck), not driving (m/s).</summary>
        public const float MaxPlausibleSpeed = 40f;

        /// <summary>0 to 1 along the speedometer for a speed in metres per second (reversing reads like going forwards).</summary>
        public static float SpeedFraction(float metresPerSecond) => Clamp01(Math.Abs(metresPerSecond) * 3.6f / TopKmh);

        /// <summary>The needle's angle in degrees clockwise from straight up for a place on the scale (0 to 1).</summary>
        public static float NeedleDegrees(float fraction, float halfSweep) => -halfSweep + 2f * halfSweep * Clamp01(fraction);

        /// <summary>The speed the truck moved at, or <paramref name="previous"/> when the step is a teleport or no time passed.</summary>
        public static float EstimateSpeed(float distance, float deltaTime, float previous)
        {
            if (deltaTime <= 0f)
            {
                return previous;
            }

            var speed = distance / deltaTime;
            return speed > MaxPlausibleSpeed ? previous : speed;
        }

        /// <summary>A value that eases towards a target at <paramref name="rate"/> per second and never overshoots (frame-rate independent).</summary>
        public static float Follow(float current, float target, float deltaTime, float rate) =>
            current + (target - current) * (1f - (float)Math.Exp(-Math.Max(0f, rate) * Math.Max(0f, deltaTime)));

        /// <summary>The temperature needle's place: a little warm when parked, warmer the harder the engine works.</summary>
        public static float TemperatureTarget(float speedFraction) => 0.35f + 0.3f * Clamp01(speedFraction);

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>A damped spring (the charm's swing, in degrees): pushed to a target angle, it swings past and settles.</summary>
    public struct SwingSpring
    {
        public float Value;
        public float Velocity;

        /// <summary>Largest step simulated at once, so a long frame cannot blow the spring up.</summary>
        const float k_MaxStep = 0.05f;

        public void Step(float target, float deltaTime, float stiffness, float damping)
        {
            var left = Math.Min(Math.Max(deltaTime, 0f), 0.25f);
            while (left > 0f)
            {
                var h = Math.Min(left, k_MaxStep);
                Velocity += ((target - Value) * stiffness - Velocity * damping) * h;
                Value += Velocity * h;
                left -= h;
            }
        }
    }
}
