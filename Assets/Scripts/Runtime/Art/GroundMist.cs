using CircusGame.Settings;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Low night mist over the yard (GFX-13): big, faint, bluish smoke sprites that hang just above the ground around the
    /// local player and thicken as the night deepens, so the moonlit yard reads soft and painterly instead of flat. One
    /// local particle system on its own object follows the camera at ground height. Only on the Høj and Ultra presets,
    /// because the large sprites cost overdraw. Pure decoration, nothing is networked.
    /// </summary>
    public sealed class GroundMist : MonoBehaviour
    {
        const float k_Radius = 14f;
        const float k_EyeHeight = 1.6f;
        const float k_UpdateSeconds = 0.5f;
        const float k_FullRate = 3f;

        static readonly Color k_Mist = new Color(0.62f, 0.7f, 0.86f, 0.09f);

        ParticleSystem m_System;
        float m_NextUpdate;

        /// <summary>Builds the emitter; disables itself if the smoke texture is missing.</summary>
        public void Initialize(ArtLibrary art)
        {
            if (art == null || art.SmokeParticle == null)
            {
                enabled = false;
                return;
            }

            m_System = ParticleFx.Loop("Ground mist", transform, Vector3.zero, 0f, new ParticleFx.Settings
            {
                Texture = art.SmokeParticle,
                ColorA = k_Mist,
                ColorB = k_Mist * 0.8f,
                Lifetime = new Vector2(10f, 16f),
                Speed = new Vector2(0.03f, 0.1f),
                Size = new Vector2(3f, 5f),
                Gravity = 0f,
                Radius = k_Radius,
                EndSize = 1.6f,
            });

            if (m_System == null)
            {
                enabled = false;
                return;
            }

            // A flat disc around the player instead of a ball, so the mist stays at knee height.
            var shape = m_System.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = k_Radius;
            shape.rotation = new Vector3(90f, 0f, 0f);
            Refresh();
        }

        void LateUpdate()
        {
            if (m_System == null)
            {
                return;
            }

            var camera = Camera.main;
            if (camera != null)
            {
                transform.position = camera.transform.position + Vector3.down * (k_EyeHeight - 0.35f);
            }

            if (Time.unscaledTime >= m_NextUpdate)
            {
                m_NextUpdate = Time.unscaledTime + k_UpdateSeconds;
                Refresh();
            }
        }

        void Refresh()
        {
            var quality = GraphicsOptions.Quality;
            var allowed = quality == GraphicsQuality.High || quality == GraphicsQuality.Ultra;
            var emission = m_System.emission;
            emission.rateOverTime = allowed ? k_FullRate * ScreenGrade.CurrentLook().Night : 0f;
            if (!allowed && m_System.particleCount > 0)
            {
                m_System.Clear();
            }
        }
    }
}
