using CircusGame.Settings;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Grubby exhaust smoke from the old truck (GFX-12). A thin puff ticks out of the pipe at idle and a darker plume
    /// rolls out when the truck drives, trailing behind it because the particles live in world space. Speed is measured
    /// from the truck's own movement, so it looks the same on every machine with no sync. Off on the Lav preset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckExhaust : MonoBehaviour
    {
        const float k_IdleRate = 2.5f;
        const float k_RatePerMetrePerSecond = 1.6f;
        const float k_MaxRate = 30f;
        const float k_TeleportMetres = 10f;
        const float k_SpeedSmoothing = 0.25f;
        static readonly Vector3 k_PipeLocal = new Vector3(-0.85f, 0.35f, -4.15f);

        ParticleSystem m_Smoke;
        Vector3 m_LastPosition;
        bool m_HasPosition;
        float m_Speed;
        bool? m_On;

        /// <summary>Builds the emitter; disables itself if the smoke texture is missing.</summary>
        public void Initialize(ArtLibrary art)
        {
            var body = transform.Find("Body");
            if (art == null || art.SmokeParticle == null)
            {
                enabled = false;
                return;
            }

            m_Smoke = ParticleFx.Loop("Exhaust smoke", body != null ? body : transform, k_PipeLocal, k_IdleRate, new ParticleFx.Settings
            {
                Texture = art.SmokeParticle,
                ColorA = new Color(0.42f, 0.4f, 0.38f, 0.32f),
                ColorB = new Color(0.3f, 0.29f, 0.28f, 0.24f),
                Lifetime = new Vector2(1.2f, 2.2f),
                Speed = new Vector2(0.4f, 0.9f),
                Size = new Vector2(0.25f, 0.4f),
                Gravity = -0.04f,
                Radius = 0.05f,
                EndSize = 4f,
            });

            if (m_Smoke == null)
            {
                enabled = false;
                return;
            }

            // Point the pipe backwards and a little down, like a real tailpipe.
            m_Smoke.transform.localRotation = Quaternion.Euler(10f, 180f, 0f);
        }

        void Update()
        {
            if (m_Smoke == null)
            {
                return;
            }

            var on = GraphicsOptions.Quality != GraphicsQuality.Low;
            if (m_On != on)
            {
                m_On = on;
                if (on)
                {
                    m_Smoke.Play();
                }
                else
                {
                    m_Smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (!on)
            {
                return;
            }

            TrackSpeed(Time.deltaTime);
            var emission = m_Smoke.emission;
            emission.rateOverTime = Mathf.Min(k_MaxRate, k_IdleRate + Mathf.Abs(m_Speed) * k_RatePerMetrePerSecond);
        }

        void TrackSpeed(float deltaTime)
        {
            var position = transform.position;
            if (!m_HasPosition || deltaTime <= 0f || (position - m_LastPosition).sqrMagnitude > k_TeleportMetres * k_TeleportMetres)
            {
                // First frame or a teleport (road trip): no speed to measure, and no smoke trail across the map.
                m_HasPosition = true;
                m_LastPosition = position;
                m_Speed = 0f;
                if (deltaTime > 0f)
                {
                    m_Smoke.Clear();
                }

                return;
            }

            var raw = (position - m_LastPosition).magnitude / deltaTime;
            m_LastPosition = position;

            // Remote trucks arrive as network snapshots, so smooth the measured speed.
            m_Speed += (raw - m_Speed) * (1f - Mathf.Exp(-deltaTime / k_SpeedSmoothing));
        }
    }
}
