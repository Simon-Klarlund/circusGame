using System;

namespace CircusGame.Audio
{
    /// <summary>
    /// Turns a truck's speed into engine and tyre sound levels: pitch and volume follow speed and how hard the truck
    /// is accelerating, and hard braking above walking pace gives a skid. It only looks at the truck's speed, so it works
    /// the same for the driver and for every player who just hears the truck (their copy of the truck only has its
    /// position). Engine-free so it can be tested; the runtime <c>TruckAudio</c> feeds it every frame.
    /// </summary>
    public sealed class EngineSoundModel
    {
        float m_PreviousSpeed;
        bool m_HasPrevious;
        float m_Acceleration;

        /// <summary>Playback pitch for the engine loop (1 is idle).</summary>
        public float Pitch { get; private set; } = AudioTuning.EnginePitchOff;

        /// <summary>Engine volume from 0 to 1. Zero once the engine has been off for a moment.</summary>
        public float Volume { get; private set; }

        /// <summary>How hard the truck is accelerating, 0 (coasting or braking) to 1 (full throttle).</summary>
        public float Load { get; private set; }

        /// <summary>Tyre squeal volume from 0 to 1.</summary>
        public float SkidVolume { get; private set; }

        /// <summary>True while the tyres are squealing loudly enough to be heard.</summary>
        public bool IsSkidding => SkidVolume > 0.05f;

        /// <summary>Forgets the truck's history, for example when it is teleported or somebody new takes the wheel.</summary>
        public void Reset()
        {
            m_HasPrevious = false;
            m_Acceleration = 0f;
            Load = 0f;
            SkidVolume = 0f;
        }

        /// <summary>Advances the model by <paramref name="deltaTime"/>.</summary>
        /// <param name="speed">Signed speed in m/s along the truck's forward axis (negative when reversing).</param>
        /// <param name="topSpeed">Speed that counts as flat out, in m/s.</param>
        /// <param name="engineOn">True while somebody sits in the driver's seat.</param>
        /// <param name="deltaTime">Seconds since the last step.</param>
        public void Step(float speed, float topSpeed, bool engineOn, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            var raw = m_HasPrevious ? (speed - m_PreviousSpeed) / deltaTime : 0f;
            m_PreviousSpeed = speed;
            m_HasPrevious = true;
            m_Acceleration += (raw - m_Acceleration) * Blend(deltaTime, AudioTuning.AccelerationSmoothing);

            // Acceleration along the direction of travel: positive is speeding up, negative is slowing down.
            var driving = speed >= 0f ? m_Acceleration : -m_Acceleration;
            var speedFraction = Clamp01(Math.Abs(speed) / Math.Max(0.1f, topSpeed));
            Load = engineOn ? Clamp01(driving / AudioTuning.FullLoadAcceleration) : 0f;

            var targetPitch = engineOn
                ? AudioTuning.EnginePitchIdle + (AudioTuning.EnginePitchTop - AudioTuning.EnginePitchIdle) * speedFraction + AudioTuning.EnginePitchLoad * Load
                : AudioTuning.EnginePitchOff;
            var targetVolume = engineOn
                ? AudioTuning.EngineVolumeIdle + (AudioTuning.EngineVolumeTop - AudioTuning.EngineVolumeIdle) * Clamp01(0.6f * speedFraction + 0.4f * Load)
                : 0f;
            Pitch += (targetPitch - Pitch) * Blend(deltaTime, AudioTuning.PitchSmoothing);
            Volume += (targetVolume - Volume) * Blend(deltaTime, AudioTuning.VolumeSmoothing);
            if (!engineOn && Volume < 0.01f)
            {
                Volume = 0f;
            }

            var braking = -driving;
            var skidding = Math.Abs(speed) > AudioTuning.SkidMinSpeed && braking > AudioTuning.SkidMinDeceleration;
            var targetSkid = skidding ? Clamp01(0.4f + 0.6f * speedFraction) : 0f;
            var tau = targetSkid > SkidVolume ? AudioTuning.SkidVolumeAttack : AudioTuning.SkidVolumeRelease;
            SkidVolume += (targetSkid - SkidVolume) * Blend(deltaTime, tau);
            if (SkidVolume < 0.01f)
            {
                SkidVolume = 0f;
            }
        }

        /// <summary>Frame-rate independent share of the way to a target after <paramref name="deltaTime"/> with time constant <paramref name="tau"/>.</summary>
        static float Blend(float deltaTime, float tau) =>
            tau <= 0f ? 1f : 1f - (float)Math.Exp(-deltaTime / tau);

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
