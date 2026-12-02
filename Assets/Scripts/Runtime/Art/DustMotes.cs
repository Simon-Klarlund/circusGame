using CircusGame.Settings;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// "Braila i støv" in the air (GFX-2): slow, warm dust specks drifting around the local camera, thickest in the golden
    /// light at dawn and dusk and thin and bluish at night. One local particle system follows the camera; the particles
    /// live in world space, so walking through them looks right. How many there are follows the graphics preset
    /// (none on Lav). Pure decoration, nothing is networked.
    /// </summary>
    public sealed class DustMotes : MonoBehaviour
    {
        const float k_Radius = 9f;
        const float k_UpdateSeconds = 0.5f;

        static readonly Color k_DayDust = new Color(1f, 0.9f, 0.72f, 0.35f);
        static readonly Color k_GoldenDust = new Color(1f, 0.74f, 0.42f, 0.55f);
        static readonly Color k_NightDust = new Color(0.7f, 0.78f, 1f, 0.18f);

        ParticleSystem m_System;
        float m_NextUpdate;

        public void Initialize(ArtLibrary art, CityPalette palette)
        {
            m_System = ParticleFx.Loop("Dust motes", transform, Vector3.zero, 0f, new ParticleFx.Settings
            {
                Texture = art.DustParticle,
                ColorA = k_DayDust,
                ColorB = k_DayDust * palette.Dust,
                Lifetime = new Vector2(6f, 11f),
                Speed = new Vector2(0.02f, 0.12f),
                Size = new Vector2(0.025f, 0.07f),
                Gravity = -0.003f,
                Radius = k_Radius,
                EndSize = 1f,
            });

            if (m_System == null)
            {
                enabled = false;
                return;
            }

            var noise = m_System.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.05f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            Refresh();
        }

        /// <summary>Specks per second at full strength for a preset.</summary>
        static float RateFor(GraphicsQuality quality)
        {
            switch (quality)
            {
                case GraphicsQuality.Low: return 0f;
                case GraphicsQuality.Medium: return 8f;
                case GraphicsQuality.High: return 14f;
                default: return 22f;
            }
        }

        void LateUpdate()
        {
            var camera = Camera.main;
            if (camera != null)
            {
                m_System.transform.position = camera.transform.position; // only the specks: the whole Art Dressing (street ring, smoke, spotlight) hangs off this object
            }

            if (Time.unscaledTime >= m_NextUpdate)
            {
                m_NextUpdate = Time.unscaledTime + k_UpdateSeconds;
                Refresh();
            }
        }

        void Refresh()
        {
            var look = ScreenGrade.CurrentLook();
            var strength = Mathf.Lerp(Mathf.Lerp(0.6f, 1.4f, look.Golden), 0.35f, look.Night);
            var emission = m_System.emission;
            emission.rateOverTime = RateFor(GraphicsOptions.Quality) * strength;

            var colour = Color.Lerp(Color.Lerp(k_DayDust, k_GoldenDust, look.Golden), k_NightDust, look.Night);
            var main = m_System.main;
            main.startColor = new ParticleSystem.MinMaxGradient(colour, colour * 0.85f);
        }
    }
}
