using CircusGame.Lobby;
using CircusGame.Networking;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The title screen (CH-2): logo and a column of big buttons on the poster backdrop over the live game shot, with
    /// a card on the right for New Game (port, open the lobby), Join Game (address, port) and Settings. Continue is
    /// shown greyed out until saved games exist (CH-13). Plain class drawn by <see cref="ConnectionMenu"/> while offline;
    /// it only talks to <see cref="SessionService"/>.
    /// </summary>
    sealed class MainMenuScreen
    {
        enum Page
        {
            None,
            NewGame,
            Join,
            Settings,
            Credits,
        }

        const float k_ColumnX = 64f;
        const float k_ButtonWidth = 280f;
        const float k_ButtonHeight = 46f;
        const float k_CardWidth = 380f;

        readonly SessionService m_Session;
        string m_JoinAddress = NetworkDefaults.LoopbackAddress;
        string m_PortText;
        string m_InputError;
        string m_NameText;
        Page m_Page;
        float m_PageChangedAt = -10f;
        float m_FadeStart = -10f;
        float m_LastDrawAt = -10f;

        const float k_FadeInSeconds = 0.7f;
        const float k_CardSlideSeconds = 0.22f;
        GUIStyle m_BigButton;
        GUIStyle m_MessageStyle;
        GUIStyle m_Footer;
        GUIStyle m_Kicker;
        GUIStyle m_Link;
        GUIStyle m_Credits;
        Vector2 m_SettingsScroll;
        string m_HoveredButton;
        float m_Delta;
        readonly System.Collections.Generic.Dictionary<string, float> m_Hover = new System.Collections.Generic.Dictionary<string, float>();

        public MainMenuScreen(SessionService session, ushort port)
        {
            m_Session = session;
            m_PortText = port.ToString();
        }

        /// <summary>Called by the launch options so the fields show what was used.</summary>
        public void SetFields(string joinAddress, ushort port)
        {
            if (!string.IsNullOrEmpty(joinAddress))
            {
                m_JoinAddress = joinAddress;
            }

            m_PortText = port.ToString();
        }

        /// <summary>Draws the whole screen. Call inside OnGUI after <see cref="UiTheme.Apply"/> and <see cref="UiTheme.BeginScaled"/>.</summary>
        public void Draw(float width, float height)
        {
            EnsureStyles();
            // POL-10: the menu comes up out of black whenever it appears (first start, or back from the game).
            if (Time.unscaledTime - m_LastDrawAt > 0.5f)
            {
                m_FadeStart = Time.unscaledTime;
            }

            m_LastDrawAt = Time.unscaledTime;
            MenuBackdrop.Draw(width, height, 0f);

            if (Event.current.type == EventType.Repaint)
            {
                m_Delta = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            }

            var top = Mathf.Max(40f, height * 0.13f);
            var previous = GUI.color;
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, 0.9f);
            GUI.Label(new Rect(k_ColumnX + 2f, top - 22f, 600f, 18f), $"★  {MainMenuTexts.Kicker}  ★", m_Kicker);
            GUI.color = previous;
            var y = MenuBackdrop.DrawLogo(k_ColumnX, top, Mathf.Min(720f, width - k_ColumnX - 16f), MainMenuTexts.Tagline);
            y += 30f;

            // Continue only appears once there is a saved game to continue (ST-4); until autosave (CH-13) it stays hidden.
            if (MenuButton(ref y, MainMenuTexts.NewGame, m_Page == Page.NewGame))
            {
                Toggle(Page.NewGame);
            }

            if (MenuButton(ref y, MainMenuTexts.JoinGame, m_Page == Page.Join))
            {
                Toggle(Page.Join);
            }

            if (MenuButton(ref y, MainMenuTexts.Settings, m_Page == Page.Settings))
            {
                Toggle(Page.Settings);
                if (m_Page != Page.Settings)
                {
                    GameSettings.Save();
                }
            }

            if (MenuButton(ref y, MainMenuTexts.Credits, m_Page == Page.Credits))
            {
                Toggle(Page.Credits);
            }

            if (!Application.isEditor && MenuButton(ref y, MainMenuTexts.Quit, false))
            {
                Application.Quit();
            }

            GUI.Label(new Rect(k_ColumnX, height - 40f, 600f, 20f), $"{MainMenuTexts.ChapterLine}  ·  demo build {Application.version}", m_Footer);

            // The stage builder test scene used to float as a big button over the shot; now it is a quiet link (MM-1).
            var link = new Rect(width - 236f, height - 42f, 216f, 22f);
            if (GUI.Button(link, MainMenuTexts.StageBuilder, m_Link))
            {
                UiTheme.PlayClick();
                CircusGame.Stage.StageSceneSwitcher.OpenStageBuilder();
            }

            if (m_Page != Page.None)
            {
                // The card sits right of the button column, or under it when the window is narrow.
                var cardX = k_ColumnX + k_ButtonWidth + 40f;
                var cardTop = top + 140f;
                if (cardX + k_CardWidth > width - 16f)
                {
                    cardX = Mathf.Max(16f, width - k_CardWidth - 16f);
                }

                // POL-10: the card slides in from the left and fades up instead of popping.
                var slide = Mathf.Clamp01((Time.unscaledTime - m_PageChangedAt) / k_CardSlideSeconds);
                var eased = 1f - (1f - slide) * (1f - slide);
                var oldMatrix = GUI.matrix;
                var oldColor = GUI.color;
                GUI.matrix = oldMatrix * Matrix4x4.Translate(new Vector3((1f - eased) * -28f, 0f, 0f));
                GUI.color = new Color(oldColor.r, oldColor.g, oldColor.b, oldColor.a * eased);
                DrawCard(new Rect(cardX, cardTop, k_CardWidth, Mathf.Min(CardHeight, height - cardTop - 48f)));
                GUI.color = oldColor;
                GUI.matrix = oldMatrix;
            }

            var fade = 1f - Mathf.Clamp01((Time.unscaledTime - m_FadeStart) / k_FadeInSeconds);
            if (fade > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        float CardHeight => m_Page switch
        {
            Page.Settings => 270f + GraphicsOptions.ControlsHeight + GameSettings.HintControlsHeight,
            Page.Credits => CreditsHeight(),
            _ => 250f,
        };

        // Measured, because a fixed height cut off the last credit lines once they wrapped.
        float CreditsHeight()
        {
            var height = 28f + UiTheme.Heading.CalcHeight(new GUIContent(MainMenuTexts.Credits), k_CardWidth - 36f) + 6f;
            foreach (var line in MainMenuTexts.CreditLines)
            {
                height += m_Credits.CalcHeight(new GUIContent(line), k_CardWidth - 36f) + m_Credits.margin.vertical;
            }

            return height + 8f;
        }

        void Toggle(Page page)
        {
            m_Page = m_Page == page ? Page.None : page;
            m_PageChangedAt = Time.unscaledTime;
            m_InputError = null;
        }

        // Poster-ticket buttons (MM-1): velvet red that warms to circus red, slides right and turns the text gold on
        // hover, with a gold edge, a drop shadow and a tick when the mouse arrives.
        bool MenuButton(ref float y, string text, bool selected)
        {
            var rect = new Rect(k_ColumnX, y, k_ButtonWidth, k_ButtonHeight);
            y += k_ButtonHeight + 10f;

            var hovered = rect.Contains(Event.current.mousePosition);
            if (hovered && m_HoveredButton != text)
            {
                m_HoveredButton = text;
                UiTheme.PlayTick();
            }
            else if (!hovered && m_HoveredButton == text)
            {
                m_HoveredButton = null;
            }

            m_Hover.TryGetValue(text, out var amount);
            if (Event.current.type == EventType.Repaint)
            {
                amount = Mathf.MoveTowards(amount, hovered || selected ? 1f : 0f, m_Delta * 7f);
                m_Hover[text] = amount;
            }

            var eased = amount * amount * (3f - 2f * amount);
            var face = new Rect(rect.x + eased * 12f, rect.y, rect.width, rect.height);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.35f);
            GUI.DrawTexture(new Rect(face.x + 4f, face.y + 5f, face.width, face.height), Texture2D.whiteTexture);
            GUI.color = Color.Lerp(new Color(0.42f, 0.06f, 0.07f, 0.92f), new Color(0.70f, 0.15f, 0.13f, 1f), eased);
            GUI.DrawTexture(face, Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0f, 0f, 0.18f);
            GUI.DrawTexture(new Rect(face.x, face.yMax - 4f, face.width, 4f), Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.72f, 0.22f, 1f);
            GUI.DrawTexture(new Rect(face.x, face.y, Mathf.Lerp(4f, 9f, eased), face.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.72f, 0.22f, 0.35f + 0.5f * eased);
            GUI.DrawTexture(new Rect(face.x, face.y, face.width, 1.5f), Texture2D.whiteTexture);
            GUI.color = Color.Lerp(UiTheme.Paper, UiTheme.PrintYellow, eased);
            GUI.Label(new Rect(face.x + 8f * eased, face.y, face.width, face.height), text, m_BigButton);
            GUI.color = previous;

            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                return false;
            }

            UiTheme.PlayClick();
            return true;
        }

        void DrawCard(Rect area)
        {
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 18f, area.y + 14f, area.width - 36f, area.height - 28f));
            switch (m_Page)
            {
                case Page.NewGame:
                    DrawNewGame();
                    break;
                case Page.Join:
                    DrawJoin();
                    break;
                case Page.Credits:
                    GUILayout.Label(MainMenuTexts.Credits, UiTheme.Heading);
                    GUILayout.Space(6f);
                    foreach (var line in MainMenuTexts.CreditLines)
                    {
                        GUILayout.Label(line, m_Credits);
                    }

                    break;
                case Page.Settings:
                    GUILayout.Label(MainMenuTexts.Settings, UiTheme.Heading);
                    m_SettingsScroll = GUILayout.BeginScrollView(m_SettingsScroll);
                    DrawNameField();
                    GameSettings.DrawControls();
                    GUILayout.EndScrollView();
                    break;
            }

            GUILayout.EndArea();
        }

        void DrawNewGame()
        {
            GUILayout.Label(MainMenuTexts.NewGameTitle, UiTheme.Heading);
            GUILayout.Label(MainMenuTexts.NewGameBody, UiTheme.Small);
            GUILayout.Space(10f);
            DrawPortField();
            GUILayout.Space(10f);
            if (UiTheme.Button(MainMenuTexts.HostButton, GUILayout.Height(40f)))
            {
                HostClicked();
            }

            DrawMessage();
        }

        void DrawJoin()
        {
            GUILayout.Label(MainMenuTexts.JoinTitle, UiTheme.Heading);
            GUILayout.Label(MainMenuTexts.JoinBody, UiTheme.Small);
            GUILayout.Space(8f);
            GUILayout.Label(MainMenuTexts.HostAddress, UiTheme.Small);
            m_JoinAddress = GUILayout.TextField(m_JoinAddress, 64);
            GUILayout.Space(6f);
            DrawPortField();
            GUILayout.Space(10f);
            if (UiTheme.Button(MainMenuTexts.JoinButton, GUILayout.Height(40f)))
            {
                JoinClicked();
            }

            DrawMessage();
        }

        // The name picked on first launch (ST-6); saved as soon as it is usable.
        void DrawNameField()
        {
            m_NameText ??= PlayerProfile.Name;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Your name", GUILayout.Width(90f));
            var edited = GUILayout.TextField(m_NameText, PlayerNameRules.MaxLength);
            GUILayout.EndHorizontal();
            if (edited != m_NameText)
            {
                m_NameText = edited;
                PlayerProfile.TrySetName(edited);
            }

            GUILayout.Space(6f);
        }

        void DrawPortField()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(MainMenuTexts.Port, GUILayout.Width(90f));
            m_PortText = GUILayout.TextField(m_PortText, 5);
            GUILayout.EndHorizontal();
        }

        void DrawMessage()
        {
            GUILayout.Space(8f);
            var hasError = !string.IsNullOrEmpty(m_InputError);
            var message = hasError ? m_InputError : m_Session.StatusMessage;
            if (!string.IsNullOrEmpty(message))
            {
                m_MessageStyle.normal.textColor = hasError ? UiTheme.DirtyMoney : UiTheme.Paper;
                GUILayout.Label(message, m_MessageStyle);
            }
        }

        void HostClicked()
        {
            m_InputError = null;
            if (!DirectIpEndpoint.TryParsePort(m_PortText, out var port))
            {
                m_InputError = MainMenuTexts.PortError;
                UiTheme.PlayError();
                return;
            }

            m_Session.Host(new DirectIpConnection(new DirectIpEndpoint(NetworkDefaults.LoopbackAddress, port)));
        }

        void JoinClicked()
        {
            m_InputError = null;
            if (!DirectIpEndpoint.TryParsePort(m_PortText, out var port))
            {
                m_InputError = MainMenuTexts.PortError;
                UiTheme.PlayError();
                return;
            }

            if (!DirectIpEndpoint.TryParse(m_JoinAddress, port, out var endpoint, out var error))
            {
                m_InputError = error;
                UiTheme.PlayError();
                return;
            }

            m_Session.Join(new DirectIpConnection(endpoint));
        }

        void EnsureStyles()
        {
            m_MessageStyle ??= new GUIStyle(UiTheme.Body);
            m_Footer ??= new GUIStyle(UiTheme.Hint);
            if (m_Kicker == null)
            {
                m_Kicker = new GUIStyle(UiTheme.Heading) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
                m_Kicker.normal.textColor = Color.white;
                m_Link = new GUIStyle(UiTheme.Hint) { alignment = TextAnchor.MiddleRight };
                m_Link.hover.textColor = UiTheme.PrintYellow;
                m_Credits = new GUIStyle(UiTheme.Small) { richText = true, wordWrap = true };
            }

            if (m_BigButton == null)
            {
                m_BigButton = new GUIStyle(UiTheme.Heading)
                {
                    fontSize = 22,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(24, 12, 2, 2),
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                };
                m_BigButton.normal.textColor = Color.white;
            }
        }
    }
}
