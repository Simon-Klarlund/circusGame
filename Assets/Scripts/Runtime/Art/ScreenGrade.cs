using CircusGame.DayNight;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CircusGame.Art
{
    /// <summary>
    /// The film look from direction A: soft bloom (glowing bulbs, cigarette embers, the spotlight), a warm grade,
    /// a gentle vignette and light film grain. The profile is built in code and applied by one global volume. Cameras
    /// made in code don't render post-processing by default, so it switches that on for every camera it finds.
    /// At night the grade turns cooler and a little darker.
    /// </summary>
    public sealed class ScreenGrade : MonoBehaviour
    {
        const float k_CameraPollSeconds = 1f;

        Volume m_Volume;
        WhiteBalance m_WhiteBalance;
        ColorAdjustments m_Colour;
        float m_NextCameraPoll;
        bool? m_Night;

        public void Initialize()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Braila grade";

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.75f));

            m_Colour = profile.Add<ColorAdjustments>(true);
            m_Colour.contrast.Override(10f);
            m_Colour.saturation.Override(-6f);
            m_Colour.colorFilter.Override(new Color(1f, 0.96f, 0.9f));
            m_Colour.postExposure.Override(0f);

            m_WhiteBalance = profile.Add<WhiteBalance>(true);
            m_WhiteBalance.temperature.Override(8f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.12f, 0.07f, 0.04f));

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);

            m_Volume = gameObject.AddComponent<Volume>();
            m_Volume.isGlobal = true;
            m_Volume.priority = 10f;
            m_Volume.sharedProfile = profile;
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            var night = cycle != null && cycle.IsRunning && cycle.State.IsNight;
            if (m_Night != night && m_WhiteBalance != null)
            {
                m_Night = night;
                m_WhiteBalance.temperature.Override(night ? -18f : 8f);
                m_Colour.postExposure.Override(night ? -0.3f : 0f);
            }

            if (Time.unscaledTime >= m_NextCameraPoll)
            {
                m_NextCameraPoll = Time.unscaledTime + k_CameraPollSeconds;
                EnablePostProcessing();
            }
        }

        static void EnablePostProcessing()
        {
            foreach (var camera in Camera.allCameras)
            {
                var data = camera.GetUniversalAdditionalCameraData();
                if (data != null && !data.renderPostProcessing)
                {
                    data.renderPostProcessing = true;
                }
            }
        }
    }
}
