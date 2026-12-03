using CircusGame.Economy;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Manual
{
    /// <summary>
    /// Viorel's manual as a flip book (LOT-2): a crumpled, greasy paper page with an angry heading, a scribbled doodle
    /// and a few lines, five pages at most. Opens with a tap of E at the glovebox (passenger seat or the passenger door)
    /// and, once the crew has found it, with U anywhere (M is the map). A/D, the arrow keys or a click flip pages; U or Esc closes.
    /// Local only; the doodles are drawn with IMGUI lines and dots, so the book needs no art files.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ManualScreen : MonoBehaviour
    {
        const float k_PageWidth = 520f;
        const float k_PageHeight = 600f;
        const string k_GloveboxPrompt = "E: Open the glovebox";
        const float k_TapSeconds = 0.3f;

        static readonly Color k_PaperTint = new Color(0.93f, 0.87f, 0.72f);
        static readonly Color k_Pencil = new Color(0.16f, 0.13f, 0.11f);
        static readonly Color k_Red = new Color(0.78f, 0.14f, 0.10f);
        static readonly Color k_Grease = new Color(0.55f, 0.42f, 0.18f, 0.22f);
        static readonly Color k_Coffee = new Color(0.40f, 0.24f, 0.10f, 0.35f);

        InputAction m_Toggle;
        InputAction m_Interact;
        InputAction m_Close;
        InputAction m_Next;
        InputAction m_Previous;
        bool m_OwnsInteract;
        bool m_Open;
        bool m_UnlockedCursor;
        int m_Page;
        float m_FlipTime;
        float m_PressedAt = -1f;
        GUIStyle m_Heading;
        GUIStyle m_Line;
        GUIStyle m_Title;
        GUIStyle m_Scrawl;

        /// <summary>True while the book is open.</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>The glovebox prompt to show, or null.</summary>
        public string Prompt { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsOpen = false;

        void Awake()
        {
            m_Toggle = new InputAction("ViorelManual", InputActionType.Button, "<Keyboard>/u");
            m_Close = new InputAction("ViorelManualClose", InputActionType.Button, "<Keyboard>/escape");
            m_Next = new InputAction("ViorelManualNext", InputActionType.Button, "<Keyboard>/d");
            m_Next.AddBinding("<Keyboard>/rightArrow");
            m_Next.AddBinding("<Gamepad>/dpad/right");
            m_Previous = new InputAction("ViorelManualPrevious", InputActionType.Button, "<Keyboard>/a");
            m_Previous.AddBinding("<Keyboard>/leftArrow");
            m_Previous.AddBinding("<Gamepad>/dpad/left");

            var asset = InputSystem.actions;
            m_Interact = asset != null ? asset.FindAction("Player/Interact") : null;
            if (m_Interact == null)
            {
                m_OwnsInteract = true;
                m_Interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            }

            m_Toggle.Enable();
            m_Close.Enable();
            m_Next.Enable();
            m_Previous.Enable();
            m_Interact.Enable();
        }

        void OnDestroy()
        {
            SetOpen(false);
            m_Toggle.Dispose();
            m_Close.Dispose();
            m_Next.Dispose();
            m_Previous.Dispose();
            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }
        }

        void Update()
        {
            Prompt = null;
            var local = FirstPersonPlayer.Local;
            var network = ManualNetwork.Current;
            if (local == null || network == null || !network.IsOnline)
            {
                SetOpen(false);
                return;
            }

            if (m_Open)
            {
                if (m_Toggle.WasPressedThisFrame() || m_Close.WasPressedThisFrame())
                {
                    SetOpen(false);
                }
                else if (m_Next.WasPressedThisFrame())
                {
                    Flip(1);
                }
                else if (m_Previous.WasPressedThisFrame())
                {
                    Flip(-1);
                }

                return;
            }

            var free = Cursor.lockState == CursorLockMode.Locked && !UiMenus.AnyOpen && UiMenus.CanOpenPanel;
            if (free && ManualNetwork.CanReachGlovebox(local))
            {
                Prompt = k_GloveboxPrompt;
                // A short tap opens it; holding E in the cab still means "get out" (the truck's own hold interaction).
                if (m_Interact.WasPressedThisFrame())
                {
                    m_PressedAt = Time.unscaledTime;
                }

                if (m_Interact.WasReleasedThisFrame() && Time.unscaledTime - m_PressedAt < k_TapSeconds)
                {
                    network.ReportGloveboxOpened();
                    m_Page = 0;
                    SetOpen(true);
                    return;
                }
            }

            if (free && network.HasBook && m_Toggle.WasPressedThisFrame())
            {
                SetOpen(true);
            }
        }

        void Flip(int direction)
        {
            var page = ViorelManual.Clamp(m_Page + direction);
            if (page != m_Page)
            {
                m_Page = page;
                m_FlipTime = Time.unscaledTime;
                UiTheme.PlayClick();
            }
        }

        void SetOpen(bool open)
        {
            if (open == m_Open)
            {
                return;
            }

            m_Open = open;
            IsOpen = open;
            UiMenus.ManualOpen = open;
            if (open)
            {
                UiTheme.PlayOpen();
                m_FlipTime = Time.unscaledTime;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    UiMenus.FreeCursor();
                    m_UnlockedCursor = true;
                }
            }
            else
            {
                UiTheme.PlayClose();
                if (m_UnlockedCursor)
                {
                    m_UnlockedCursor = false;
                    UiMenus.RelockCursor();
                }
            }
        }

        void OnGUI()
        {
            if (!m_Open)
            {
                if (!string.IsNullOrEmpty(Prompt))
                {
                    UiTheme.Apply();
                    UiTheme.BeginScaled();
                    InteractPrompt.Draw(Prompt, ViorelManual.ItemName);
                }

                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            GUI.depth = -6;
            EnsureStyles();

            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f * previous.a);
            GUI.DrawTexture(new Rect(0f, 0f, UiTheme.Width, UiTheme.Height), Texture2D.whiteTexture);
            GUI.color = previous;

            // A small tilt and a slide on every flip, so it feels like a crumpled booklet.
            var flip = Mathf.Clamp01((Time.unscaledTime - m_FlipTime) / 0.25f);
            var tilt = (m_Page % 2 == 0 ? -1.6f : 1.3f) * Mathf.SmoothStep(0f, 1f, flip);
            var page = new Rect((UiTheme.Width - k_PageWidth) * 0.5f + (1f - flip) * 30f, (UiTheme.Height - k_PageHeight) * 0.5f, k_PageWidth, k_PageHeight);
            // Not GUIUtility.RotateAroundPivot: it puts the pivot in the wrong place under UiTheme.BeginScaled's matrix (#399).
            var matrix = LoadingPosterArt.PushTransform(page.center, tilt);
            DrawPage(page, ViorelManual.Pages[m_Page]);
            GUI.matrix = matrix;

            // Click left half = back, right half = forward.
            var current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && page.Contains(current.mousePosition))
            {
                Flip(current.mousePosition.x < page.center.x ? -1 : 1);
                current.Use();
            }

            UiTheme.KeyHints(UiTheme.Width * 0.5f, page.yMax + 30f, 560f,
                $"A / D: Turn page ({m_Page + 1}/{ViorelManual.PageCount}) · U: Close");
        }

        void DrawPage(Rect page, ManualPage content)
        {
            Fill(page, k_PaperTint);

            // Grease stains, a coffee ring and a torn corner, always in the same place on the same page.
            var random = new System.Random(31 + m_Page * 17);
            for (var i = 0; i < 4; i++)
            {
                var size = 50f + (float)random.NextDouble() * 90f;
                Dot(new Vector2(page.x + (float)random.NextDouble() * page.width, page.y + (float)random.NextDouble() * page.height), size, k_Grease);
            }

            Ring(new Vector2(page.xMax - 80f - m_Page * 25f, page.yMax - 90f), 46f, 5f, k_Coffee);
            Line(new Vector2(page.xMax - 40f, page.y), new Vector2(page.xMax, page.y + 40f), 3f, new Color(0f, 0f, 0f, 0.3f));

            var x = page.x + 30f;
            var width = page.width - 60f;
            if (m_Page == 0)
            {
                GUI.Label(new Rect(x, page.y + 16f, width, 46f), ViorelManual.Title, m_Title);
            }

            var headingY = page.y + (m_Page == 0 ? 66f : 24f);
            GUI.Label(new Rect(x, headingY, width, 36f), content.Heading, m_Heading);
            // Angry double underline.
            Line(new Vector2(x, headingY + 36f), new Vector2(x + width * 0.8f, headingY + 38f), 3f, k_Red);
            Line(new Vector2(x + 10f, headingY + 43f), new Vector2(x + width * 0.75f, headingY + 44f), 2f, k_Red);

            var doodle = new Rect(x, headingY + 56f, width, 260f);
            DrawDoodle(doodle, content.Doodle);

            var y = doodle.yMax + 14f;
            foreach (var line in content.Lines)
            {
                GUI.Label(new Rect(x, y, width, 44f), "- " + line, m_Line);
                y += 44f;
            }
        }

        void DrawDoodle(Rect area, ManualDoodle doodle)
        {
            var c = area.center;
            switch (doodle)
            {
                case ManualDoodle.Debt:
                    GUI.Label(new Rect(area.x, c.y - 50f, area.width, 70f), $"{BrailaEconomy.TotalDebtLei:N0}", m_Scrawl);
                    for (var i = 0; i < 3; i++)
                    {
                        Ellipse(new Vector2(c.x + i * 3f, c.y - 16f + i * 2f), 150f + i * 8f, 60f + i * 5f, 3f, k_Red);
                    }

                    Moustache(new Vector2(c.x, c.y + 80f), 1.2f);
                    break;

                case ManualDoodle.DayAndNight:
                    var sun = new Vector2(area.x + area.width * 0.25f, area.y + 60f);
                    Ring(sun, 32f, 3f, k_Pencil);
                    for (var i = 0; i < 10; i++)
                    {
                        var a = i * Mathf.PI * 2f / 10f;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Line(sun + dir * 42f, sun + dir * 60f, 3f, k_Pencil);
                    }

                    Tent(new Vector2(sun.x, area.yMax - 30f), 1f);
                    var moon = new Vector2(area.x + area.width * 0.75f, area.y + 60f);
                    Ring(moon, 32f, 3f, k_Pencil);
                    Dot(moon + new Vector2(14f, -8f), 52f, k_PaperTint);
                    Cigarette(new Vector2(moon.x, area.yMax - 60f), 1.2f);
                    Line(new Vector2(c.x, area.y + 10f), new Vector2(c.x, area.yMax - 10f), 2f, k_Pencil);
                    break;

                case ManualDoodle.Money:
                    Tent(new Vector2(area.x + 70f, area.y + 110f), 0.7f);
                    Cigarette(new Vector2(area.x + 70f, area.yMax - 50f), 1f);
                    var coins = new Vector2(c.x + 10f, c.y);
                    for (var i = 0; i < 4; i++)
                    {
                        Ellipse(coins + new Vector2(0f, -i * 12f), 46f, 16f, 3f, k_Pencil);
                    }

                    Arrow(new Vector2(area.x + 130f, area.y + 90f), coins + new Vector2(-50f, -20f));
                    Arrow(new Vector2(area.x + 130f, area.yMax - 50f), coins + new Vector2(-50f, 20f));
                    Arrow(coins + new Vector2(55f, 0f), new Vector2(area.xMax - 80f, c.y));
                    Moustache(new Vector2(area.xMax - 45f, c.y), 0.6f);
                    break;

                case ManualDoodle.Hiring:
                    for (var i = 0; i < 4; i++)
                    {
                        StickFigure(new Vector2(area.x + 70f + i * 105f, area.yMax - 30f), i == 1 ? 1.15f : 0.95f, i == 1);
                    }

                    Line(new Vector2(c.x - 90f, area.y + 20f), new Vector2(c.x + 90f, area.y + 20f), 3f, k_Pencil);
                    Line(new Vector2(c.x - 90f, area.y + 70f), new Vector2(c.x + 90f, area.y + 70f), 3f, k_Pencil);
                    Line(new Vector2(c.x - 90f, area.y + 20f), new Vector2(c.x - 90f, area.y + 70f), 3f, k_Pencil);
                    Line(new Vector2(c.x + 90f, area.y + 20f), new Vector2(c.x + 90f, area.y + 70f), 3f, k_Pencil);
                    GUI.Label(new Rect(c.x - 90f, area.y + 22f, 180f, 46f), "HIRING", m_Heading);
                    break;

                case ManualDoodle.DontGetCaught:
                    // The bear: a big round head, ears, a police hat.
                    var head = new Vector2(c.x - 70f, c.y + 20f);
                    Ring(head, 60f, 4f, k_Pencil);
                    Ring(head + new Vector2(-48f, -48f), 18f, 3f, k_Pencil);
                    Ring(head + new Vector2(48f, -48f), 18f, 3f, k_Pencil);
                    Line(head + new Vector2(-50f, -62f), head + new Vector2(50f, -62f), 6f, k_Pencil);
                    Line(head + new Vector2(-35f, -90f), head + new Vector2(35f, -90f), 4f, k_Pencil);
                    Line(head + new Vector2(-35f, -90f), head + new Vector2(-45f, -62f), 4f, k_Pencil);
                    Line(head + new Vector2(35f, -90f), head + new Vector2(45f, -62f), 4f, k_Pencil);
                    Dot(head + new Vector2(-20f, -10f), 12f, k_Pencil);
                    Dot(head + new Vector2(20f, -10f), 12f, k_Pencil);
                    Dot(head + new Vector2(0f, 15f), 16f, k_Pencil);
                    // A jail cell, scribbled out.
                    var cell = new Rect(c.x + 50f, c.y - 60f, 130f, 150f);
                    for (var i = 0; i < 5; i++)
                    {
                        Line(new Vector2(cell.x + i * 32f, cell.y), new Vector2(cell.x + i * 32f, cell.yMax), 3f, k_Pencil);
                    }

                    Line(new Vector2(cell.x - 10f, cell.y - 10f), new Vector2(cell.xMax + 10f, cell.yMax + 10f), 6f, k_Red);
                    Line(new Vector2(cell.xMax + 10f, cell.y - 10f), new Vector2(cell.x - 10f, cell.yMax + 10f), 6f, k_Red);
                    break;
            }
        }

        void Tent(Vector2 bottom, float scale)
        {
            var top = bottom + new Vector2(0f, -110f * scale);
            Line(top, bottom + new Vector2(-70f * scale, 0f), 3f, k_Pencil);
            Line(top, bottom + new Vector2(70f * scale, 0f), 3f, k_Pencil);
            Line(bottom + new Vector2(-70f * scale, 0f), bottom + new Vector2(70f * scale, 0f), 3f, k_Pencil);
            Line(top, top + new Vector2(0f, -20f * scale), 2f, k_Pencil);
            Line(top + new Vector2(0f, -20f * scale), top + new Vector2(18f * scale, -14f * scale), 2f, k_Red);
            for (var i = -2; i <= 2; i++)
            {
                Line(top, bottom + new Vector2(i * 28f * scale, 0f), 1.5f, k_Pencil);
            }
        }

        void Cigarette(Vector2 center, float scale)
        {
            var left = center + new Vector2(-60f * scale, 0f);
            var right = center + new Vector2(60f * scale, 0f);
            Line(left, right, 14f * scale, Color.white);
            Line(right + new Vector2(-24f * scale, 0f), right, 14f * scale, new Color(0.85f, 0.55f, 0.25f));
            Dot(left, 16f * scale, k_Red);
            for (var i = 0; i < 3; i++)
            {
                Line(left + new Vector2(-6f - i * 8f, -12f - i * 14f), left + new Vector2(4f - i * 8f, -24f - i * 14f), 2f, new Color(0.4f, 0.4f, 0.4f, 0.7f));
            }
        }

        void Moustache(Vector2 center, float scale)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                var previous = center;
                for (var i = 1; i <= 8; i++)
                {
                    var t = i / 8f;
                    var point = center + new Vector2(side * t * 80f * scale, Mathf.Sin(t * Mathf.PI) * 18f * scale - t * t * 26f * scale);
                    Line(previous, point, (10f - t * 8f) * scale, k_Pencil);
                    previous = point;
                }
            }
        }

        void StickFigure(Vector2 feet, float scale, bool beard)
        {
            var hip = feet + new Vector2(0f, -50f * scale);
            var neck = hip + new Vector2(0f, -55f * scale);
            var head = neck + new Vector2(0f, -20f * scale);
            Ring(head, 18f * scale, 3f, k_Pencil);
            Line(neck, hip, 3f, k_Pencil);
            Line(hip, feet + new Vector2(-18f * scale, 0f), 3f, k_Pencil);
            Line(hip, feet + new Vector2(18f * scale, 0f), 3f, k_Pencil);
            Line(neck + new Vector2(0f, 12f * scale), neck + new Vector2(-28f * scale, 40f * scale), 3f, k_Pencil);
            Line(neck + new Vector2(0f, 12f * scale), neck + new Vector2(28f * scale, 40f * scale), 3f, k_Pencil);
            if (beard)
            {
                Dot(head + new Vector2(0f, 16f * scale), 22f * scale, k_Pencil);
            }
        }

        void Arrow(Vector2 from, Vector2 to)
        {
            Line(from, to, 3f, k_Pencil);
            var dir = (to - from).normalized;
            var side = new Vector2(-dir.y, dir.x);
            Line(to, to - dir * 16f + side * 9f, 3f, k_Pencil);
            Line(to, to - dir * 16f - side * 9f, 3f, k_Pencil);
        }

        static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static void Dot(Vector2 center, float size, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), UiTheme.SoftDot);
            GUI.color = previous;
        }

        static void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            var delta = b - a;
            var length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            var previous = GUI.color;
            GUI.color = color;
            var matrix = LoadingPosterArt.PushTransform(a, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            GUI.DrawTexture(new Rect(a.x, a.y - width * 0.5f, length, width), Texture2D.whiteTexture);
            GUI.matrix = matrix;
            GUI.color = previous;
        }

        static void Ring(Vector2 center, float radius, float width, Color color) => Ellipse(center, radius, radius, width, color);

        static void Ellipse(Vector2 center, float radiusX, float radiusY, float width, Color color)
        {
            const int segments = 28;
            var previous = center + new Vector2(radiusX, 0f);
            for (var i = 1; i <= segments; i++)
            {
                var a = i * Mathf.PI * 2f / segments;
                var point = center + new Vector2(Mathf.Cos(a) * radiusX, Mathf.Sin(a) * radiusY);
                Line(previous, point, width, color);
                previous = point;
            }
        }

        void EnsureStyles()
        {
            m_Title ??= new GUIStyle(UiTheme.Title) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = k_Red } };
            m_Heading ??= new GUIStyle(UiTheme.Heading) { fontSize = 24, alignment = TextAnchor.MiddleLeft, normal = { textColor = k_Pencil } };
            m_Line ??= new GUIStyle(UiTheme.Body) { fontSize = 16, wordWrap = true, normal = { textColor = k_Pencil } };
            m_Scrawl ??= new GUIStyle(UiTheme.Title) { fontSize = 56, alignment = TextAnchor.MiddleCenter, normal = { textColor = k_Pencil } };
        }
    }
}
