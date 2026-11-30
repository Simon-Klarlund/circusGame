using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using CircusGame.Networking;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Bare-bones host/join menu and in-game HUD, drawn with IMGUI so milestone 1 needs no UI assets.
    /// It only talks to <see cref="SessionService"/>; swap it for a proper uGUI/UI Toolkit menu later.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        const float k_ReferenceHeight = 720f;

        SessionService m_Session;
        string m_JoinAddress = NetworkDefaults.LoopbackAddress;
        string m_PortText = NetworkDefaults.Port.ToString();
        string m_InputError;
        string m_LocalAddresses;
        GUIStyle m_TitleStyle;
        GUIStyle m_WrapStyle;

        public void Initialize(SessionService session, ushort port)
        {
            m_Session = session;
            m_PortText = port.ToString();
            m_LocalAddresses = FindLocalAddresses();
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
            const float width = 380f;
            const float height = 390f;
            var area = new Rect((screenWidth - width) * 0.5f, (screenHeight - height) * 0.5f, width, height);

            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 16f, area.y + 12f, area.width - 32f, area.height - 24f));

            GUILayout.Label("Circus and Cigarettes", m_TitleStyle);
            GUILayout.Label("Milepæl 2: testshowet «Skæg og stige» med Stefan Lazar (co-op over LAN / direkte IP)", m_WrapStyle);
            GUILayout.Space(10f);

            GUILayout.Label("Port (UDP)");
            m_PortText = GUILayout.TextField(m_PortText, 5);
            GUILayout.Space(6f);

            if (GUILayout.Button("Host spil", GUILayout.Height(32f)))
            {
                HostClicked();
            }

            GUILayout.Space(10f);
            GUILayout.Label("Værtens IP-adresse (fx 192.168.1.20 eller 100.x.y.z fra Tailscale)", m_WrapStyle);
            m_JoinAddress = GUILayout.TextField(m_JoinAddress, 64);

            if (GUILayout.Button("Join spil", GUILayout.Height(32f)))
            {
                JoinClicked();
            }

            GUILayout.Space(8f);
            var message = !string.IsNullOrEmpty(m_InputError) ? m_InputError : m_Session.StatusMessage;
            if (!string.IsNullOrEmpty(message))
            {
                GUILayout.Label(message, m_WrapStyle);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label($"Din IP: {m_LocalAddresses}", m_WrapStyle);

            if (!Application.isEditor && GUILayout.Button("Afslut"))
            {
                Application.Quit();
            }

            GUILayout.EndArea();
        }

        void DrawHud()
        {
            // Playtest: the in-game panel was big and cluttered. It is now two short lines; the leave button only
            // shows while the mouse is free (Esc), when the player actually can click it.
            var cursorFree = Cursor.lockState != CursorLockMode.Locked;
            var area = new Rect(12f, 12f, 330f, cursorFree ? 96f : 60f);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 6f, area.width - 20f, area.height - 12f));

            if (m_Session.State == SessionState.Connecting)
            {
                GUILayout.Label(m_Session.StatusMessage, m_WrapStyle);
            }
            else
            {
                var role = m_Session.State == SessionState.Hosting ? "Vært" : "Forbundet";
                var local = FirstPersonPlayer.Local;
                var you = local != null ? $" · Du er {local.DisplayName}" : string.Empty;
                GUILayout.Label($"{role} · {FirstPersonPlayer.Players.Count}/{m_Session.MaxPlayers} spillere{you}");
                GUILayout.Label(cursorFree ? m_Session.StatusMessage : "Esc: frigør musen (og vis menuen)", m_WrapStyle);
            }

            if (cursorFree || m_Session.State == SessionState.Connecting)
            {
                GUILayout.FlexibleSpace();
                var leaveLabel = m_Session.State == SessionState.Connecting ? "Annullér" :
                    m_Session.State == SessionState.Hosting ? "Stop spillet" : "Forlad spillet";
                if (GUILayout.Button(leaveLabel))
                {
                    m_Session.Leave();
                }
            }

            GUILayout.EndArea();
        }

        void HostClicked()
        {
            m_InputError = null;
            if (!DirectIpEndpoint.TryParsePort(m_PortText, out var port))
            {
                m_InputError = "Porten skal være et tal mellem 1 og 65535.";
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
                return;
            }

            if (!DirectIpEndpoint.TryParse(m_JoinAddress, port, out var endpoint, out var error))
            {
                m_InputError = error;
                return;
            }

            m_Session.Join(new DirectIpConnection(endpoint));
        }

        void EnsureStyles()
        {
            if (m_TitleStyle != null)
            {
                return;
            }

            m_TitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            m_WrapStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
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
