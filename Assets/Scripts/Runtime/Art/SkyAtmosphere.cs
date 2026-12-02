using CircusGame.DayNight;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// The sky and the air: a Poly Haven sunset HDRI by day and a night sky by night as the skybox, with the city's dusty
    /// haze as fog. It follows <see cref="DayNightCycle"/> (which still moves the sun and dims the ambient light) and
    /// only switches the skybox when the phase changes, because refreshing the ambient light from the sky is not free.
    /// The fog blends with the time of day (GFX-1): it turns into a warm orange haze at dawn and dusk and slides into the
    /// night fog instead of jumping when the phase changes.
    /// </summary>
    public sealed class SkyAtmosphere : MonoBehaviour
    {
        const float k_NightFogScale = 0.6f;
        const float k_GoldenFogScale = 0.85f;
        const float k_FogUpdateSeconds = 0.25f;

        static readonly Color k_GoldenHaze = new Color(0.95f, 0.62f, 0.36f);

        ArtLibrary m_Art;
        CityPalette m_Palette;
        bool? m_ShowingNight;
        float m_NextFogUpdate;

        public void Initialize(ArtLibrary art, CityPalette palette)
        {
            m_Art = art;
            m_Palette = palette;
            Apply(false);
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            var night = cycle != null && cycle.HasLook && cycle.LookState.IsNight;
            if (m_ShowingNight != night)
            {
                Apply(night);
            }

            if (Time.unscaledTime >= m_NextFogUpdate)
            {
                m_NextFogUpdate = Time.unscaledTime + k_FogUpdateSeconds;
                ApplyFog(ScreenGrade.CurrentLook());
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
            ApplyFog(ScreenGrade.CurrentLook());
        }

        void ApplyFog(TimeOfDayLook look)
        {
            var golden = Color.Lerp(m_Palette.DayFog, k_GoldenHaze, 0.55f);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(m_Palette.DayFog, golden, look.Golden), m_Palette.NightFog, look.Night);
            var scale = Mathf.Lerp(Mathf.Lerp(1f, k_GoldenFogScale, look.Golden), k_NightFogScale, look.Night);
            RenderSettings.fogStartDistance = m_Palette.FogStart * scale;
            RenderSettings.fogEndDistance = m_Palette.FogEnd * scale;
        }
    }
}
