using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// Window mode and resolution (UI-11, CH-7). Playtest: "you can't fullscreen, so the HUD collapses". The old
    /// toggle switched to fullscreen at the 1024x768 window size, which stretched everything. Now the game starts
    /// in borderless fullscreen at the monitor's own resolution, the settings offer fullscreen / borderless /
    /// windowed and a resolution list, Alt+Enter flips between fullscreen and a window, and the window can be
    /// resized. Stored in PlayerPrefs per machine. Two copies on one PC for testing: start them with
    /// <c>-screen-fullscreen 0</c> (a Unity switch) and they open as windows.
    /// </summary>
    public sealed class DisplaySettings : MonoBehaviour
    {
        const string k_ModeKey = "settings.display.mode";
        const string k_WidthKey = "settings.display.width";
        const string k_HeightKey = "settings.display.height";

        static DisplaySettings s_Instance;
        static List<Vector2Int> s_Resolutions;

        InputAction m_Toggle;

        /// <summary>The three window modes, in the order the settings cycle through them.</summary>
        public static readonly FullScreenMode[] Modes =
        {
            FullScreenMode.FullScreenWindow,
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.Windowed,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Instance = null;
            s_Resolutions = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null || Application.isEditor || Application.isBatchMode)
            {
                return;
            }

            var host = new GameObject("DisplaySettings");
            DontDestroyOnLoad(host);
            s_Instance = host.AddComponent<DisplaySettings>();
            ApplySaved();
        }

        /// <summary>Player-facing name of a mode.</summary>
        public static string ModeName(FullScreenMode mode)
        {
            switch (mode)
            {
                case FullScreenMode.ExclusiveFullScreen:
                    return "Fullscreen";
                case FullScreenMode.FullScreenWindow:
                case FullScreenMode.MaximizedWindow:
                    return "Borderless";
                default:
                    return "Windowed";
            }
        }

        /// <summary>Distinct resolutions the monitor offers, largest first, always including the native one.</summary>
        public static IReadOnlyList<Vector2Int> Resolutions
        {
            get
            {
                if (s_Resolutions != null)
                {
                    return s_Resolutions;
                }

                s_Resolutions = new List<Vector2Int>();
                foreach (var resolution in Screen.resolutions)
                {
                    var size = new Vector2Int(resolution.width, resolution.height);
                    if (size.y >= 600 && !s_Resolutions.Contains(size))
                    {
                        s_Resolutions.Add(size);
                    }
                }

                var native = Native;
                if (!s_Resolutions.Contains(native))
                {
                    s_Resolutions.Add(native);
                }

                s_Resolutions.Sort((a, b) => (b.x * b.y).CompareTo(a.x * a.y));
                return s_Resolutions;
            }
        }

        /// <summary>The monitor's own resolution.</summary>
        public static Vector2Int Native
        {
            get
            {
                var display = Display.main;
                return display != null && display.systemWidth > 0
                    ? new Vector2Int(display.systemWidth, display.systemHeight)
                    : new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
            }
        }

        /// <summary>The mode in use now.</summary>
        public static FullScreenMode CurrentMode => Screen.fullScreenMode;

        /// <summary>The resolution in use now.</summary>
        public static Vector2Int CurrentSize => new Vector2Int(Screen.width, Screen.height);

        /// <summary>Switches mode and resolution and remembers them.</summary>
        public static void Apply(FullScreenMode mode, Vector2Int size)
        {
            if (size.x <= 0 || size.y <= 0)
            {
                size = Native;
            }

            // Borderless always covers the whole monitor; a smaller size there would only be upscaled.
            if (mode == FullScreenMode.FullScreenWindow)
            {
                size = Native;
            }

            Screen.SetResolution(size.x, size.y, mode);
            PlayerPrefs.SetInt(k_ModeKey, (int)mode);
            PlayerPrefs.SetInt(k_WidthKey, size.x);
            PlayerPrefs.SetInt(k_HeightKey, size.y);
            PlayerPrefs.Save();
        }

        static void ApplySaved()
        {
            if (HasArgument("-screen-fullscreen") || HasArgument("-popupwindow"))
            {
                // The player asked for a specific mode on the command line (two test copies on one PC).
                return;
            }

            var mode = (FullScreenMode)PlayerPrefs.GetInt(k_ModeKey, (int)FullScreenMode.FullScreenWindow);
            var native = Native;
            var size = new Vector2Int(PlayerPrefs.GetInt(k_WidthKey, native.x), PlayerPrefs.GetInt(k_HeightKey, native.y));
            if (mode == Screen.fullScreenMode && size == CurrentSize)
            {
                return;
            }

            Apply(mode, size);
        }

        static bool HasArgument(string name)
        {
            foreach (var argument in System.Environment.GetCommandLineArgs())
            {
                if (string.Equals(argument, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        void Awake()
        {
            // Alt+Enter. Unity's own switch is turned off in the player settings (allowFullscreenSwitch), because it kept
            // the window size, which is what made fullscreen look broken.
            m_Toggle = new InputAction("ToggleFullscreen", InputActionType.Button);
            m_Toggle.AddCompositeBinding("OneModifier")
                .With("Modifier", "<Keyboard>/alt")
                .With("Binding", "<Keyboard>/enter");
            m_Toggle.performed += _ => Toggle();
        }

        void OnEnable() => m_Toggle.Enable();

        void OnDisable() => m_Toggle.Disable();

        void OnDestroy() => m_Toggle.Dispose();

        static void Toggle()
        {
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
                Apply(FullScreenMode.FullScreenWindow, Native);
            }
            else
            {
                var native = Native;
                var window = new Vector2Int(Mathf.RoundToInt(native.x * 0.75f), Mathf.RoundToInt(native.y * 0.75f));
                Apply(FullScreenMode.Windowed, window);
            }
        }

        /// <summary>The mode and resolution rows for the settings panel. Call inside a GUILayout area.</summary>
        public static void DrawControls()
        {
            if (Application.isEditor)
            {
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Display", UiTheme.Small, GUILayout.Width(80f));
            if (GUILayout.Button(ModeName(CurrentMode)))
            {
                var index = System.Array.IndexOf(Modes, CurrentMode);
                var next = Modes[(index + 1 + Modes.Length) % Modes.Length];
                Apply(next, next == FullScreenMode.Windowed ? Shrink(Native) : CurrentSize);
                UiTheme.PlayClick();
            }

            GUILayout.EndHorizontal();

            if (CurrentMode == FullScreenMode.FullScreenWindow)
            {
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Resolution", UiTheme.Small, GUILayout.Width(80f));
            if (GUILayout.Button("<", GUILayout.Width(28f)))
            {
                Step(+1);
            }

            GUILayout.Label($"{Screen.width} x {Screen.height}", UiTheme.Center);
            if (GUILayout.Button(">", GUILayout.Width(28f)))
            {
                Step(-1);
            }

            GUILayout.EndHorizontal();
        }

        static Vector2Int Shrink(Vector2Int native) =>
            new Vector2Int(Mathf.RoundToInt(native.x * 0.75f), Mathf.RoundToInt(native.y * 0.75f));

        // The list is largest first, so +1 goes smaller.
        static void Step(int direction)
        {
            var list = Resolutions;
            if (list.Count == 0)
            {
                return;
            }

            var index = 0;
            var best = int.MaxValue;
            for (var i = 0; i < list.Count; i++)
            {
                var difference = Mathf.Abs(list[i].x - Screen.width) + Mathf.Abs(list[i].y - Screen.height);
                if (difference < best)
                {
                    best = difference;
                    index = i;
                }
            }

            index = Mathf.Clamp(index + direction, 0, list.Count - 1);
            Apply(CurrentMode, list[index]);
            UiTheme.PlayClick();
        }
    }
}
