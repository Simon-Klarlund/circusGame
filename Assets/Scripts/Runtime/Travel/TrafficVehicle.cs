using UnityEngine;

namespace CircusGame.Travel
{
    /// <summary>
    /// A decorative vehicle that drives the oncoming lane up and down the road (POL-24). Position comes from the clock
    /// alone, so every machine sees the traffic in the same place without any message. It has no collider.
    /// </summary>
    sealed class TrafficVehicle : MonoBehaviour
    {
        float m_Speed;
        float m_Near;
        float m_Far;
        float m_Offset;
        float m_X;
        float m_Bob;

        public void Setup(float speed, float near, float far, float offset, float x)
        {
            m_Speed = speed;
            m_Near = near;
            m_Far = far;
            m_Offset = offset;
            m_X = x;
            Place();
        }

        void Update()
        {
            Place();
        }

        void Place()
        {
            var span = Mathf.Max(1f, m_Far - m_Near);
            var travelled = (Time.time * m_Speed + m_Offset) % span;
            // A tiny bounce so the vehicle reads as driving over a rough road rather than sliding.
            m_Bob = Mathf.Sin(Time.time * 9f + m_Offset) * 0.015f;
            transform.localPosition = new Vector3(m_X, m_Bob, m_Far - travelled);
            transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }
}
