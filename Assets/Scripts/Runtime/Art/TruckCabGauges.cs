using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Moves the cab's gauges and the hanging charm (#452) from how the truck moves, on every machine, so the passenger sees the same needle as the
    /// driver and nothing is networked. The speed is read from the truck's own movement (the physics model only exists on the driver's machine);
    /// the charm swings on a spring pushed by the truck's acceleration. The maths is in <see cref="CabGaugeMath"/>.
    /// </summary>
    sealed class TruckCabGauges : MonoBehaviour
    {
        const float k_NeedleRate = 5f;
        const float k_SwingPerAcceleration = 4f;
        const float k_MaxSwing = 28f;

        Transform m_Speedo;
        Transform m_Fuel;
        Transform m_Temperature;
        Transform m_Charm;
        Quaternion m_SpeedoRest;
        Quaternion m_FuelRest;
        Quaternion m_TemperatureRest;
        Vector3 m_LastPosition;
        Vector3 m_LastVelocity;
        bool m_HasLast;
        float m_Speed;
        float m_Needle;
        float m_Temp = 0.35f;
        SwingSpring m_Roll;
        SwingSpring m_Pitch;

        public void Initialize(Transform speedo, Transform fuel, Transform temperature, Transform charm)
        {
            m_Speedo = speedo;
            m_Fuel = fuel;
            m_Temperature = temperature;
            m_Charm = charm;
            m_SpeedoRest = speedo.localRotation;
            m_FuelRest = fuel.localRotation;
            m_TemperatureRest = temperature.localRotation;
        }

        void Update()
        {
            var dt = Time.deltaTime;
            var position = transform.position;
            if (!m_HasLast || dt <= 0f)
            {
                m_HasLast = true;
                m_LastPosition = position;
                return;
            }

            var velocity = (position - m_LastPosition) / dt;
            m_Speed = CabGaugeMath.EstimateSpeed((position - m_LastPosition).magnitude, dt, m_Speed);
            var acceleration = (velocity - m_LastVelocity) / dt;
            if (velocity.magnitude > CabGaugeMath.MaxPlausibleSpeed)
            {
                acceleration = Vector3.zero;
            }

            m_LastPosition = position;
            m_LastVelocity = velocity.magnitude > CabGaugeMath.MaxPlausibleSpeed ? Vector3.zero : velocity;

            var fraction = CabGaugeMath.SpeedFraction(m_Speed);
            m_Needle = CabGaugeMath.Follow(m_Needle, fraction, dt, k_NeedleRate);
            m_Temp = CabGaugeMath.Follow(m_Temp, CabGaugeMath.TemperatureTarget(fraction), dt, 0.15f);
            Turn(m_Speedo, m_SpeedoRest, CabGaugeMath.NeedleDegrees(m_Needle, CabGaugeMath.SpeedoHalfSweep));
            Turn(m_Fuel, m_FuelRest, CabGaugeMath.NeedleDegrees(0.62f, CabGaugeMath.SmallHalfSweep));
            Turn(m_Temperature, m_TemperatureRest, CabGaugeMath.NeedleDegrees(m_Temp, CabGaugeMath.SmallHalfSweep));

            // A push to the right swings the charm left, a push forwards swings it back.
            var local = transform.InverseTransformDirection(acceleration);
            m_Roll.Step(Mathf.Clamp(-local.x * k_SwingPerAcceleration, -k_MaxSwing, k_MaxSwing), dt, 60f, 4f);
            m_Pitch.Step(Mathf.Clamp(local.z * k_SwingPerAcceleration, -k_MaxSwing, k_MaxSwing), dt, 60f, 4f);
            m_Charm.localRotation = Quaternion.Euler(m_Pitch.Value, 0f, m_Roll.Value);
        }

        // Clockwise as the driver sees the dial is a positive turn about the needle's own z.
        static void Turn(Transform needle, Quaternion rest, float degrees) => needle.localRotation = rest * Quaternion.Euler(0f, 0f, degrees);
    }
}
