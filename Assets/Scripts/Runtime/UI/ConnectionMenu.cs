using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using CircusGame.Abilities;
using CircusGame.Networking;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Host/join menu and the small in-game session panel, drawn with IMGUI in the shared <see cref="UiTheme"/>
    /// (circus poster style). It only talks to <see cref="SessionService"/>; swap it for uGUI/UI Toolkit later.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        const float k_ReferenceHeight = 720f;
        const float k_PrankControlHeight = 34f;

        SessionService m_Session;
        string m_JoinAddress = NetworkDefaults.LoopbackAddress;
        string m_PortText = NetworkDefaults.Port.ToString();
        string m_InputError;
        string m_LocalAddresses;
        string m_LocalAddressesLabel;
        // The in-game corner line is rebuilt only when what it shows changes (OnGUI runs at least twice per frame).
        string m_HudLine;
        string m_HudRole;
        string m_HudYou;
        int m_HudPlayerCount = -1;
        int m_HudMaxPlayers = -1;
        GUIStyle m_MessageStyle;
        bool m_ShowSettings;
        bool m_WasCursorFree;

        public void Initialize(SessionService session, ushort port)
        {
            m_Session = session;
            m_PortText = port.ToString();
            m_LocalAddresses = FindLocalAddresses();
            m_LocalAddressesLabel = $"Din IP: {m_LocalAddresses}";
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
                DrawMainMenu(width, height);
            }
            else
            {
                DrawHud();
            }
        }

        void DrawMainMenu(float screenWidth, float screenHeight)
        {
            // Dim the overview shot so the menu reads, darker towards the bottom like an old poster.
            var previous = GUI.color;
            GUI.color = new Color(0.05f, 0.04f, 0.03f, 0.45f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = new Color(UiTheme.PosterRed.r, UiTheme.PosterRed.g, UiTheme.PosterRed.b, 0.9f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, 6f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, screenHeight - 6f, screenWidth, 6f), Texture2D.whiteTexture);
            GUI.color = previous;

            const float width = 380f;
            const float height = 368f;
            const float logoHeight = 96f;
            var top = Mathf.Max(12f, (screenHeight - height - logoHeight) * 0.5f);

            // Logo with a red offset print shadow, and a tagline under it.
            var logo = new Rect(0f, top, screenWidth, 62f);
            GUI.color = UiTheme.PosterRed;
            GUI.Label(new Rect(logo.x + 3f, logo.y + 3f, logo.width, logo.height), "Circus & Cigarettes", UiTheme.Logo);
            GUI.color = previous;
            GUI.Label(logo, "Circus & Cigarettes", UiTheme.Logo);
            UiTheme.Shadowed(new Rect(0f, logo.yMax, screenWidth, 24f), "Et omrejsende freakshow om dagen. En cigaretfabrik om natten.", UiTheme.Center, 1f);

            var area = new Rect((screenWidth - width) * 0.5f, top + logoHeight, width, height);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 18f, area.y + 14f, area.width - 36f, area.height - 28f));

            GUILayout.Label("Start et spil", UiTheme.Heading);
            GUILayout.Label("Co-op for 1 til 4 spillere over LAN eller direkte IP.", UiTheme.Small);
            GUILayout.Space(8f);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Port (UDP)", GUILayout.Width(90f));
            m_PortText = GUILayout.TextField(m_PortText, 5);
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            if (UiTheme.Button("Host spil", GUILayout.Height(36f)))
            {
                HostClicked();
            }

            GUILayout.Space(12f);
            GUILayout.Label("Værtens IP-adresse (fx 192.168.1.20 eller 100.x.y.z fra Tailscale)", UiTheme.Small);
            m_JoinAddress = GUILayout.TextField(m_JoinAddress, 64);
            GUILayout.Space(4f);

            if (UiTheme.Button("Join spil", GUILayout.Height(36f)))
            {
                JoinClicked();
            }

            GUILayout.Space(8f);
            var hasError = !string.IsNullOrEmpty(m_InputError);
            var message = hasError ? m_InputError : m_Session.StatusMessage;
            if (!string.IsNullOrEmpty(message))
            {
                m_MessageStyle.normal.textColor = hasError ? UiTheme.DirtyMoney : UiTheme.Paper;
                GUILayout.Label(message, m_MessageStyle);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(m_LocalAddressesLabel, UiTheme.Small);
            GUILayout.BeginHorizontal();
            if (UiTheme.Button(m_ShowSettings ? "Skjul indstillinger" : "Indstillinger"))
            {
                m_ShowSettings = !m_ShowSettings;
                if (!m_ShowSettings)
                {
                    GameSettings.Save();
                }
            }

            if (!Application.isEditor && UiTheme.Button("Afslut", GUILayout.Width(80f)))
            {
                Application.Quit();
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (m_ShowSettings)
            {
                const float settingsWidth = 260f;
                const float settingsHeight = 190f + GraphicsOptions.ControlsHeight + GameSettings.HintControlsHeight;
                var settingsArea = new Rect(area.xMax + 12f, area.y, settingsWidth, settingsHeight);
                if (settingsArea.xMax > screenWidth - 8f)
                {
                    // Narrow window: put it under the menu instead.
                    settingsArea = new Rect(area.x, Mathf.Min(area.yMax + 8f, screenHeight - settingsHeight - 8f), width, settingsHeight);
                }

                UiTheme.Panel(settingsArea);
                GUILayout.BeginArea(new Rect(settingsArea.x + 14f, settingsArea.y + 10f, settingsArea.width - 28f, settingsArea.height - 20f));
                GUILayout.Label("Indstillinger", UiTheme.Heading);
                GameSettings.DrawControls();
                GUILayout.EndArea();
            }
        }

        void DrawHud()
        {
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
        static void DrawPrankSetting()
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
                GUILayout.Label($"{PrankTexts.ModeName(mode)} (værten bestemmer)", UiTheme.Small);
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        void HostClicked()
        {
            m_InputError = null;
            if (!DirectIpEndpoint.TryParsePort(m_PortText, out var port))
            {
                m_InputError = "Porten skal være et tal mellem 1 og 65535.";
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
                m_InputError = "Porten skal være et tal mellem 1 og 65535.";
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
        }

        /// <summary>The IPv4 addresses friends can use to reach this machine (LAN, Tailscale).</summary>
        static string FindLocalAddresses()
        {
            var addresses = new List<string>();
            try
            {
                foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (networkInterface.OperationalStatus != OperationalStatus.Up ||
                        networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }

                    foreach (var unicast in networkInterface.GetIPProperties().UnicastAddresses)
                    {
                        if (unicast.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            addresses.Add(unicast.Address.ToString());
                        }
                    }
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"Could not list local IP addresses: {exception.Message}");
            }

            return addresses.Count > 0 ? string.Join(", ", addresses) : "ukendt";
        }
    }
}
