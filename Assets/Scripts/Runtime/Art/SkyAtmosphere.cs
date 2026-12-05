using CircusGame.DayNight;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// The sky and the air: a warm procedural sky by day (the old sunset HDRI had Venice and a lagoon in it, #346) and a night sky by night as the skybox, with the city's dusty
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
        const float k_FogEyeHeight = 6f;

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

        static readonly Color k_NightSkyFill = new Color(0.16f, 0.20f, 0.32f);
        static readonly Color k_NightEquatorFill = new Color(0.10f, 0.12f, 0.20f);
        static readonly Color k_NightGroundFill = new Color(0.05f, 0.05f, 0.07f);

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

            if (night)
            {
                // The night sky's ambient probe comes out black (photo tour log: L0 0.00), so streets away from lamps were pitch dark. A dim
                // blue moonlit fill instead; DayNightCycle's ambient intensity only scales the skybox mode, so these are the night's values.
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = k_NightSkyFill;
                RenderSettings.ambientEquatorColor = k_NightEquatorFill;
                RenderSettings.ambientGroundColor = k_NightGroundFill;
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

            // The fog distances suit eyes near the ground; the arrival flyover looks down from far higher and its town
            // turned into one flat fog-coloured shape, so the fog thins out with the viewing camera's height. It still
            // ends before the far clip, so the ground's edge melts into the haze instead of cutting off.
            var view = ViewCamera();
            if (view != null)
            {
                var maxLift = Mathf.Max(1f, view.farClipPlane * 0.9f / (m_Palette.FogEnd * scale));
                scale *= Mathf.Clamp(view.transform.position.y / k_FogEyeHeight, 1f, maxLift);
            }
            RenderSettings.fogStartDistance = m_Palette.FogStart * scale;
            RenderSettings.fogEndDistance = m_Palette.FogEnd * scale;
        }

        // The camera that ends up on screen is the enabled one drawn last (cutscene and replay cameras sit above the player's).
        static Camera ViewCamera()
        {
            Camera top = null;
            foreach (var camera in Camera.allCameras)
            {
                if (camera.targetTexture == null && (top == null || camera.depth > top.depth))
                {
                    top = camera;
                }
            }

            return top;
        }
    }
}
