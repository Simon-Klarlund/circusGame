using CircusGame.Onboarding;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Per-machine player settings (UI-5): master volume, mouse sensitivity, UI size and the display mode (<see cref="DisplaySettings"/>), plus the graphics settings
    /// in <see cref="GraphicsOptions"/> (PERF-1). Stored in PlayerPrefs
    /// and applied at startup, so they survive restarts. Not networked: every player sets their own.
    /// </summary>
    public static class GameSettings
    {
        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        /// <summary>
        /// Extra height <see cref="DrawControls"/> needs on top of the old volume/sensitivity rows: the hint toggle and
        /// reset button (OB-2), the UI size slider and the display rows (UI-11), and the show replay toggle (#20, RP-8).
        /// </summary>
        public const float HintControlsHeight = 54f + 104f + 24f;

        const string k_VolumeKey = "settings.volume";
        const string k_SensitivityKey = "settings.sensitivity";
        const string k_UiScaleKey = "settings.uiScale";
        const string k_ShowReplayKey = "settings.showReplay";

        public const float MinUiScale = 0.75f;
        public const float MaxUiScale = 1.5f;

        static bool s_Loaded;
        static float s_Volume = 1f;
        static float s_Sensitivity = 1f;
        static float s_UiScale = 1f;
        static bool s_ShowReplay = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Loaded = false;
            s_Volume = 1f;
            s_Sensitivity = 1f;
            s_UiScale = 1f;
            s_ShowReplay = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAtStartup() => EnsureLoaded();

        /// <summary>Master volume from 0 to 1 (AudioListener.volume).</summary>
        public static float Volume
        {
            get
            {
                EnsureLoaded();
                return s_Volume;
            }
            set
            {
                EnsureLoaded();
                s_Volume = ClampVolume(value);
                AudioListener.volume = s_Volume;
                PlayerPrefs.SetFloat(k_VolumeKey, s_Volume);
            }
        }

        /// <summary>Multiplier on the player's mouse and stick look speed (1 = the default).</summary>
        public static float Sensitivity
        {
            get
            {
                EnsureLoaded();
                return s_Sensitivity;
            }
            set
            {
                EnsureLoaded();
                s_Sensitivity = ClampSensitivity(value);
                PlayerPrefs.SetFloat(k_SensitivityKey, s_Sensitivity);
            }
        }

        /// <summary>
        /// Multiplier on the size of every HUD panel and menu on top of the automatic resolution scaling (UI-11).
        /// </summary>
        public static float UiScale
        {
            get
            {
                EnsureLoaded();
                return s_UiScale;
            }
            set
            {
                EnsureLoaded();
                s_UiScale = ClampUiScale(value);
                PlayerPrefs.SetFloat(k_UiScaleKey, s_UiScale);
            }
        }

        /// <summary>Show the replay and highlight reel after the act (#20, #21, RP-8). On by default.</summary>
        public static bool ShowReplay
        {
            get
            {
                EnsureLoaded();
                return s_ShowReplay;
            }
            set
            {
                EnsureLoaded();
                s_ShowReplay = value;
                PlayerPrefs.SetInt(k_ShowReplayKey, value ? 1 : 0);
            }
        }

        public static float ClampUiScale(float value) =>
            float.IsNaN(value) ? 1f : Mathf.Clamp(value, MinUiScale, MaxUiScale);

        public static float ClampVolume(float value) => float.IsNaN(value) ? 1f : Mathf.Clamp01(value);

        public static float ClampSensitivity(float value) =>
            float.IsNaN(value) ? 1f : Mathf.Clamp(value, MinSensitivity, MaxSensitivity);

        /// <summary>Writes pending changes to disk (call when a settings panel closes).</summary>
        public static void Save() => PlayerPrefs.Save();

        /// <summary>Draws the settings controls inside a GUILayout area. Call after <see cref="UiTheme.Apply"/>.</summary>
        public static void DrawControls()
        {
            GUILayout.Label($"Volume: {Mathf.RoundToInt(Volume * 100f)} %", UiTheme.Small);
            var volume = GUILayout.HorizontalSlider(Volume, 0f, 1f);
            if (!Mathf.Approximately(volume, Volume))
            {
                Volume = volume;
            }

            GUILayout.Space(4f);
            GUILayout.Label($"Mouse sensitivity: {Sensitivity:0.0}x", UiTheme.Small);
            var sensitivity = GUILayout.HorizontalSlider(Sensitivity, MinSensitivity, MaxSensitivity);
            if (!Mathf.Approximately(sensitivity, Sensitivity))
            {
                Sensitivity = Mathf.Round(sensitivity * 10f) / 10f;
            }

            GUILayout.Space(4f);
            GUILayout.Label($"UI size: {Mathf.RoundToInt(UiScale * 100f)} %", UiTheme.Small);
            var uiScale = GUILayout.HorizontalSlider(UiScale, MinUiScale, MaxUiScale);
            if (!Mathf.Approximately(uiScale, UiScale))
            {
                UiScale = Mathf.Round(uiScale * 20f) / 20f;
            }

            GUILayout.Space(4f);
            DisplaySettings.DrawControls();

            GUILayout.Space(4f);
            var hints = GUILayout.Toggle(OnboardingHints.Enabled, " Show tips for new players");
            if (hints != OnboardingHints.Enabled)
            {
                OnboardingHints.Enabled = hints;
                UiTheme.PlayClick();
            }

            if (GUILayout.Button("Show all tips again"))
            {
                OnboardingHints.ResetSeen();
                UiTheme.PlayClick();
            }

            var replay = GUILayout.Toggle(ShowReplay, " Show replay after the act");
            if (replay != ShowReplay)
            {
                ShowReplay = replay;
                UiTheme.PlayClick();
            }

            GUILayout.Space(6f);
            GraphicsOptions.DrawControls();
        }

        static void EnsureLoaded()
        {
            if (s_Loaded)
            {
                return;
            }

            s_Loaded = true;
            s_Volume = ClampVolume(PlayerPrefs.GetFloat(k_VolumeKey, 1f));
            s_Sensitivity = ClampSensitivity(PlayerPrefs.GetFloat(k_SensitivityKey, 1f));
            s_UiScale = ClampUiScale(PlayerPrefs.GetFloat(k_UiScaleKey, 1f));
            s_ShowReplay = PlayerPrefs.GetInt(k_ShowReplayKey, 1) != 0;
            AudioListener.volume = s_Volume;
        }
    }
}
