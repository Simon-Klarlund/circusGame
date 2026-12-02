using System.Collections.Generic;
using CircusGame.Vehicles;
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
        float m_WobbleUntil;

        static readonly List<TrafficVehicle> s_All = new List<TrafficVehicle>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();

        void OnEnable() => s_All.Add(this);

        void OnDisable() => s_All.Remove(this);

        /// <summary>The car a thrown can at this world point hits, if any (AR-4d). Local to this machine, like the traffic itself.</summary>
        public static TrafficVehicle HitBy(Vector3 worldPoint)
        {
            foreach (var car in s_All)
            {
                var local = car.transform.InverseTransformPoint(worldPoint);
                if (TruckRideRules.HitsCar(local.x, local.y, local.z))
                {
                    return car;
                }
            }

            return null;
        }

        /// <summary>A small wobble after a can hit.</summary>
        public void Wobble() => m_WobbleUntil = Time.time + 0.6f;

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
            var roll = Time.time < m_WobbleUntil ? Mathf.Sin(Time.time * 40f) * 4f : 0f;
            transform.localRotation = Quaternion.Euler(0f, 180f, roll);
        }
    }
}
