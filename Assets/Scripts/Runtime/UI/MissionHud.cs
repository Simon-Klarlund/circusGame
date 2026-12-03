using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The shared mission HUD (POL-19, POL-20): a GTA-style banner that slams in when an objective starts or is
    /// completed, the objective line that slides in under it, and the waypoint marker. The intro, hire, lot and road
    /// trip HUDs call the static helpers from their own OnGUI instead of each drawing their own copy. Local only,
    /// nothing is synced. The banner is drawn by a small self-installing component, like <see cref="HotbarHud"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MissionHud : MonoBehaviour
    {
        const float k_PopSeconds = 0.3f;
        const float k_HoldSeconds = 2.4f;
        const float k_FadeSeconds = 0.5f;
        const float k_SlideSeconds = 0.35f;
        const float k_NearMeters = 50f;

        sealed class ObjectiveState
        {
            public string Text;
            public float Since;
        }

        static MissionHud s_Instance;
        static readonly Dictionary<string, ObjectiveState> s_Objectives = new Dictionary<string, ObjectiveState>();
        static readonly Dictionary<string, Vector2> s_Markers = new Dictionary<string, Vector2>();
        static string s_Kicker;
        static string s_Title;
        static bool s_IsComplete;
        static float s_BannerSince = -100f;
        static int s_Row;
        static int s_RowFrame = -1;
        static GUIStyle s_ObjectiveStyle;
        static GUIStyle s_MarkerStyle;
        static GUIStyle s_KickerStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Instance = null;
            s_Objectives.Clear();
            s_Markers.Clear();
            s_Kicker = null;
            s_Title = null;
            s_BannerSince = -100f;
            s_Row = 0;
            s_RowFrame = -1;
            s_ObjectiveStyle = null;
            s_MarkerStyle = null;
            s_KickerStyle = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null || Application.isBatchMode)
            {
                return;
            }

            var host = new GameObject("MissionHud");
            DontDestroyOnLoad(host);
            s_Instance = host.AddComponent<MissionHud>();
        }

        /// <summary>
        /// Moves a box (scaled UI space) below the objective banner while the banner is on screen, so speech lines and
        /// the banner never cover each other (#366). Returns <paramref name="top"/> unchanged otherwise.
        /// </summary>
        public static float BelowBanner(float top, float height)
        {
            var age = Time.unscaledTime - s_BannerSince;
            if (string.IsNullOrEmpty(s_Title) || age < 0f || age > k_PopSeconds + k_HoldSeconds + k_FadeSeconds)
            {
                return top;
            }

            var bandTop = UiTheme.Height * 0.26f - 18f;
            var bandBottom = UiTheme.Height * 0.26f + 74f;
            return top < bandBottom && top + height > bandTop ? bandBottom + 8f : top;
        }

        /// <summary>Slams the banner in with a new objective title ("Drive to the circus lot").</summary>
        public static void Announce(string title) => Show("NEW OBJECTIVE", title, false);

        /// <summary>Slams the banner in for a finished step ("Mission complete" style).</summary>
        public static void Complete(string title) => Show("MISSION COMPLETE", title, true);

        static void Show(string kicker, string title, bool complete)
        {
            if (string.IsNullOrEmpty(title))
            {
                return;
            }

            s_Kicker = kicker;
            s_Title = title;
            s_IsComplete = complete;
            s_BannerSince = Time.unscaledTime;
            if (complete)
            {
                UiTheme.PlayConfirm();
            }
            else
            {
                UiTheme.PlayOpen();
            }
        }

        /// <summary>
        /// Draws one objective line near the top centre. Call it from OnGUI after <see cref="UiTheme.BeginScaled"/>;
        /// lines from different callers stack in the order they are drawn. A new text slides in and, once per change,
        /// also announces itself on the banner. <paramref name="source"/> names the caller so each tracks its own text.
        /// </summary>
        public static void Objective(string source, string text, bool announce = true)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (string.IsNullOrEmpty(text))
            {
                s_Objectives.Remove(source);
                return;
            }

            if (!s_Objectives.TryGetValue(source, out var state))
            {
                state = new ObjectiveState();
                s_Objectives[source] = state;
            }

            if (state.Text != text)
            {
                state.Text = text;
                state.Since = Time.unscaledTime;
                if (announce)
                {
                    Announce(text);
                }
            }

            if (s_RowFrame != Time.frameCount)
            {
                s_RowFrame = Time.frameCount;
                s_Row = 0;
            }

            var t = Mathf.Clamp01((Time.unscaledTime - state.Since) / k_SlideSeconds);
            var eased = 1f - (1f - t) * (1f - t);
            // One objective zone, left of the clock (#475): long text wraps to two rows and drops to a smaller size
            // instead of running under the DAY panel. shortcut: a second source in the same frame is not drawn; the
            // callers are mutually exclusive, so upgrade when two objectives must show together.
            if (s_Row++ > 0)
            {
                return;
            }

            var zone = UiTheme.Hud.Objective;
            s_ObjectiveStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var line = "◆  " + text;
            s_ObjectiveStyle.fontSize = 17;
            if (s_ObjectiveStyle.CalcHeight(new GUIContent(line), zone.Width) > zone.Height)
            {
                s_ObjectiveStyle.fontSize = 14;
            }

            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, eased);
            UiTheme.Shadowed(new Rect(zone.X, zone.Y - (1f - eased) * 24f, zone.Width, zone.Height), line, s_ObjectiveStyle);
            GUI.color = previous;
        }

        /// <summary>
        /// Draws the waypoint marker (a diamond and the distance in metres) over <paramref name="world"/>. It moves
        /// smoothly, stays inside the screen edge, and points to the nearer side when the target is behind the camera.
        /// Call from OnGUI after <see cref="UiTheme.BeginScaled"/>.  It stays inside <see cref="HudLayout.WaypointArea"/>: below the objective, above the hotbar.
        /// </summary>
        public static void Waypoint(string source, Vector3 world)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var screen = camera.WorldToScreenPoint(world);
            var scale = UiTheme.ScaleFactor;
            var x = screen.x / scale;
            var y = (Screen.height - screen.y) / scale;
            if (screen.z < 0f)
            {
                // Behind the camera the projection is mirrored: pin to the bottom edge on the side the target is on.
                var local = camera.transform.InverseTransformPoint(world);
                x = local.x >= 0f ? UiTheme.Width : 0f;
                y = UiTheme.Height;
            }

            // The marker is about 60 px wide and 40 px tall around its point, so keep that inside the area.
            var area = UiTheme.Hud.WaypointArea;
            var target = new Vector2(
                Mathf.Clamp(x, area.X + 30f, area.Right - 30f),
                Mathf.Clamp(y, area.Y + 24f, area.Bottom - 20f));
            if (!s_Markers.TryGetValue(source, out var shown))
            {
                shown = target;
            }

            // Frame-rate independent smoothing so the marker does not flicker when the target is on the edge.
            shown = Vector2.Lerp(shown, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            s_Markers[source] = shown;

            var meters = Vector3.Distance(camera.transform.position, world);
            var label = meters < k_NearMeters ? Mathf.RoundToInt(meters) : Mathf.RoundToInt(meters / 5f) * 5;
            s_MarkerStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            var pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f);
            var previous = GUI.color;
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, pulse);
            UiTheme.Shadowed(new Rect(shown.x - 60f, shown.y - 22f, 120f, 24f), "◆", s_MarkerStyle, 1f);
            UiTheme.Shadowed(new Rect(shown.x - 60f, shown.y - 2f, 120f, 20f), $"{label} m", s_MarkerStyle, 1f);
            GUI.color = previous;
        }

        /// <summary>Forgets what a source showed, so its next objective slides in and announces again.</summary>
        public static void Forget(string source)
        {
            s_Objectives.Remove(source);
            s_Markers.Remove(source);
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(s_Title) || Event.current.type != EventType.Repaint)
            {
                return;
            }

            var age = Time.unscaledTime - s_BannerSince;
            if (age < 0f || age > k_PopSeconds + k_HoldSeconds + k_FadeSeconds)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            var pop = Mathf.Clamp01(age / k_PopSeconds);
            var fadeOut = 1f - Mathf.Clamp01((age - k_PopSeconds - k_HoldSeconds) / k_FadeSeconds);
            var alpha = Mathf.Clamp01(pop * 2f) * fadeOut;
            // The title lands at full size from 1.5x; once the hold ends it rises a little while fading.
            var scale = 1f + 0.5f * (1f - pop) * (1f - pop);
            var rise = (1f - fadeOut) * -18f;

            var zone = UiTheme.Hud.Banner;
            var band = new Rect(zone.X, zone.Y + rise, zone.Width, zone.Height);
            var pivot = new Vector2(UiTheme.Width * 0.5f, band.center.y);
            var matrix = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), pivot);

            var previous = GUI.color;
            GUI.color = new Color(UiTheme.Ink.r, UiTheme.Ink.g, UiTheme.Ink.b, 0.96f * alpha); // opaque enough for a bright sky (#348)
            GUI.DrawTexture(band, Texture2D.whiteTexture);
            GUI.color = new Color(s_IsComplete ? UiTheme.PrintGreen.r : UiTheme.PosterRed.r,
                s_IsComplete ? UiTheme.PrintGreen.g : UiTheme.PosterRed.g,
                s_IsComplete ? UiTheme.PrintGreen.b : UiTheme.PosterRed.b, alpha);
            GUI.DrawTexture(new Rect(band.x, band.y, band.width, 4f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(band.x, band.yMax - 4f, band.width, 4f), Texture2D.whiteTexture);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            s_KickerStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, fontSize = 14, wordWrap = false };
            UiTheme.Shadowed(new Rect(0f, band.y + 8f, UiTheme.Width, 20f), s_Kicker, s_KickerStyle, 1f);
            UiTheme.Shadowed(new Rect(0f, band.y + 26f, UiTheme.Width, 44f), s_Title, UiTheme.Title);
            GUI.color = previous;
            GUI.matrix = matrix;
        }
    }
}
