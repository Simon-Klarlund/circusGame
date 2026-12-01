using System.Reflection;
using CircusGame.Settings;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CircusGame.UI
{
    /// <summary>
    /// Per-machine graphics settings (PERF-1 to PERF-3): a quality preset, render scale, VSync and an FPS cap. Stored in
    /// PlayerPrefs and applied at startup. The preset is applied to a runtime copy of the active URP asset, so the
    /// project's asset is never changed (also not in the Editor). Drawn inside the settings panel by
    /// <see cref="GameSettings.DrawControls"/>.
    /// </summary>
    public static class GraphicsOptions
    {
        /// <summary>Extra height the graphics controls need in a settings panel.</summary>
        public const float ControlsHeight = 150f;

        const string k_QualityKey = "settings.graphics.quality";
        const string k_RenderScaleKey = "settings.graphics.renderScale";
        const string k_VSyncKey = "settings.graphics.vsync";
        const string k_FpsCapKey = "settings.graphics.fpsCap";

        const BindingFlags k_Private = BindingFlags.Instance | BindingFlags.NonPublic;

        static bool s_Loaded;
        static GraphicsQuality s_Quality = GraphicsPresets.Default;
        static float s_RenderScale = 1f;
        static bool s_VSync = true;
        static int s_FpsCap = GraphicsPresets.DefaultFpsCap;

        static RenderPipelineAsset s_OriginalAsset;
        static UniversalRenderPipelineAsset s_RuntimeAsset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Loaded = false;
            s_Quality = GraphicsPresets.Default;
            s_RenderScale = 1f;
            s_VSync = true;
            s_FpsCap = GraphicsPresets.DefaultFpsCap;
            s_OriginalAsset = null;
            s_RuntimeAsset = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAtStartup()
        {
            EnsureLoaded();
            Application.quitting -= RestoreOriginalAsset;
            Application.quitting += RestoreOriginalAsset;
        }

        public static GraphicsQuality Quality
        {
            get
            {
                EnsureLoaded();
                return s_Quality;
            }
            set
            {
                EnsureLoaded();
                s_Quality = GraphicsPresets.ClampQuality((int)value);
                // Picking a preset also resets the render scale to the preset's own value.
                s_RenderScale = GraphicsPresets.For(s_Quality).RenderScale;
                PlayerPrefs.SetInt(k_QualityKey, (int)s_Quality);
                PlayerPrefs.SetFloat(k_RenderScaleKey, s_RenderScale);
                ApplyPipeline();
            }
        }

        /// <summary>Internal render resolution from 0.5 to 1 of the window. The UI is always drawn at full resolution.</summary>
        public static float RenderScale
        {
            get
            {
                EnsureLoaded();
                return s_RenderScale;
            }
            set
            {
                EnsureLoaded();
                s_RenderScale = GraphicsPresets.ClampRenderScale(value);
                PlayerPrefs.SetFloat(k_RenderScaleKey, s_RenderScale);
                if (s_RuntimeAsset != null)
                {
                    s_RuntimeAsset.renderScale = s_RenderScale;
                }
            }
        }

        public static bool VSync
        {
            get
            {
                EnsureLoaded();
                return s_VSync;
            }
            set
            {
                EnsureLoaded();
                s_VSync = value;
                PlayerPrefs.SetInt(k_VSyncKey, value ? 1 : 0);
                ApplyFrameRate();
            }
        }

        /// <summary>FPS cap used when VSync is off (0 = no cap).</summary>
        public static int FpsCap
        {
            get
            {
                EnsureLoaded();
                return s_FpsCap;
            }
            set
            {
                EnsureLoaded();
                s_FpsCap = GraphicsPresets.ClampFpsCap(value);
                PlayerPrefs.SetInt(k_FpsCapKey, s_FpsCap);
                ApplyFrameRate();
            }
        }

        /// <summary>Draws the graphics controls inside a GUILayout area. Call after <see cref="UiTheme.Apply"/>.</summary>
        public static void DrawControls()
        {
            GUILayout.Label("Graphics", UiTheme.Small);
            var quality = GUILayout.Toolbar((int)Quality, GraphicsPresets.Labels);
            if (quality != (int)Quality)
            {
                Quality = (GraphicsQuality)quality;
                UiTheme.PlayClick();
            }

            GUILayout.Space(4f);
            GUILayout.Label($"Resolution: {Mathf.RoundToInt(RenderScale * 100f)} %", UiTheme.Small);
            var scale = GUILayout.HorizontalSlider(RenderScale, GraphicsPresets.MinRenderScale, GraphicsPresets.MaxRenderScale);
            if (!Mathf.Approximately(GraphicsPresets.ClampRenderScale(scale), RenderScale))
            {
                RenderScale = scale;
            }

            GUILayout.Space(4f);
            var vsync = GUILayout.Toggle(VSync, " VSync");
            if (vsync != VSync)
            {
                VSync = vsync;
                UiTheme.PlayClick();
            }

            if (!VSync)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("FPS cap", UiTheme.Small, GUILayout.Width(58f));
                var caps = GraphicsPresets.FpsCaps;
                for (var i = 0; i < caps.Length; i++)
                {
                    var selected = caps[i] == FpsCap;
                    if (GUILayout.Toggle(selected, GraphicsPresets.FpsCapLabel(caps[i]), GUI.skin.button) && !selected)
                    {
                        FpsCap = caps[i];
                        UiTheme.PlayClick();
                    }
                }

                GUILayout.EndHorizontal();
            }
        }

        static void EnsureLoaded()
        {
            if (s_Loaded)
            {
                return;
            }

            s_Loaded = true;
            s_Quality = GraphicsPresets.ClampQuality(PlayerPrefs.GetInt(k_QualityKey, (int)GraphicsPresets.Default));
            s_RenderScale = GraphicsPresets.ClampRenderScale(
                PlayerPrefs.GetFloat(k_RenderScaleKey, GraphicsPresets.For(s_Quality).RenderScale));
            s_VSync = PlayerPrefs.GetInt(k_VSyncKey, 1) != 0;
            s_FpsCap = GraphicsPresets.ClampFpsCap(PlayerPrefs.GetInt(k_FpsCapKey, GraphicsPresets.DefaultFpsCap));
            ApplyPipeline();
            ApplyFrameRate();
        }

        static void ApplyFrameRate()
        {
            QualitySettings.vSyncCount = s_VSync ? 1 : 0;
            // With VSync on Unity ignores targetFrameRate; -1 is "platform default" (uncapped on PC).
            Application.targetFrameRate = s_VSync || s_FpsCap <= 0 ? -1 : s_FpsCap;
        }

        static void ApplyPipeline()
        {
            var asset = RuntimeAsset();
            var profile = GraphicsPresets.For(s_Quality);
            QualitySettings.lodBias = profile.LodBias;
            if (asset == null)
            {
                return;
            }

            asset.renderScale = s_RenderScale;
            asset.msaaSampleCount = profile.Msaa;
            asset.shadowDistance = profile.ShadowDistance;
            asset.shadowCascadeCount = profile.ShadowCascades;

            // These three only have internal setters in URP, so set the serialized fields (names as in PC_RPAsset.asset).
            // If a URP update renames them, the preset just leaves them as they are.
            SetField(asset, "m_MainLightShadowmapResolution", profile.ShadowResolution);
            SetField(asset, "m_AdditionalLightsShadowmapResolution", profile.ShadowResolution);
            SetField(asset, "m_SoftShadowsSupported", profile.SoftShadows);
            SetField(asset, "m_AdditionalLightShadowsSupported", profile.AdditionalLightShadows);
        }

        /// <summary>A copy of the quality level's URP asset, made once and set as the active pipeline.</summary>
        static UniversalRenderPipelineAsset RuntimeAsset()
        {
            if (s_RuntimeAsset != null)
            {
                return s_RuntimeAsset;
            }

            var source = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            if (source is not UniversalRenderPipelineAsset urp)
            {
                return null;
            }

            s_OriginalAsset = QualitySettings.renderPipeline;
            s_RuntimeAsset = Object.Instantiate(urp);
            s_RuntimeAsset.name = $"{urp.name} (runtime)";
            s_RuntimeAsset.hideFlags = HideFlags.DontSave;
            QualitySettings.renderPipeline = s_RuntimeAsset;
            return s_RuntimeAsset;
        }

        /// <summary>Puts the project's own asset back when play stops, so the Editor never keeps the runtime copy.</summary>
        static void RestoreOriginalAsset()
        {
            if (s_RuntimeAsset != null && QualitySettings.renderPipeline == s_RuntimeAsset)
            {
                QualitySettings.renderPipeline = s_OriginalAsset;
            }
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, k_Private);
            if (field == null)
            {
                return;
            }

            if (field.FieldType.IsEnum)
            {
                value = System.Enum.ToObject(field.FieldType, value);
            }

            if (field.FieldType.IsAssignableFrom(value.GetType()))
            {
                field.SetValue(target, value);
            }
        }
    }
}
