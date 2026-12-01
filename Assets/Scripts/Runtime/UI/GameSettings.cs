using CircusGame.Onboarding;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Per-machine player settings (UI-5): master volume, mouse sensitivity and fullscreen, plus the graphics settings
    /// in <see cref="GraphicsOptions"/> (PERF-1). Stored in PlayerPrefs
    /// and applied at startup, so they survive restarts. Not networked: every player sets their own.
    /// </summary>
    public static class GameSettings
    {
        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        /// <summary>Extra height <see cref="DrawControls"/> needs for the hint toggle and the reset button (OB-2).</summary>
        public const float HintControlsHeight = 54f;

        const string k_VolumeKey = "settings.volume";
        const string k_SensitivityKey = "settings.sensitivity";

        static bool s_Loaded;
        static float s_Volume = 1f;
        static float s_Sensitivity = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Loaded = false;
            s_Volume = 1f;
            s_Sensitivity = 1f;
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

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set => Screen.fullScreen = value;
        }

        public static float ClampVolume(float value) => float.IsNaN(value) ? 1f : Mathf.Clamp01(value);

        public static float ClampSensitivity(float value) =>
            float.IsNaN(value) ? 1f : Mathf.Clamp(value, MinSensitivity, MaxSensitivity);

        /// <summary>Writes pending changes to disk (call when a settings panel closes).</summary>
        public static void Save() => PlayerPrefs.Save();

        /// <summary>Draws the settings controls inside a GUILayout area. Call after <see cref="UiTheme.Apply"/>.</summary>
        public static void DrawControls()
        {
            GUILayout.Label($"Lydstyrke: {Mathf.RoundToInt(Volume * 100f)} %", UiTheme.Small);
            var volume = GUILayout.HorizontalSlider(Volume, 0f, 1f);
            if (!Mathf.Approximately(volume, Volume))
            {
                Volume = volume;
            }

            GUILayout.Space(4f);
            GUILayout.Label($"Musefølsomhed: {Sensitivity:0.0}x", UiTheme.Small);
            var sensitivity = GUILayout.HorizontalSlider(Sensitivity, MinSensitivity, MaxSensitivity);
            if (!Mathf.Approximately(sensitivity, Sensitivity))
            {
                Sensitivity = Mathf.Round(sensitivity * 10f) / 10f;
            }

            if (!Application.isEditor)
            {
                GUILayout.Space(4f);
                var fullscreen = GUILayout.Toggle(Fullscreen, " Fuld skærm");
                if (fullscreen != Fullscreen)
                {
                    Fullscreen = fullscreen;
                    UiTheme.PlayClick();
                }
            }

            GUILayout.Space(4f);
            var hints = GUILayout.Toggle(OnboardingHints.Enabled, " Vis tips til nye spillere");
            if (hints != OnboardingHints.Enabled)
            {
                OnboardingHints.Enabled = hints;
                UiTheme.PlayClick();
            }

            if (GUILayout.Button("Vis alle tips igen"))
            {
                OnboardingHints.ResetSeen();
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
            AudioListener.volume = s_Volume;
        }
    }
}
