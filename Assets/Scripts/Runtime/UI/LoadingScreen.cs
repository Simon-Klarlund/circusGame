using System.Collections;
using CircusGame.Networking;
using CircusGame.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.UI
{
    /// <summary>
    /// In-game loading screen and screen fades (UI-1, UI-2 in docs/decision-tree.md).
    /// <list type="bullet">
    /// <item>Host or join: a poster-style screen with a burning cigarette covers the jump from the menu until the
    /// local player has spawned (at least <see cref="k_MinSeconds"/>, so it never just flickers). While connecting it
    /// has a cancel button; if the connection fails it fades away and the menu shows the reason.</item>
    /// <item>Scene switches (stage builder) go through <see cref="LoadScene"/>, so the screen is drawn before the load.</item>
    /// <item><see cref="Flash"/> fades from black after a long teleport, like into the prep room at show start.</item>
    /// </list>
    /// Installs itself after the first scene loads and survives scene changes, so no bootstrap needs to know about it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LoadingScreen : MonoBehaviour
    {
        const float k_ReferenceHeight = 720f;
        const float k_MinSeconds = 1.1f;
        const float k_GiveUpSeconds = 25f;
        const float k_FadeInSeconds = 0.2f;
        const float k_FadeOutSeconds = 0.5f;
        const float k_FlashFadeSeconds = 0.4f;
        const float k_BurnLoopSeconds = 5f;

        static readonly string[] k_Tips =
        {
            "Esc frigør musen, når du skal klikke på noget.",
            "G taber det, du har i hånden.",
            "Tab åbner telefonen. Butikken tager kun rene penge.",
            "O åbner omklædningen. Et godt skæg gør underværker.",
            "Om natten kan du sove med Z. Når alle sover, springes natten over.",
            "F3 viser billedhastigheden.",
            "Stefan Lazar har aldrig barberet sig. Ikke én eneste gang.",
            "Publikum elsker en stige, der vakler. Dommerne knap så meget.",
            "Dommerne har tomater. Hold øje med dem.",
            "Showet er det, folk ser. Fabrikken er det, I tjener.",
            "Sorte penge skal hvidvaskes, før butikken vil have dem.",
            "Lastbilen er rusten, men den kører. Som regel.",
        };

        static LoadingScreen s_Instance;

        SessionState m_LastState = SessionState.Offline;
        bool m_Loading;
        bool m_WaitingForScene;
        float m_LoadingSince;
        float m_Alpha;
        float m_FlashAlpha;
        float m_FlashHold;
        string m_Status = string.Empty;
        string m_Tip = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null)
            {
                return;
            }

            var go = new GameObject("Loading screen");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<LoadingScreen>();
        }

        /// <summary>True while the loading screen covers the view (other HUDs may hide meanwhile).</summary>
        public static bool IsShowing => s_Instance != null && s_Instance.m_Alpha > 0.01f;

        /// <summary>Fades in from black, for example right after the player was teleported somewhere far away.</summary>
        public static void Flash(float holdSeconds = 0.12f)
        {
            if (s_Instance == null)
            {
                return;
            }

            s_Instance.m_FlashAlpha = 1f;
            s_Instance.m_FlashHold = holdSeconds;
        }

        /// <summary>Shows the loading screen, then loads the scene once the screen has been drawn.</summary>
        public static void LoadScene(string scene, string status)
        {
            if (s_Instance == null)
            {
                SceneManager.LoadScene(scene);
                return;
            }

            if (s_Instance.m_WaitingForScene)
            {
                return;
            }

            s_Instance.Begin(status);
            s_Instance.m_WaitingForScene = true;
            s_Instance.m_Alpha = 1f;
            s_Instance.StartCoroutine(s_Instance.LoadAfterDraw(scene));
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        IEnumerator LoadAfterDraw(string scene)
        {
            // Let the screen render at least once before the (blocking) load.
            yield return null;
            yield return new WaitForEndOfFrame();
            SceneManager.LoadScene(scene);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            m_WaitingForScene = false;
        }

        void Begin(string status)
        {
            m_Loading = true;
            m_LoadingSince = Time.unscaledTime;
            m_Status = status;
            m_Tip = k_Tips[Random.Range(0, k_Tips.Length)];
        }

        void Update()
        {
            var session = SessionService.Current;
            var state = session != null ? session.State : SessionState.Offline;
            if (state != m_LastState)
            {
                if (m_LastState == SessionState.Offline && state != SessionState.Offline)
                {
                    Begin(state == SessionState.Hosting ? "Rejser teltet" : "Kører mod værtens lejr");
                }
                else if (state == SessionState.Offline && !m_WaitingForScene)
                {
                    // Left, cancelled or the connection failed: drop the screen so the menu (and its message) shows.
                    m_Loading = false;
                }
                else if (state == SessionState.Connected && m_Loading)
                {
                    m_Status = "Forbundet! Finder din plads i lejren";
                }

                m_LastState = state;
            }

            var deltaTime = Time.unscaledDeltaTime;
            if (m_Loading)
            {
                var elapsed = Time.unscaledTime - m_LoadingSince;
                var ready = m_WaitingForScene ? false :
                    state == SessionState.Offline || (state != SessionState.Connecting && FirstPersonPlayer.Local != null);
                if ((ready && elapsed >= k_MinSeconds) || elapsed > k_GiveUpSeconds)
                {
                    m_Loading = false;
                }
            }

            m_Alpha = m_Loading
                ? Mathf.MoveTowards(m_Alpha, 1f, deltaTime / k_FadeInSeconds)
                : Mathf.MoveTowards(m_Alpha, 0f, deltaTime / k_FadeOutSeconds);

            if (m_FlashHold > 0f)
            {
                m_FlashHold -= deltaTime;
            }
            else
            {
                m_FlashAlpha = Mathf.MoveTowards(m_FlashAlpha, 0f, deltaTime / k_FlashFadeSeconds);
            }
        }

        void OnGUI()
        {
            if (m_Alpha <= 0.001f && m_FlashAlpha <= 0.001f)
            {
                return;
            }

            UiTheme.Apply();
            GUI.depth = -1000;

            var scale = Mathf.Max(1f, Screen.height / k_ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;
            var previous = GUI.color;

            if (m_FlashAlpha > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, m_FlashAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            }

            if (m_Alpha > 0.001f)
            {
                DrawLoading(width, height, m_Alpha);
            }

            GUI.color = previous;
        }

        void DrawLoading(float width, float height, float alpha)
        {
            var time = Time.unscaledTime;
            var ink = new Color(0.07f, 0.06f, 0.05f, alpha);
            GUI.color = ink;
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);

            // Warm spotlight glow behind the logo.
            GUI.color = new Color(UiTheme.Tobacco.r, UiTheme.Tobacco.g, UiTheme.Tobacco.b, 0.10f * alpha);
            var glow = Mathf.Min(width, height) * 1.1f;
            GUI.DrawTexture(new Rect((width - glow) * 0.5f, height * 0.36f - glow * 0.5f, glow, glow), UiTheme.SoftDot);

            // Poster stripes top and bottom.
            GUI.color = new Color(UiTheme.PosterRed.r, UiTheme.PosterRed.g, UiTheme.PosterRed.b, 0.85f * alpha);
            GUI.DrawTexture(new Rect(0f, 0f, width, 6f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, height - 6f, width, 6f), Texture2D.whiteTexture);

            // Logo with a red offset "print" shadow.
            var logoRect = new Rect(0f, height * 0.36f - 50f, width, 70f);
            GUI.color = new Color(UiTheme.PosterRed.r, UiTheme.PosterRed.g, UiTheme.PosterRed.b, alpha);
            GUI.Label(new Rect(logoRect.x + 3f, logoRect.y + 3f, logoRect.width, logoRect.height), "Circus & Cigarettes", UiTheme.Logo);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(logoRect, "Circus & Cigarettes", UiTheme.Logo);

            var dots = new string('.', 1 + (int)(time * 2f) % 3);
            GUI.Label(new Rect(0f, logoRect.yMax + 8f, width, 28f), m_Status + dots, UiTheme.Center);

            DrawCigarette(new Rect(width * 0.5f - 150f, height * 0.62f, 300f, 16f), time, alpha);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            var tipStyle = UiTheme.Hint;
            var oldAlignment = tipStyle.alignment;
            tipStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(width * 0.5f - 280f, height - 70f, 560f, 40f), "Tip: " + m_Tip, tipStyle);
            tipStyle.alignment = oldAlignment;

            var session = SessionService.Current;
            if (session != null && session.State == SessionState.Connecting && m_Loading)
            {
                if (UiTheme.Button(new Rect(width * 0.5f - 70f, height * 0.62f + 56f, 140f, 32f), "Annullér"))
                {
                    session.Leave();
                }
            }
        }

        /// <summary>A cigarette that burns down from the right as an indeterminate progress bar, with rising smoke.</summary>
        static void DrawCigarette(Rect rect, float time, float alpha)
        {
            var burnt = Mathf.Repeat(time, k_BurnLoopSeconds) / k_BurnLoopSeconds * 0.72f;
            var filterWidth = rect.width * 0.24f;
            var paperEnd = rect.xMax - rect.width * burnt;

            // Shadow under it.
            GUI.color = new Color(0f, 0f, 0f, 0.4f * alpha);
            GUI.DrawTexture(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), Texture2D.whiteTexture);

            // Filter, paper, ash.
            GUI.color = new Color(UiTheme.Tobacco.r, UiTheme.Tobacco.g * 0.85f, UiTheme.Tobacco.b * 0.7f, alpha);
            GUI.DrawTexture(new Rect(rect.x, rect.y, filterWidth, rect.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.93f, 0.88f, alpha);
            GUI.DrawTexture(new Rect(rect.x + filterWidth, rect.y, paperEnd - rect.x - filterWidth, rect.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.45f, 0.43f, 0.41f, alpha);
            GUI.DrawTexture(new Rect(paperEnd, rect.y + 1f, Mathf.Min(rect.width * burnt, 40f), rect.height - 2f), Texture2D.whiteTexture);

            // Ember glow.
            var pulse = 0.75f + 0.25f * Mathf.Sin(time * 6f);
            GUI.color = new Color(1f, 0.45f, 0.1f, 0.55f * pulse * alpha);
            GUI.DrawTexture(new Rect(paperEnd - 18f, rect.center.y - 18f, 36f, 36f), UiTheme.SoftDot);
            GUI.color = new Color(1f, 0.55f + 0.2f * pulse, 0.2f, alpha);
            GUI.DrawTexture(new Rect(paperEnd - 3f, rect.y, 5f, rect.height), Texture2D.whiteTexture);

            // Smoke puffs drifting up and to the side.
            for (var i = 0; i < 6; i++)
            {
                var t = Mathf.Repeat(time * 0.45f + i / 6f, 1f);
                var size = 10f + t * 34f;
                var x = paperEnd + Mathf.Sin((time + i) * 1.7f) * 8f * t + t * 14f;
                var y = rect.y - t * 90f;
                GUI.color = new Color(0.8f, 0.82f, 0.85f, (1f - t) * 0.35f * alpha);
                GUI.DrawTexture(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), UiTheme.SoftDot);
            }
        }
    }
}
