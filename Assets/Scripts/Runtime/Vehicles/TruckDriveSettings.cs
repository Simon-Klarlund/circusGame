using System;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Tuning for <see cref="TruckDriveModel"/>. All numbers are first guesses for an old, slow circus truck and are
    /// meant to be tuned after a playtest.
    /// </summary>
    [Serializable]
    public sealed class TruckDriveSettings
    {
        [Tooltip("Top forward speed (m/s). 11 m/s is about 40 km/h.")]
        [SerializeField] float m_MaxForwardSpeed = 11f;

        [Tooltip("Top reverse speed (m/s).")]
        [SerializeField] float m_MaxReverseSpeed = 4f;

        [Tooltip("Acceleration with the throttle floored (m/s²).")]
        [SerializeField] float m_Acceleration = 4.5f;

        [Tooltip("Braking when pressing the opposite direction (m/s²).")]
        [SerializeField] float m_BrakeDeceleration = 12f;

        [Tooltip("How fast the truck coasts to a stop without throttle (m/s²).")]
        [SerializeField] float m_RollingDeceleration = 2.5f;

        [Tooltip("Braking with the handbrake (m/s²).")]
        [SerializeField] float m_HandbrakeDeceleration = 8f;

        [Tooltip("Distance between front and rear axle (m). Longer = bigger turning circle.")]
        [SerializeField] float m_Wheelbase = 5.4f;

        [Tooltip("Maximum wheel angle at low speed (degrees).")]
        [SerializeField] float m_MaxSteerAngle = 34f;

        [Tooltip("Maximum wheel angle at top speed (degrees), so it doesn't roll over at high speed.")]
        [SerializeField] float m_SteerAngleAtTopSpeed = 12f;

        [Tooltip("How fast the steering wheel turns the wheels (degrees/s).")]
        [SerializeField] float m_SteerSpeed = 110f;

        public float MaxForwardSpeed => Mathf.Max(0.1f, m_MaxForwardSpeed);
        public float MaxReverseSpeed => Mathf.Max(0f, m_MaxReverseSpeed);
        public float Acceleration => Mathf.Max(0f, m_Acceleration);
        public float BrakeDeceleration => Mathf.Max(0f, m_BrakeDeceleration);
        public float RollingDeceleration => Mathf.Max(0f, m_RollingDeceleration);
        public float HandbrakeDeceleration => Mathf.Max(0f, m_HandbrakeDeceleration);
        public float Wheelbase => Mathf.Max(0.5f, m_Wheelbase);
        public float MaxSteerAngle => Mathf.Clamp(m_MaxSteerAngle, 0f, 60f);
        public float SteerAngleAtTopSpeed => Mathf.Clamp(m_SteerAngleAtTopSpeed, 0f, MaxSteerAngle);
        public float SteerSpeed => Mathf.Max(0f, m_SteerSpeed);
    }
}
