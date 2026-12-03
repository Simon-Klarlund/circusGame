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
    /// The grade follows the time of day smoothly (GFX-1, <see cref="ScreenGradeValues"/>): hot and golden at dawn and
    /// dusk, soft at noon, cool and dark at night with blue shadows and warm highlights so lamps stand out.
    /// The city palette tints it lightly (AD2).
    /// </summary>
    public sealed class ScreenGrade : MonoBehaviour
    {
        const float k_CameraPollSeconds = 1f;
        const float k_GradeUpdateSeconds = 0.2f;
        const float k_CityTint = 0.12f;

        static readonly Color k_Neutral = new Color(0.5f, 0.5f, 0.5f);
        static readonly Color k_NightShadows = new Color(0.36f, 0.44f, 0.62f);
        static readonly Color k_GoldenHighlights = new Color(0.66f, 0.52f, 0.36f);
        static readonly Color k_LampHighlights = new Color(0.6f, 0.52f, 0.42f);

        WhiteBalance m_WhiteBalance;
        ColorAdjustments m_Colour;
        Bloom m_Bloom;
        Vignette m_Vignette;
        SplitToning m_SplitToning;
        float m_NextCameraPoll;
        float m_NextGradeUpdate;

        public void Initialize(CityPalette palette)
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "City grade";

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            m_Bloom = profile.Add<Bloom>(true);
            m_Bloom.threshold.Override(1.0f);
            m_Bloom.scatter.Override(0.68f);
            m_Bloom.tint.Override(new Color(1f, 0.9f, 0.75f));

            m_Colour = profile.Add<ColorAdjustments>(true);
            m_Colour.colorFilter.Override(Color.Lerp(new Color(1f, 0.96f, 0.9f), palette.DayFog, k_CityTint));

            m_WhiteBalance = profile.Add<WhiteBalance>(true);

            m_SplitToning = profile.Add<SplitToning>(true);
            m_SplitToning.balance.Override(-15f);

            m_Vignette = profile.Add<Vignette>(true);
            m_Vignette.smoothness.Override(0.45f);
            m_Vignette.color.Override(new Color(0.12f, 0.07f, 0.04f));

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);

            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;

            Apply(CurrentLook());
        }

        /// <summary>The look for the cycle's current moment, or noon when no cycle runs.</summary>
        public static TimeOfDayLook CurrentLook()
        {
            var cycle = DayNightCycle.Current;
            var look = cycle != null && cycle.HasLook ? TimeOfDayLook.For(cycle.LookState) : TimeOfDayLook.Noon;
            if (DuskBlend <= 0f)
            {
                return look;
            }

            // The opening (AR-1) is at dusk: golden light, whatever the clock says.
            return new TimeOfDayLook(Mathf.Max(look.Golden, DuskBlend), look.Night * (1f - DuskBlend));
        }

        /// <summary>0 to 1: how much of the opening's dusk look is laid over the clock's (set by the opening mood).</summary>
        public static float DuskBlend { get; set; }

        /// <summary>0 to 1: "lights down" for a show (#477): darkens the grade in daylight so the spotlight reads. Set by <see cref="ShowSpotlight"/>.</summary>
        public static float ShowDim { get; set; }

        const float k_ShowDimExposure = 1.1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            DuskBlend = 0f;
            ShowDim = 0f;
        }

        void Update()
        {
            if (m_Colour != null && Time.unscaledTime >= m_NextGradeUpdate)
            {
                m_NextGradeUpdate = Time.unscaledTime + k_GradeUpdateSeconds;
                Apply(CurrentLook());
            }

            if (Time.unscaledTime >= m_NextCameraPoll)
            {
                m_NextCameraPoll = Time.unscaledTime + k_CameraPollSeconds;
                EnablePostProcessing();
            }
        }

        void Apply(TimeOfDayLook look)
        {
            var values = ScreenGradeValues.For(look);
            m_WhiteBalance.temperature.Override(values.Temperature);
            m_Colour.saturation.Override(values.Saturation);
            m_Colour.contrast.Override(values.Contrast);
            m_Colour.postExposure.Override(values.Exposure - k_ShowDimExposure * ShowDim);
            m_Bloom.intensity.Override(values.Bloom);
            m_Vignette.intensity.Override(Mathf.Min(0.6f, values.Vignette + 0.2f * ShowDim));

            var highlights = Color.Lerp(Color.Lerp(k_Neutral, k_GoldenHighlights, look.Golden), k_LampHighlights, look.Night);
            m_SplitToning.highlights.Override(highlights);
            m_SplitToning.shadows.Override(Color.Lerp(k_Neutral, k_NightShadows, look.Night));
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
