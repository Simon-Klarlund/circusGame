using CircusGame.Abilities;
using CircusGame.Networking;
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
        PauseMenu m_Pause;
        // The in-game corner line is rebuilt only when what it shows changes (OnGUI runs at least twice per frame).
        GUIStyle m_MessageStyle;
        bool m_WasCursorFree;

        public void Initialize(SessionService session, ushort port)
        {
            m_Session = session;
            m_MainMenu = new MainMenuScreen(session, port);
            m_Pause = new PauseMenu(session);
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
                m_Pause.Reset();
                return;
            }

            m_WasCursorFree = cursorFree;
            GUI.depth = -10;
            var screenWidth = UiTheme.Width;
            var screenHeight = UiTheme.Height;
            if (!connecting)
            {
                // The poster pause menu (UI-15); the game keeps running for the others.
                m_Pause.Draw(screenWidth, screenHeight);
                return;
            }

            var area = new Rect((screenWidth - 360f) * 0.5f, (screenHeight - 90f) * 0.5f, 360f, 90f);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 14f, area.y + 8f, area.width - 28f, area.height - 16f));
            GUILayout.Label(m_Session.StatusMessage, UiTheme.Body);
            GUILayout.FlexibleSpace();
            if (UiTheme.Button("Cancel"))
            {
                m_Session.Leave();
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
