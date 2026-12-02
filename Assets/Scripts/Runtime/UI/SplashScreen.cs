using System;
using CircusGame.Audio;
using CircusGame.Bootstrap;
using CircusGame.Networking;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// The opening splash (ST-1, POL-1/POL-2) and the first-launch name prompt (ST-6, POL-3). On the very first launch a
    /// match strikes in the dark, lights a cigarette, smoke rises and the title prints over it, then the black lifts off
    /// the main menu; later launches only fade in from black, so the menu never pops. Any key or click skips. If no
    /// player name is saved yet, a small poster box asks for one before the menu can be used. The timing lives in the
    /// engine-free <see cref="SplashTimeline"/>. Installs itself once per run after the first scene loads, and stays out
    /// of the way when the game was started with <c>-host</c> or <c>-join</c> (quick tests).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SplashScreen : MonoBehaviour
    {
        const string k_SeenKey = "splash.seen";
        const string k_NameControl = "SplashPlayerName";
        const float k_MaxStep = 1f / 20f;
        const int k_Puffs = 9;

        static bool s_Installed;
        static GUIStyle s_Title;
        static GUIStyle s_Kicker;

        SplashTimeline m_Timeline;
        AudioSource m_Audio;
        float m_Seconds;
        bool m_PlayedStrike;
        bool m_PlayedDraw;
        bool m_AskName;
        bool m_FocusName;
        string m_NameField = string.Empty;
        string m_NameError;

        /// <summary>True while the splash or the name prompt covers the menu (menu music waits for it).</summary>
        public static bool IsShowing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Installed = false;
            IsShowing = false;
            s_Title = s_Kicker = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Installed || FindAnyObjectByType<GameBootstrap>() == null)
            {
                return;
            }

            s_Installed = true;
            var options = LaunchOptions.Parse(Environment.GetCommandLineArgs());
            if (options.Host || options.Join)
            {
                return;
            }

            var go = new GameObject("Splash screen");
            DontDestroyOnLoad(go);
            go.AddComponent<SplashScreen>();
        }

        void Awake()
        {
            m_Timeline = new SplashTimeline(PlayerPrefs.GetInt(k_SeenKey, 0) == 0);
            m_Audio = gameObject.AddComponent<AudioSource>();
            m_Audio.playOnAwake = false;
            m_Audio.spatialBlend = 0f;
            m_Audio.ignoreListenerPause = true;
            IsShowing = true;
        }

        void OnDestroy()
        {
            IsShowing = false;
        }

        void Update()
        {
            if (m_AskName)
            {
                return;
            }

            // The first frames after a load can be long; clamp so the splash isn't over before it is seen.
            m_Seconds += Mathf.Min(Time.unscaledDeltaTime, k_MaxStep);
            if (SkipPressed())
            {
                m_Seconds = m_Timeline.Skip(m_Seconds);
            }

            if (m_Timeline.IsFull)
            {
                PlayCues();
            }

            if (!m_Timeline.IsDone(m_Seconds))
            {
                return;
            }

            if (m_Timeline.IsFull)
            {
                PlayerPrefs.SetInt(k_SeenKey, 1);
                PlayerPrefs.Save();
            }

            var offline = SessionService.Current == null || SessionService.Current.State == SessionState.Offline;
            if (!PlayerProfile.HasName && offline)
            {
                m_AskName = true;
                m_FocusName = true;
                return;
            }

            Destroy(gameObject);
        }

        void PlayCues()
        {
            if (!m_PlayedStrike && m_Seconds >= SplashTimeline.StrikeAt && m_Seconds < m_Timeline.FadeOutAt)
            {
                m_PlayedStrike = true;
                m_Audio.PlayOneShot(SplashSounds.MatchStrike, 0.8f);
            }

            if (!m_PlayedDraw && m_Seconds >= SplashTimeline.LightAt && m_Seconds < m_Timeline.FadeOutAt)
            {
                m_PlayedDraw = true;
                m_Audio.PlayOneShot(SplashSounds.FirstDraw, 0.7f);
            }

            // A skip past the cues never plays them late.
            if (m_Seconds >= m_Timeline.FadeOutAt)
            {
                m_PlayedStrike = m_PlayedDraw = true;
            }
        }

        static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            return (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame));
        }

        void OnGUI()
        {
            UiTheme.Apply();
            UiTheme.BeginScaled();
            GUI.depth = -2000;
            EnsureStyles();
            var width = UiTheme.Width;
            var height = UiTheme.Height;
            var previous = GUI.color;

            if (m_AskName)
            {
                DrawNamePrompt(width, height);
            }
            else
            {
                DrawSplash(width, height);
            }

            // Nothing under the splash or the prompt reacts to clicks meanwhile.
            GUI.color = previous;
            GUI.Button(new Rect(0f, 0f, width, height), GUIContent.none, GUIStyle.none);
        }

        void DrawSplash(float width, float height)
        {
            var t = m_Seconds;
            GUI.color = new Color(0f, 0f, 0f, m_Timeline.Cover(t));
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);

            var content = m_Timeline.Content(t);
            if (content <= 0.001f)
            {
                return;
            }

            var center = new Vector2(width * 0.5f, height * 0.52f);
            var cigarette = new Rect(center.x - 150f, center.y + 50f, 240f, 13f);
            var tip = new Vector2(cigarette.xMax, cigarette.center.y);

            // The flame lights the room a little: a warm pool of light around the tip.
            var glow = Mathf.Max(m_Timeline.Flame(t) * 0.8f, m_Timeline.Ember(t) * 0.45f);
            if (glow > 0f)
            {
                var size = 520f * (0.8f + 0.2f * glow);
                GUI.color = new Color(1f, 0.55f, 0.2f, 0.16f * glow * content);
                GUI.DrawTexture(new Rect(tip.x - size * 0.5f, tip.y - size * 0.5f, size, size), UiTheme.SoftDot);
            }

            DrawCigarette(cigarette, t, content);
            DrawSmoke(tip, t, content);
            DrawMatch(tip, t, content);
            DrawTitle(width, center.y - 70f, t, content);

            // Paper grain over everything, like the posters.
            var grain = LoadingPosterArt.Grain;
            GUI.color = new Color(1f, 1f, 1f, 0.035f * content);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, width, height), grain, new Rect(0f, 0f, width / grain.width, height / grain.height));
        }

        void DrawCigarette(Rect rect, float t, float alpha)
        {
            var ember = m_Timeline.Ember(t);
            // Before it is lit, the cigarette is only a faint shape caught by the match light.
            var lit = Mathf.Clamp01(Mathf.Max(m_Timeline.Flame(t), ember));
            var shade = Mathf.Lerp(0.18f, 1f, lit) * alpha;
            var filter = rect.width * 0.26f;

            GUI.color = new Color(UiTheme.Tobacco.r, UiTheme.Tobacco.g * 0.85f, UiTheme.Tobacco.b * 0.7f, shade);
            GUI.DrawTexture(new Rect(rect.x, rect.y, filter, rect.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.93f, 0.88f, shade);
            GUI.DrawTexture(new Rect(rect.x + filter, rect.y, rect.width - filter, rect.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.55f, 0.35f, 0.2f, 0.5f * shade);
            GUI.DrawTexture(new Rect(rect.x + filter - 2f, rect.y, 2f, rect.height), Texture2D.whiteTexture);

            if (ember <= 0f)
            {
                return;
            }

            var pulse = 0.85f + 0.15f * Mathf.Sin(t * 9f);
            var tip = new Vector2(rect.xMax, rect.center.y);
            GUI.color = new Color(1f, 0.4f, 0.08f, 0.7f * ember * pulse * alpha);
            GUI.DrawTexture(new Rect(tip.x - 26f, tip.y - 26f, 52f, 52f), UiTheme.SoftDot);
            GUI.color = new Color(1f, 0.6f + 0.25f * ember, 0.25f, ember * alpha);
            GUI.DrawTexture(new Rect(tip.x - 4f, rect.y, 5f, rect.height), Texture2D.whiteTexture);
        }

        void DrawSmoke(Vector2 tip, float t, float alpha)
        {
            var amount = m_Timeline.Smoke(t);
            if (amount <= 0f)
            {
                return;
            }

            for (var i = 0; i < k_Puffs; i++)
            {
                var age = Mathf.Repeat(t * 0.32f + i / (float)k_Puffs, 1f);
                var size = 14f + age * 90f;
                var x = tip.x + Mathf.Sin((t * 0.8f) + i * 1.9f) * 18f * age - age * 30f;
                var y = tip.y - 8f - age * 190f;
                GUI.color = new Color(0.82f, 0.84f, 0.88f, (1f - age) * 0.22f * amount * alpha);
                GUI.DrawTexture(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), UiTheme.SoftDot);
            }
        }

        void DrawMatch(Vector2 tip, float t, float alpha)
        {
            var flame = m_Timeline.Flame(t);
            if (t < SplashTimeline.StrikeAt - 0.05f || flame <= 0.001f)
            {
                return;
            }

            // The match swings in from the right and stops with its head just past the tip.
            var travel = m_Timeline.MatchTravel(t);
            var head = Vector2.Lerp(new Vector2(tip.x + 360f, tip.y + 70f), new Vector2(tip.x + 12f, tip.y + 4f), travel);
            var angle = Mathf.Lerp(-28f, -8f, travel);
            var matrix = LoadingPosterArt.PushTransform(head, angle);
            GUI.color = new Color(0.78f, 0.6f, 0.38f, alpha * Mathf.Clamp01(flame * 1.5f));
            GUI.DrawTexture(new Rect(head.x, head.y - 2.5f, 120f, 5f), Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.08f, 0.05f, alpha * Mathf.Clamp01(flame * 1.5f));
            GUI.DrawTexture(new Rect(head.x - 4f, head.y - 4f, 9f, 8f), Texture2D.whiteTexture);
            GUI.matrix = matrix;

            // A flickering teardrop of light: a big soft orange, a smaller yellow core.
            var flicker = 0.85f + 0.15f * Mathf.Sin(t * 37f) * Mathf.Sin(t * 23f + 1.3f);
            var outer = 46f * flame * flicker;
            var core = 18f * flame * flicker;
            GUI.color = new Color(1f, 0.5f, 0.12f, 0.75f * alpha);
            GUI.DrawTexture(new Rect(head.x - outer * 0.5f, head.y - outer * 0.85f, outer, outer * 1.2f), UiTheme.SoftDot);
            GUI.color = new Color(1f, 0.92f, 0.6f, 0.95f * alpha);
            GUI.DrawTexture(new Rect(head.x - core * 0.5f, head.y - core * 0.9f, core, core * 1.3f), UiTheme.SoftDot);
        }

        void DrawTitle(float width, float y, float t, float alpha)
        {
            var title = m_Timeline.Title(t) * alpha;
            if (title <= 0.001f)
            {
                return;
            }

            // Printed in two passes that don't quite line up, rising a few pixels as it appears.
            var rise = (1f - m_Timeline.Title(t)) * 14f;
            var rect = new Rect(0f, y - 70f + rise, width, 80f);
            GUI.color = new Color(UiTheme.PosterRed.r, UiTheme.PosterRed.g, UiTheme.PosterRed.b, 0.9f * title);
            GUI.Label(new Rect(rect.x + 4f, rect.y + 4f, rect.width, rect.height), "Circus & Cigarettes", s_Title);
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, title);
            GUI.Label(rect, "Circus & Cigarettes", s_Title);
            GUI.color = new Color(UiTheme.Paper.r, UiTheme.Paper.g, UiTheme.Paper.b, 0.7f * title);
            GUI.Label(new Rect(0f, rect.yMax + 2f, width, 22f), "A TRAVELLING FREAKSHOW  ·  BRAILA, ROMANIA", s_Kicker);
        }

        void DrawNamePrompt(float width, float height)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var area = new Rect((width - 420f) * 0.5f, (height - 230f) * 0.5f, 420f, 230f);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 22f, area.y + 16f, area.width - 44f, area.height - 32f));
            GUILayout.Label("WELCOME TO THE CIRCUS", UiTheme.Title);
            GUILayout.Space(6f);
            GUILayout.Label("What should the crew call you?", UiTheme.Body);
            GUILayout.Space(6f);

            var submit = Event.current.type == EventType.KeyDown
                && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            GUI.SetNextControlName(k_NameControl);
            m_NameField = GUILayout.TextField(m_NameField, PlayerNameRules.MaxLength, GUILayout.Height(32f));
            if (m_FocusName && Event.current.type == EventType.Repaint)
            {
                m_FocusName = false;
                GUI.FocusControl(k_NameControl);
            }

            GUILayout.Space(10f);
            if (UiTheme.Button("That's me", GUILayout.Height(38f)) || submit)
            {
                if (submit)
                {
                    Event.current.Use();
                }

                if (PlayerProfile.TrySetName(m_NameField))
                {
                    UiTheme.PlayConfirm();
                    Destroy(gameObject);
                }
                else
                {
                    m_NameError = "Give yourself a name first.";
                    UiTheme.PlayError();
                }
            }

            if (!string.IsNullOrEmpty(m_NameError))
            {
                GUILayout.Label(m_NameError, UiTheme.Hint);
            }

            GUILayout.EndArea();
        }

        static void EnsureStyles()
        {
            if (s_Title != null)
            {
                return;
            }

            s_Title = new GUIStyle(UiTheme.Logo) { fontSize = 64, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            s_Title.normal.textColor = Color.white;
            s_Kicker = new GUIStyle(UiTheme.Heading) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            s_Kicker.normal.textColor = Color.white;
        }
    }
}
