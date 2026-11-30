using CircusGame.DayNight;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// The sky and the air: a Poly Haven sunset HDRI by day and a night sky by night as the skybox, with the city's dusty
    /// haze as fog. It follows <see cref="DayNightCycle"/> (which still moves the sun and dims the ambient light) and
    /// only switches when the phase changes, because refreshing the ambient light from the sky is not free.
    /// </summary>
    public sealed class SkyAtmosphere : MonoBehaviour
    {
        const float k_NightFogScale = 0.6f;

        ArtLibrary m_Art;
        CityPalette m_Palette;
        bool? m_ShowingNight;

        public void Initialize(ArtLibrary art, CityPalette palette)
        {
            m_Art = art;
            m_Palette = palette;
            Apply(false);
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            var night = cycle != null && cycle.IsRunning && cycle.State.IsNight;
            if (m_ShowingNight != night)
            {
                Apply(night);
            }
        }

        void Apply(bool night)
        {
            m_ShowingNight = night;
            if (m_Art == null)
            {
                return;
            }

            var sky = night ? m_Art.NightSky : m_Art.DaySky;
            if (sky != null && sky.shader != null && sky.shader.isSupported)
            {
                RenderSettings.skybox = sky;
                RenderSettings.ambientMode = AmbientMode.Skybox;
                DynamicGI.UpdateEnvironment();
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = night ? m_Palette.NightFog : m_Palette.DayFog;
            RenderSettings.fogStartDistance = m_Palette.FogStart * (night ? k_NightFogScale : 1f);
            RenderSettings.fogEndDistance = m_Palette.FogEnd * (night ? k_NightFogScale : 1f);
        }
    }
}
