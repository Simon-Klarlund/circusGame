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
        GUIStyle m_BigButton;
        GUIStyle m_BigButtonSelected;
        GUIStyle m_MessageStyle;
        GUIStyle m_Footer;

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
            MenuBackdrop.Draw(width, height, 0f);

            var top = Mathf.Max(28f, height * 0.12f);
            var y = MenuBackdrop.DrawLogo(k_ColumnX, top, Mathf.Min(720f, width - k_ColumnX - 16f), MainMenuTexts.Tagline);
            y += 34f;

            if (MenuButton(ref y, MainMenuTexts.NewGame, m_Page == Page.NewGame))
            {
                Toggle(Page.NewGame);
            }

            var enabled = GUI.enabled;
            GUI.enabled = false;
            MenuButton(ref y, MainMenuTexts.Continue, false);
            GUI.enabled = enabled;
            GUI.Label(new Rect(k_ColumnX + 4f, y - 10f, k_ButtonWidth, 16f), MainMenuTexts.ContinueSoon, UiTheme.Hint);
            y += 8f;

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

            if (!Application.isEditor && MenuButton(ref y, MainMenuTexts.Quit, false))
            {
                Application.Quit();
            }

            GUI.Label(new Rect(k_ColumnX, height - 40f, 600f, 20f), $"{MainMenuTexts.ChapterLine}  ·  demo build {Application.version}", m_Footer);

            if (m_Page != Page.None)
            {
                // The card sits right of the button column, or under it when the window is narrow.
                var cardX = k_ColumnX + k_ButtonWidth + 40f;
                var cardTop = top + 140f;
                if (cardX + k_CardWidth > width - 16f)
                {
                    cardX = Mathf.Max(16f, width - k_CardWidth - 16f);
                }

                DrawCard(new Rect(cardX, cardTop, k_CardWidth, Mathf.Min(CardHeight, height - cardTop - 48f)));
            }
        }

        float CardHeight => m_Page == Page.Settings ? 270f + GraphicsOptions.ControlsHeight + GameSettings.HintControlsHeight : 250f;

        void Toggle(Page page)
        {
            m_Page = m_Page == page ? Page.None : page;
            m_InputError = null;
        }

        bool MenuButton(ref float y, string text, bool selected)
        {
            var rect = new Rect(k_ColumnX, y, k_ButtonWidth, k_ButtonHeight);
            y += k_ButtonHeight + 10f;
            if (!GUI.Button(rect, text, selected ? m_BigButtonSelected : m_BigButton))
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
                case Page.Settings:
                    GUILayout.Label(MainMenuTexts.Settings, UiTheme.Heading);
                    DrawNameField();
                    GameSettings.DrawControls();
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
            if (m_BigButton == null)
            {
                m_BigButton = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 22,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(22, 12, 4, 4),
                };
                m_BigButton.font = UiTheme.Heading.font;
                m_BigButtonSelected = new GUIStyle(m_BigButton);
                // A fresh state, so the shared hover state of the normal button keeps its own colour.
                m_BigButtonSelected.normal = new GUIStyleState { background = m_BigButton.hover.background, textColor = UiTheme.PrintYellow };
            }
        }
    }
}
