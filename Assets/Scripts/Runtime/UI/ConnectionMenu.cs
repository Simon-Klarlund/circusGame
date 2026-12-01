using CircusGame.Abilities;
using CircusGame.Networking;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The title screen while offline (<see cref="MainMenuScreen"/>, CH-2) and the small in-game session panel, drawn
    /// with IMGUI in the shared <see cref="UiTheme"/> (circus poster style). The pre-game lobby is
    /// <c>LobbyScreen</c>. It only talks to <see cref="SessionService"/>; swap it for uGUI/UI Toolkit later.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        const float k_PrankControlHeight = 34f;

        SessionService m_Session;
        MainMenuScreen m_MainMenu;
        // The in-game corner line is rebuilt only when what it shows changes (OnGUI runs at least twice per frame).
        string m_HudLine;
        string m_HudRole;
        string m_HudYou;
        int m_HudPlayerCount = -1;
        int m_HudMaxPlayers = -1;
        GUIStyle m_MessageStyle;
        bool m_WasCursorFree;

        public void Initialize(SessionService session, ushort port)
        {
            m_Session = session;
            m_MainMenu = new MainMenuScreen(session, port);
        }

        /// <summary>Called by the launch options so the fields show what was used.</summary>
        public void SetFields(string joinAddress, ushort port) => m_MainMenu?.SetFields(joinAddress, port);

        void OnGUI()
        {
            if (m_Session == null)
            {
                return;
            }

            UiTheme.Apply();
            EnsureStyles();

            UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;

            if (m_Session.State == SessionState.Offline)
            {
                // The title screen and its New Game / Join cards (CH-2).
                m_MainMenu.Draw(width, height);
            }
            else
            {
                DrawHud();
            }
        }

        void DrawHud()
        {
            // The lobby (CH-2) has its own screen and its own Leave button.
            if (UiMenus.LobbyOpen)
            {
                return;
            }

            // The loading screen covers the connecting step; keep this corner quiet meanwhile.
            if (LoadingScreen.IsShowing && m_Session.State != SessionState.Connecting)
            {
                return;
            }

            // Playtest: the corner panel made the game look like a dev build. While playing nothing is drawn here; Esc
            // opens a centred pause menu with the session line, settings and leave (UI-12). Other panels that free
            // the mouse (phone, inventory) don't count as pausing.
            var cursorFree = Cursor.lockState != CursorLockMode.Locked;
            var connecting = m_Session.State == SessionState.Connecting;
            if (WardrobeMenu.AnyOpen || (!connecting && (!cursorFree || UiMenus.AnyOpen)))
            {
                if (m_WasCursorFree && !cursorFree)
                {
                    GameSettings.Save();
                }

                m_WasCursorFree = cursorFree;
                return;
            }

            m_WasCursorFree = cursorFree;
            GUI.depth = -10;
            var screenWidth = UiTheme.Width;
            var screenHeight = UiTheme.Height;
            if (!connecting)
            {
                var previous = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.5f * previous.a);
                GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            var panelHeight = connecting ? 90f : Mathf.Min(screenHeight - 24f, 330f + k_PrankControlHeight + GraphicsOptions.ControlsHeight + GameSettings.HintControlsHeight);
            var area = new Rect((screenWidth - 360f) * 0.5f, (screenHeight - panelHeight) * 0.5f, 360f, panelHeight);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 14f, area.y + 8f, area.width - 28f, area.height - 16f));
            if (!connecting)
            {
                GUILayout.Label("PAUSED", UiTheme.Title);
                if (UiTheme.Button("Resume"))
                {
                    UiMenus.RelockCursor();
                }

                GUILayout.Space(4f);
            }

            if (m_Session.State == SessionState.Connecting)
            {
                GUILayout.Label(m_Session.StatusMessage, UiTheme.Body);
            }
            else
            {
                var role = m_Session.State == SessionState.Hosting ? "Host" : "Connected";
                var local = FirstPersonPlayer.Local;
                var you = local != null ? local.DisplayName : null;
                var count = FirstPersonPlayer.Players.Count;
                var max = m_Session.MaxPlayers;
                if (m_HudLine == null || m_HudRole != role || m_HudYou != you || m_HudPlayerCount != count || m_HudMaxPlayers != max)
                {
                    m_HudRole = role;
                    m_HudYou = you;
                    m_HudPlayerCount = count;
                    m_HudMaxPlayers = max;
                    var youText = you != null ? $" · You are {you}" : string.Empty;
                    m_HudLine = $"<b>{role}</b> · {count}/{max} players{youText}";
                }

                GUILayout.Label(m_HudLine, UiTheme.Body);
                GUILayout.Label(m_Session.StatusMessage, UiTheme.Hint);
            }

            if (cursorFree && m_Session.State != SessionState.Connecting)
            {
                GUILayout.Space(6f);
                DrawPrankSetting();
                GameSettings.DrawControls();
            }

            if (cursorFree || m_Session.State == SessionState.Connecting)
            {
                GUILayout.FlexibleSpace();
                var leaveLabel = m_Session.State == SessionState.Connecting ? "Cancel" :
                    m_Session.State == SessionState.Hosting ? "Quit to menu" : "Leave game";
                if (UiTheme.Button(leaveLabel))
                {
                    m_Session.Leave();
                }
            }

            GUILayout.EndArea();
        }

        /// <summary>
        /// The lobby setting for pranks (#73, PK-3): the host clicks through the three modes, everyone else only sees
        /// what the host chose.
        /// </summary>
        internal static void DrawPrankSetting()
        {
            var abilities = AbilityNetwork.Current;
            if (abilities == null || !abilities.IsReady)
            {
                GUILayout.Space(k_PrankControlHeight);
                return;
            }

            var mode = abilities.PrankMode;
            GUILayout.BeginHorizontal(GUILayout.Height(k_PrankControlHeight - 4f));
            GUILayout.Label(PrankTexts.SettingLabel, UiTheme.Body, GUILayout.Width(120f));
            if (abilities.IsAuthority)
            {
                if (UiTheme.Button(PrankTexts.ModeName(mode)))
                {
                    abilities.SetPrankMode((PrankMode)(((int)mode + 1) % 3));
                }
            }
            else
            {
                GUILayout.Label($"{PrankTexts.ModeName(mode)} (the host decides)", UiTheme.Small);
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        void EnsureStyles()
        {
            m_MessageStyle ??= new GUIStyle(UiTheme.Body);
        }
    }
}
