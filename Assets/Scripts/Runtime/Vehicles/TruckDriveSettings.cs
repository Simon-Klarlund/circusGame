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
        [Tooltip("Topfart fremad (m/s). 11 m/s er ca. 40 km/t.")]
        [SerializeField] float m_MaxForwardSpeed = 11f;

        [Tooltip("Topfart i bakgear (m/s).")]
        [SerializeField] float m_MaxReverseSpeed = 4f;

        [Tooltip("Acceleration med speederen i bund (m/s²).")]
        [SerializeField] float m_Acceleration = 4.5f;

        [Tooltip("Opbremsning, når man trykker den modsatte vej (m/s²).")]
        [SerializeField] float m_BrakeDeceleration = 12f;

        [Tooltip("Hvor hurtigt lastbilen ruller ud uden speeder (m/s²).")]
        [SerializeField] float m_RollingDeceleration = 2.5f;

        [Tooltip("Opbremsning med håndbremsen (m/s²).")]
        [SerializeField] float m_HandbrakeDeceleration = 16f;

        [Tooltip("Afstand mellem for- og bagaksel (m). Længere = større vendecirkel.")]
        [SerializeField] float m_Wheelbase = 5.4f;

        [Tooltip("Største hjulvinkel ved lav fart (grader).")]
        [SerializeField] float m_MaxSteerAngle = 34f;

        [Tooltip("Største hjulvinkel ved topfart (grader), så den ikke vælter rundt i høj fart.")]
        [SerializeField] float m_SteerAngleAtTopSpeed = 12f;

        [Tooltip("Hvor hurtigt rattet drejer hjulene (grader/s).")]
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
