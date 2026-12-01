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
        const float k_ReferenceHeight = 720f;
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

            var scale = Mathf.Max(1f, Screen.height / k_ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;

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

            // Playtest: the in-game panel was big and cluttered. It is now two short lines; the leave button only
            // shows while the mouse is free (Esc), when the player actually can click it.
            var cursorFree = Cursor.lockState != CursorLockMode.Locked;
            if (WardrobeMenu.AnyOpen)
            {
                // The wardrobe fills the left side; the session panel would sit on top of it.
                return;
            }

            // When the mouse is free this panel holds the settings, so it must draw over the show's status box.
            GUI.depth = cursorFree ? -10 : 0;
            if (m_WasCursorFree && !cursorFree)
            {
                GameSettings.Save();
            }

            m_WasCursorFree = cursorFree;
            var area = new Rect(12f, 12f, 330f, cursorFree ? 270f + k_PrankControlHeight + GraphicsOptions.ControlsHeight + GameSettings.HintControlsHeight : 58f);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 7f, area.width - 24f, area.height - 14f));

            if (m_Session.State == SessionState.Connecting)
            {
                GUILayout.Label(m_Session.StatusMessage, UiTheme.Body);
            }
            else
            {
                var role = m_Session.State == SessionState.Hosting ? "Vært" : "Forbundet";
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
                    var youText = you != null ? $" · Du er {you}" : string.Empty;
                    m_HudLine = $"<b>{role}</b> · {count}/{max} spillere{youText}";
                }

                GUILayout.Label(m_HudLine, UiTheme.Body);
                GUILayout.Label(cursorFree ? m_Session.StatusMessage : "Esc: frigør musen (og vis menuen)", UiTheme.Hint);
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
                var leaveLabel = m_Session.State == SessionState.Connecting ? "Annullér" :
                    m_Session.State == SessionState.Hosting ? "Stop spillet" : "Forlad spillet";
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
