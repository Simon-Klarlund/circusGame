using System.Collections;
using CircusGame.Art;
using CircusGame.Networking;
using CircusGame.Player;
using CircusGame.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.UI
{
    /// <summary>
    /// In-game loading screen and screen fades (UI-1, UI-2 in docs/decision-tree.md).
    /// <list type="bullet">
    /// <item>Host or join: a circus poster (UI-8: city palette, sunburst, bunting, spotlights, halftone print, rotating
    /// tips and comic pack warnings) with a burning cigarette covers the jump from the menu until the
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
        const float k_MinSeconds = 1.1f;
        const float k_GiveUpSeconds = 25f;
        const float k_FadeInSeconds = 0.2f;
        const float k_FadeOutSeconds = 0.5f;
        const float k_FlashFadeSeconds = 0.4f;
        const float k_BurnLoopSeconds = 5f;
        const float k_CardSeconds = 6f;
        const float k_CardFadeSeconds = 0.4f;
        const float k_IntroSeconds = 0.35f;
        const int k_DustMotes = 28;

        static GUIStyle s_BigLogo;
        static GUIStyle s_SubLogo;
        static GUIStyle s_Kicker;
        static GUIStyle s_Ribbon;
        static GUIStyle s_Fine;
        static GUIStyle s_CardHead;
        static GUIStyle s_CardBody;
        static GUIStyle s_Status;
        static string s_RibbonCity;
        static string s_RibbonText;

        static LoadingScreen s_Instance;

        SessionState m_LastState = SessionState.Offline;
        bool m_Loading;
        bool m_WaitingForScene;
        float m_LoadingSince;
        float m_Alpha;
        float m_FlashAlpha;
        float m_FlashHold;
        string m_Status = string.Empty;
        int m_CardSeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Instance = null;
            CityId = TourRoute.BrailaId;
            s_RibbonCity = s_RibbonText = null;
            s_BigLogo = s_SubLogo = s_Kicker = s_Ribbon = s_Fine = s_CardHead = s_CardBody = s_Status = null;
        }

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

        /// <summary>
        /// The tour city whose palette and name the poster uses (AD2). Only Braila exists in the demo; set it before a
        /// load when the tour can reach other cities.
        /// </summary>
        public static string CityId { get; set; } = TourRoute.BrailaId;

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
            m_CardSeed = Random.Range(0, 1000);
        }

        void Update()
        {
            var session = SessionService.Current;
            var state = session != null ? session.State : SessionState.Offline;
            if (state != m_LastState)
            {
                if (m_LastState == SessionState.Offline && state != SessionState.Offline)
                {
                    Begin(state == SessionState.Hosting ? "Pitching the tent" : "Driving to the host's camp");
                }
                else if (state == SessionState.Offline && !m_WaitingForScene)
                {
                    // Left, cancelled or the connection failed: drop the screen so the menu (and its message) shows.
                    m_Loading = false;
                }
                else if (state == SessionState.Connected && m_Loading)
                {
                    m_Status = "Connected! Finding your spot in the camp";
                }

                m_LastState = state;
            }

            var deltaTime = Time.unscaledDeltaTime;

            // Start-up (#495): the town dresses itself over the first seconds, a step per frame, so the card is up at once.
            if (ArtDressing.Building)
            {
                if (!m_Loading)
                {
                    Begin(string.Empty);
                    m_Alpha = 1f;
                }

                m_Status = $"Building Braila {Mathf.RoundToInt(ArtDressing.BuildProgress * 100f)}%";
            }

            if (m_Loading)
            {
                var elapsed = Time.unscaledTime - m_LoadingSince;
                var ready = m_WaitingForScene || ArtDressing.Building ? false :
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
            if (ArtDressing.Building)
            {
                // Eat clicks so the menu under the card can't be used before the town stands.
                GUI.Button(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none, GUIStyle.none);
            }

            UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;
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
            EnsureStyles();
            var time = Time.unscaledTime;
            var age = time - m_LoadingSince;
            var palette = CityPalette.For(CityId);
            var accent = LoadingPosterArt.MostSaturated(palette.Facades, UiTheme.PosterRed);
            var light = LoadingPosterArt.Lightest(palette.Facades, UiTheme.Paper);

            // Background: velvet from the style lock, warmed by the city's strongest colour, so each city has its own tint
            // without the screen going near-black (HUD-2).
            var velvet = new Color(0.33f, 0.06f, 0.07f);
            var background = Color.Lerp(velvet, accent, 0.18f);
            GUI.color = WithAlpha(background, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);

            var posterCenter = new Vector2(width * 0.5f, height * 0.4f);

            // Slowly turning sunburst behind the poster.
            var burst = Mathf.Max(width, height) * 1.9f;
            var previous = LoadingPosterArt.PushTransform(posterCenter, time * 4f);
            GUI.color = WithAlpha(light, 0.11f * alpha);
            GUI.DrawTexture(new Rect(posterCenter.x - burst * 0.5f, posterCenter.y - burst * 0.5f, burst, burst), LoadingPosterArt.Sunburst);
            GUI.matrix = previous;

            DrawBeam(new Vector2(width * 0.1f, height + 10f), 24f + Mathf.Sin(time * 0.5f) * 10f, height, alpha);
            DrawBeam(new Vector2(width * 0.9f, height + 10f), -24f + Mathf.Sin(time * 0.43f + 2f) * 10f, height, alpha);
            DrawDust(width, height, time, light, alpha);

            // A soft dark vignette towards the edges plus a faint halftone; the poster and text stay clean on top of it.
            GUI.color = new Color(0f, 0f, 0f, 0.5f * alpha);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), MenuBackdrop.EdgeVignette);
            GUI.color = new Color(0f, 0f, 0f, 0.14f * alpha);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), LoadingPosterArt.Halftone);

            // The poster pops in like a stamp and lifts away while the screen fades out.
            var intro = Mathf.Clamp01(age / k_IntroSeconds);
            var pop = 1f + (1f - intro) * (1f - intro) * 0.14f;
            var lift = m_Loading ? 0f : (1f - alpha) * -36f;
            var angle = -2f + Mathf.Sin(time * 0.7f) * 0.5f;
            var center = new Vector2(posterCenter.x, posterCenter.y + lift);
            previous = LoadingPosterArt.PushTransform(center, angle, pop);
            DrawPoster(center, Mathf.Min(540f, width - 60f), 320f, time, alpha);
            GUI.matrix = previous;

            DrawBunting(width, time, palette.Facades, alpha);
            DrawSkylineAndTruck(width, height, time, palette.Facades, alpha);

            // Status line, cigarette and cancel button under the poster.
            var statusY = posterCenter.y + 178f;
            var dots = new string('.', 1 + (int)(time * 2f) % 3);
            GUI.color = new Color(0f, 0f, 0f, 0.7f * alpha);
            GUI.Label(new Rect(2f, statusY + 2f, width, 28f), m_Status + dots, s_Status);
            GUI.color = WithAlpha(UiTheme.Paper, alpha);
            GUI.Label(new Rect(0f, statusY, width, 28f), m_Status + dots, s_Status);

            var cigaretteY = statusY + 52f;
            DrawCigarette(new Rect(width * 0.5f - 150f, cigaretteY, 300f, 16f), time, alpha);

            DrawCard(width, height, age, alpha);

            var session = SessionService.Current;
            if (session != null && session.State == SessionState.Connecting && m_Loading)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                if (UiTheme.Button(new Rect(width * 0.5f - 70f, cigaretteY + 30f, 140f, 30f), "Cancel"))
                {
                    session.Leave();
                }
            }
        }

        /// <summary>The paper poster: frame, kicker line, misprinted logo, ribbon with the city, fine print and stars.</summary>
        void DrawPoster(Vector2 center, float posterWidth, float posterHeight, float time, float alpha)
        {
            var rect = new Rect(center.x - posterWidth * 0.5f, center.y - posterHeight * 0.5f, posterWidth, posterHeight);
            var ink = UiTheme.Ink;
            var red = UiTheme.PosterRed;

            GUI.color = new Color(0f, 0f, 0f, 0.45f * alpha);
            GUI.DrawTexture(new Rect(rect.x + 9f, rect.y + 11f, rect.width, rect.height), Texture2D.whiteTexture);
            GUI.color = WithAlpha(UiTheme.Paper, alpha);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = WithAlpha(UiTheme.Rust, 0.35f * alpha);
            GUI.DrawTextureWithTexCoords(rect, LoadingPosterArt.Grain, new Rect(0f, 0f, rect.width / 128f, rect.height / 128f));

            LoadingPosterArt.Frame(Inset(rect, 10f), 4f, WithAlpha(red, alpha));
            LoadingPosterArt.Frame(Inset(rect, 18f), 1.5f, WithAlpha(red, 0.8f * alpha));

            GUI.color = WithAlpha(ink, 0.85f * alpha);
            GUI.Label(new Rect(rect.x, rect.y + 26f, rect.width, 22f), "THE TRAVELLING FAMILY CIRCUS PRESENTS", s_Kicker);

            // Logo printed in three passes that don't quite line up, like a cheap poster press.
            var wobble = Mathf.Sin(time * 1.3f) * 0.8f;
            DrawMisprinted(new Rect(rect.x, rect.y + 44f, rect.width, 84f), "Circus", s_BigLogo, wobble, alpha);
            DrawMisprinted(new Rect(rect.x, rect.y + 118f, rect.width, 54f), "& Cigarettes", s_SubLogo, wobble, alpha);

            // Ribbon with swallowtails that reaches past the poster's edges.
            var ribbon = new Rect(rect.x - 30f, rect.y + 182f, rect.width + 60f, 44f);
            var tailColor = new Color(red.r * 0.6f, red.g * 0.6f, red.b * 0.6f, alpha);
            GUI.color = tailColor;
            GUI.DrawTexture(new Rect(ribbon.x - 34f, ribbon.y + 12f, 60f, 44f), LoadingPosterArt.Swallowtail);
            GUI.DrawTextureWithTexCoords(new Rect(ribbon.xMax - 26f, ribbon.y + 12f, 60f, 44f), LoadingPosterArt.Swallowtail, new Rect(1f, 0f, -1f, 1f));
            GUI.color = WithAlpha(red, alpha);
            GUI.DrawTexture(ribbon, Texture2D.whiteTexture);
            GUI.color = tailColor;
            GUI.DrawTexture(new Rect(ribbon.x, ribbon.yMax - 4f, ribbon.width, 4f), Texture2D.whiteTexture);
            GUI.color = WithAlpha(UiTheme.Paper, alpha);
            GUI.Label(ribbon, RibbonText(), s_Ribbon);

            GUI.color = WithAlpha(ink, 0.8f * alpha);
            GUI.Label(new Rect(rect.x, rect.y + 238f, rect.width, 20f), "Admission: one pack of smokes  ·  Smoking allowed everywhere  ·  No refunds", s_Fine);

            DrawStars(center.x, rect.y + 266f, 16f, alpha);

            // Two strips of tape holding the poster up.
            GUI.color = new Color(0.96f, 0.93f, 0.82f, 0.75f * alpha);
            var tape = LoadingPosterArt.PushTransform(new Vector2(rect.x + 12f, rect.y + 4f), -38f);
            GUI.DrawTexture(new Rect(rect.x - 22f, rect.y - 5f, 68f, 18f), Texture2D.whiteTexture);
            GUI.matrix = tape;
            tape = LoadingPosterArt.PushTransform(new Vector2(rect.xMax - 12f, rect.y + 4f), 38f);
            GUI.DrawTexture(new Rect(rect.xMax - 46f, rect.y - 5f, 68f, 18f), Texture2D.whiteTexture);
            GUI.matrix = tape;
        }

        static void DrawMisprinted(Rect rect, string text, GUIStyle style, float wobble, float alpha)
        {
            GUI.color = WithAlpha(UiTheme.Cobalt, 0.75f * alpha);
            GUI.Label(new Rect(rect.x - 2.5f + wobble, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = WithAlpha(UiTheme.PosterRed, 0.85f * alpha);
            GUI.Label(new Rect(rect.x + 3f, rect.y + 2.5f - wobble * 0.5f, rect.width, rect.height), text, style);
            GUI.color = WithAlpha(UiTheme.Ink, alpha);
            GUI.Label(rect, text, style);
        }

        static void DrawStars(float centerX, float y, float size, float alpha)
        {
            var star = UiTheme.Assets != null ? UiTheme.Assets.Star : null;
            var texture = star != null ? star : UiTheme.SoftDot;
            const int count = 5;
            var gap = size * 0.5f;
            var x = centerX - (count * size + (count - 1) * gap) * 0.5f;
            GUI.color = WithAlpha(UiTheme.PosterRed, alpha);
            for (var i = 0; i < count; i++)
            {
                var grow = i == count / 2 ? 1.35f : 1f;
                var s = size * grow;
                GUI.DrawTexture(new Rect(x + i * (size + gap) + (size - s) * 0.5f, y + (size - s) * 0.5f, s, s), texture, ScaleMode.ScaleToFit);
            }
        }

        /// <summary>
        /// A silhouette of the next town along the bottom (tent, roofs, a tower) with the travelling truck driving past on
        /// a road line, so the wait feels like a journey instead of a stalled poster (HUD-2).
        /// </summary>
        static void DrawSkylineAndTruck(float width, float height, float time, Color[] facades, float alpha)
        {
            var ground = height - 34f;
            var silhouette = new Color(0.16f, 0.03f, 0.04f);
            GUI.color = WithAlpha(silhouette, 0.92f * alpha);

            // Buildings: a repeating, deterministic row of roofs; every few a tall tower; one big-top tent near the middle.
            var x = -10f;
            var index = 0;
            while (x < width + 10f)
            {
                var hash = ((uint)index * 2654435761u) >> 7;
                var w = 36f + hash % 40u;
                var h = 22f + (hash >> 3) % 40u;
                GUI.DrawTexture(new Rect(x, ground - h, w, h), Texture2D.whiteTexture);
                // A lit window now and then, in the town's own colour.
                if (hash % 3u == 0u && facades != null && facades.Length > 0)
                {
                    var lit = facades[(int)(hash % (uint)facades.Length)];
                    GUI.color = WithAlpha(Color.Lerp(lit, UiTheme.PrintYellow, 0.5f), 0.8f * alpha);
                    GUI.DrawTexture(new Rect(x + w * 0.35f, ground - h * 0.6f, 6f, 8f), Texture2D.whiteTexture);
                    GUI.color = WithAlpha(silhouette, 0.92f * alpha);
                }

                if (index % 6 == 4)
                {
                    GUI.DrawTexture(new Rect(x + w * 0.4f, ground - h - 34f, 10f, 34f), Texture2D.whiteTexture);
                }

                x += w + 3f;
                index++;
            }

            // The big top: a wide striped triangle drawn as stacked bars, with a pennant.
            var tentX = width * 0.5f;
            GUI.color = WithAlpha(new Color(0.28f, 0.05f, 0.06f), alpha);
            for (var row = 0; row < 14; row++)
            {
                var rowWidth = 40f + row * 9f;
                GUI.DrawTexture(new Rect(tentX - rowWidth * 0.5f, ground - 70f + row * 5f, rowWidth, 5f), Texture2D.whiteTexture);
            }

            GUI.DrawTexture(new Rect(tentX - 1.5f, ground - 92f, 3f, 24f), Texture2D.whiteTexture);
            GUI.color = WithAlpha(UiTheme.PosterRed, alpha);
            GUI.DrawTexture(new Rect(tentX + 1.5f, ground - 92f, 14f, 8f), Texture2D.whiteTexture);

            // Road line.
            GUI.color = WithAlpha(new Color(0.07f, 0.02f, 0.02f), alpha);
            GUI.DrawTexture(new Rect(0f, ground, width, 34f), Texture2D.whiteTexture);
            GUI.color = WithAlpha(UiTheme.PrintYellow, 0.55f * alpha);
            var dash = (time * 60f) % 48f;
            for (var dx = -48f + dash; dx < width; dx += 48f)
            {
                GUI.DrawTexture(new Rect(dx, ground + 15f, 22f, 3f), Texture2D.whiteTexture);
            }

            // The truck rolls across every ~9 s, bobbing on the road.
            var travel = (time / 9f) % 1f;
            var truckX = Mathf.Lerp(-110f, width + 30f, travel);
            var bob = Mathf.Sin(time * 14f) * 1.2f;
            var baseY = ground - 2f + bob;
            GUI.color = WithAlpha(UiTheme.PosterRed, alpha);
            GUI.DrawTexture(new Rect(truckX, baseY - 26f, 62f, 20f), Texture2D.whiteTexture);
            GUI.color = WithAlpha(UiTheme.Paper, alpha);
            GUI.DrawTexture(new Rect(truckX + 62f, baseY - 20f, 24f, 14f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(truckX + 64f, baseY - 18f, 10f, 7f), Texture2D.whiteTexture);
            GUI.color = WithAlpha(UiTheme.PrintYellow, alpha);
            GUI.DrawTexture(new Rect(truckX + 6f, baseY - 22f, 50f, 3f), Texture2D.whiteTexture);
            GUI.color = WithAlpha(new Color(0.05f, 0.05f, 0.05f), alpha);
            foreach (var wheel in new[] { 10f, 44f, 70f })
            {
                GUI.DrawTexture(new Rect(truckX + wheel - 6f, baseY - 12f, 12f, 12f), UiTheme.SoftDot);
            }
        }

        static void DrawBeam(Vector2 lamp, float angle, float height, float alpha)
        {
            var beamHeight = height * 1.35f;
            var beamWidth = beamHeight * 0.45f;
            var previous = LoadingPosterArt.PushTransform(lamp, angle);
            GUI.color = new Color(1f, 0.93f, 0.72f, 0.09f * alpha);
            GUI.DrawTexture(new Rect(lamp.x - beamWidth * 0.5f, lamp.y - beamHeight, beamWidth, beamHeight), LoadingPosterArt.Beam);
            GUI.matrix = previous;
        }

        static void DrawDust(float width, float height, float time, Color light, float alpha)
        {
            for (var i = 0; i < k_DustMotes; i++)
            {
                var a = Hash(i * 3 + 1);
                var b = Hash(i * 3 + 2);
                var c = Hash(i * 3 + 3);
                var speed = 8f + b * 16f;
                var x = a * width + Mathf.Sin(time * 0.6f + i) * 10f;
                var y = height - Mathf.Repeat(time * speed + c * height, height + 40f) + 20f;
                var size = 2f + b * 3.5f;
                var twinkle = 0.5f + 0.5f * Mathf.Sin(time * 2.3f + i * 1.7f);
                GUI.color = WithAlpha(light, 0.35f * twinkle * alpha);
                GUI.DrawTexture(new Rect(x - size, y - size, size * 2f, size * 2f), UiTheme.SoftDot);
            }
        }

        /// <summary>Strings of flags in the city's colours sagging across the top of the screen.</summary>
        static void DrawBunting(float width, float time, Color[] colors, float alpha)
        {
            const float sag = 34f;
            const float spacing = 40f;
            const int ropeSegments = 12;
            var swags = Mathf.Max(2, Mathf.RoundToInt(width / 420f));
            var swagWidth = (width + 40f) / swags;
            var rope = new Color(0.08f, 0.06f, 0.05f, 0.9f * alpha);
            var flagIndex = 0;
            for (var s = 0; s < swags; s++)
            {
                var x0 = -20f + s * swagWidth;
                var last = new Vector2(x0, -4f);
                for (var k = 1; k <= ropeSegments; k++)
                {
                    var f = (float)k / ropeSegments;
                    var point = new Vector2(x0 + swagWidth * f, -4f + sag * 4f * f * (1f - f));
                    LoadingPosterArt.Line(last, point, 2f, rope);
                    last = point;
                }

                var flags = Mathf.Max(1, Mathf.FloorToInt(swagWidth / spacing));
                for (var i = 0; i < flags; i++, flagIndex++)
                {
                    var f = (i + 0.5f) / flags;
                    var top = new Vector2(x0 + swagWidth * f, -4f + sag * 4f * f * (1f - f));
                    var color = flagIndex % 3 == 2 || colors == null || colors.Length == 0
                        ? UiTheme.PosterRed
                        : colors[flagIndex % colors.Length];
                    var previous = LoadingPosterArt.PushTransform(top, Mathf.Sin(time * 1.8f + flagIndex * 0.7f) * 6f);
                    GUI.color = new Color(0f, 0f, 0f, 0.3f * alpha);
                    GUI.DrawTexture(new Rect(top.x - 10f, top.y + 3f, 24f, 30f), LoadingPosterArt.Pennant);
                    GUI.color = WithAlpha(color, alpha);
                    GUI.DrawTexture(new Rect(top.x - 12f, top.y, 24f, 30f), LoadingPosterArt.Pennant);
                    GUI.matrix = previous;
                }
            }
        }

        /// <summary>Tips and comic pack warnings take turns at the bottom, crossfading every few seconds.</summary>
        void DrawCard(float width, float height, float age, float alpha)
        {
            var slot = Mathf.FloorToInt(Mathf.Max(0f, age) / k_CardSeconds);
            var local = Mathf.Max(0f, age) - slot * k_CardSeconds;
            var fade = Mathf.Clamp01(Mathf.Min(local / k_CardFadeSeconds, (k_CardSeconds - local) / k_CardFadeSeconds));
            if (slot == 0)
            {
                fade = Mathf.Clamp01((k_CardSeconds - local) / k_CardFadeSeconds);
            }

            var text = LoadingLines.Card(m_CardSeed, slot, out var isWarning);
            var a = alpha * fade;
            var cardWidth = Mathf.Min(640f, width - 40f);
            var rect = new Rect((width - cardWidth) * 0.5f, height - 84f, cardWidth, 60f);

            if (isWarning)
            {
                // Like the warning box on a cigarette pack: white, thick black frame, black text.
                GUI.color = new Color(0f, 0f, 0f, 0.4f * a);
                GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 6f, rect.width, rect.height), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                LoadingPosterArt.Frame(rect, 4f, new Color(0f, 0f, 0f, a));
                GUI.color = new Color(0f, 0f, 0f, a);
                GUI.Label(new Rect(rect.x + 10f, rect.y, 120f, rect.height), "WARNING", s_CardHead);
                GUI.DrawTexture(new Rect(rect.x + 136f, rect.y + 12f, 2f, rect.height - 24f), Texture2D.whiteTexture);
                GUI.Label(new Rect(rect.x + 150f, rect.y + 4f, rect.width - 164f, rect.height - 8f), text, s_CardBody);
            }
            else
            {
                GUI.color = new Color(0.05f, 0.04f, 0.035f, 0.75f * a);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                LoadingPosterArt.Frame(rect, 1.5f, WithAlpha(UiTheme.Tobacco, 0.8f * a));
                GUI.color = WithAlpha(UiTheme.Tobacco, a);
                GUI.DrawTexture(new Rect(rect.x + 14f, rect.y + 17f, 64f, 26f), Texture2D.whiteTexture);
                GUI.color = WithAlpha(UiTheme.Ink, a);
                GUI.Label(new Rect(rect.x + 14f, rect.y + 17f, 64f, 26f), "TIP", s_CardHead);
                GUI.color = WithAlpha(UiTheme.Paper, a);
                GUI.Label(new Rect(rect.x + 92f, rect.y + 4f, rect.width - 106f, rect.height - 8f), text, s_CardBody);
            }
        }

        /// <summary>"TONIGHT: BRAILA, ROMANIA" for the current <see cref="CityId"/>, worked out once per city.</summary>
        static string RibbonText()
        {
            if (s_RibbonCity == CityId && s_RibbonText != null)
            {
                return s_RibbonText;
            }

            var label = "Braila, Romania";
            foreach (var city in TourRoute.CreateTour().Cities)
            {
                if (city.Id == CityId)
                {
                    label = city.Label;
                    break;
                }
            }

            s_RibbonCity = CityId;
            s_RibbonText = "TONIGHT: " + label.ToUpperInvariant();
            return s_RibbonText;
        }

        static void EnsureStyles()
        {
            if (s_BigLogo != null)
            {
                return;
            }

            s_BigLogo = Clone(UiTheme.Logo, 78, TextAnchor.MiddleCenter, false);
            s_SubLogo = Clone(UiTheme.Logo, 44, TextAnchor.MiddleCenter, false);
            s_Kicker = Clone(UiTheme.Heading, 14, TextAnchor.MiddleCenter, false);
            s_Ribbon = Clone(UiTheme.Title, 22, TextAnchor.MiddleCenter, false);
            s_Fine = Clone(UiTheme.Small, 12, TextAnchor.MiddleCenter, false);
            s_CardHead = Clone(UiTheme.Title, 18, TextAnchor.MiddleCenter, false);
            s_CardBody = Clone(UiTheme.Body, 15, TextAnchor.MiddleLeft, true);
            s_Status = Clone(UiTheme.Center, 17, TextAnchor.MiddleCenter, false);
        }

        /// <summary>A copy of a theme style with white text, so GUI.color alone decides the colour.</summary>
        static GUIStyle Clone(GUIStyle source, int size, TextAnchor alignment, bool wrap)
        {
            var style = new GUIStyle(source)
            {
                fontSize = size,
                alignment = alignment,
                wordWrap = wrap,
                clipping = TextClipping.Overflow,
            };
            style.normal.textColor = Color.white;
            return style;
        }

        static Rect Inset(Rect rect, float amount) =>
            new Rect(rect.x + amount, rect.y + amount, rect.width - amount * 2f, rect.height - amount * 2f);

        static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        /// <summary>Stable 0..1 pseudo-random number for an index (dust positions).</summary>
        static float Hash(int index)
        {
            var value = Mathf.Sin(index * 12.9898f) * 43758.5453f;
            return value - Mathf.Floor(value);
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
