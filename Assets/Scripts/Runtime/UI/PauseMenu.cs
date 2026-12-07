using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using CircusGame.Networking;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The Esc pause menu (UI-15): the title screen's poster look over the live game, a column of big buttons (Resume,
    /// Controls, Settings, Invite friends, Main menu, Quit) and a card on the right for the open page. Co-op never
    /// stops the world, so the game keeps running for everyone else; the tagline says so. Leaving as the host ends the
    /// session for everyone, so Main menu and Quit ask once first. Plain class drawn by <see cref="ConnectionMenu"/>;
    /// it only talks to <see cref="SessionService"/>.
    /// </summary>
    sealed class PauseMenu
    {
        enum Page
        {
            None,
            Controls,
            Settings,
            Invite,
            ConfirmMenu,
            ConfirmQuit,
        }

        const float k_ColumnX = 64f;
        const float k_ButtonWidth = 280f;
        const float k_ButtonHeight = 44f;
        const float k_CardWidth = 440f;

        // Keys as they are bound in the code (the input actions asset and the small per-system actions).
        // A row with one entry is a group heading.
        static readonly string[][] s_Controls =
        {
            new[] { "On foot" },
            new[] { "Move", "W A S D" }, new[] { "Look", "Mouse" }, new[] { "Jump", "Space" }, new[] { "Sprint", "Left Shift" },
            new[] { "Interact", "E (hold for some)" }, new[] { "Pick a bag slot", "1-6 or scroll" }, new[] { "Drop what you hold", "G" },
            new[] { "Inventory", "I" }, new[] { "Abilities wheel", "Hold X" }, new[] { "Phone (shop, map)", "Tab" },
            new[] { "Wardrobe", "O" }, new[] { "Map (pins, waypoint)", "M" }, new[] { "Viorel's manual (once found)", "U" }, new[] { "Day board", "L" }, new[] { "Morning board", "N" },
            new[] { "Tips: dismiss / turn off", "F1 / F2" }, new[] { "FPS counter", "F3 or `" },
            new[] { "Truck" },
            new[] { "Drive", "W A S D, Space brakes" }, new[] { "Horn", "V" }, new[] { "Get out", "Hold E" },
            new[] { "Cab radio / windows (passenger)", "R / T" }, new[] { "Beer / smoke (truck or crew table)", "B / C" },
            new[] { "Cargo at the bed, hidden crate at the tailgate", "Y / E" },
            new[] { "Show" },
            new[] { "Hype meter", "H" }, new[] { "Smoke ring / use", "Left click" }, new[] { "Throw", "Right click" },
            new[] { "Pose / bow", "Q" }, new[] { "Drink", "R" }, new[] { "Clap / boo (audience)", "C / B" },
            new[] { "Card up / down", "= / - or scroll" }, new[] { "Stop the show", "Backspace" },
            new[] { "Replay: next clip / skip", "Enter / P" },
            new[] { "Night and town" },
            new[] { "Sleep at night", "Z" }, new[] { "Pay wages (host)", "J" }, new[] { "Pay bail (jailed)", "K" },
            new[] { "Build and decorate the lot", "0" }, new[] { "Turn a piece / take it down", "Scroll or , . / Delete" },
            new[] { "Menus" },
            new[] { "Pause menu", "Esc" }, new[] { "Fullscreen", "Alt + Enter" },
        };

        readonly SessionService m_Session;
        Page m_Page;
        Vector2 m_Scroll;
        List<string> m_Addresses;
        string m_Copied;
        GUIStyle m_BigButton;
        GUIStyle m_BigButtonSelected;
        GUIStyle m_Key;

        public PauseMenu(SessionService session)
        {
            m_Session = session;
        }

        /// <summary>Forget the open page, so the menu always opens on the buttons alone.</summary>
        public void Reset()
        {
            m_Page = Page.None;
            m_Addresses = null;
            m_Copied = null;
        }

        /// <summary>Draws the menu. Call inside OnGUI after <see cref="UiTheme.Apply"/> and <see cref="UiTheme.BeginScaled"/>.</summary>
        public void Draw(float width, float height)
        {
            EnsureStyles();
            MenuBackdrop.Draw(width, height, 0.3f);

            var top = Mathf.Max(24f, height * 0.1f);
            var y = MenuBackdrop.DrawLogo(k_ColumnX, top, Mathf.Min(720f, width - k_ColumnX - 16f), "Paused. The show goes on for the others.");
            y += 22f;

            if (Button(ref y, "Resume", false))
            {
                UiMenus.RelockCursor();
            }

            if (Button(ref y, "Controls", m_Page == Page.Controls))
            {
                Toggle(Page.Controls);
            }

            if (Button(ref y, "Settings", m_Page == Page.Settings))
            {
                Toggle(Page.Settings);
                if (m_Page != Page.Settings)
                {
                    GameSettings.Save();
                }
            }

            if (Button(ref y, "Invite friends", m_Page == Page.Invite))
            {
                Toggle(Page.Invite);
            }

            var host = m_Session.State == SessionState.Hosting;
            if (Button(ref y, host ? "Main menu (ends the game)" : "Leave to main menu", m_Page == Page.ConfirmMenu))
            {
                if (host)
                {
                    Toggle(Page.ConfirmMenu);
                }
                else
                {
                    m_Session.Leave();
                }
            }

            if (!Application.isEditor && Button(ref y, "Quit game", m_Page == Page.ConfirmQuit))
            {
                if (host)
                {
                    Toggle(Page.ConfirmQuit);
                }
                else
                {
                    Application.Quit();
                }
            }

            GUI.Label(new Rect(k_ColumnX, height - 40f, 700f, 20f), $"{m_Session.StatusMessage}", UiTheme.Hint);

            if (m_Page != Page.None)
            {
                var cardX = k_ColumnX + k_ButtonWidth + 40f;
                var cardTop = top + 120f;
                if (cardX + k_CardWidth > width - 16f)
                {
                    cardX = Mathf.Max(16f, width - k_CardWidth - 16f);
                }

                DrawCard(new Rect(cardX, cardTop, k_CardWidth, Mathf.Min(height - cardTop - 48f, m_Page == Page.Controls || m_Page == Page.Settings ? 520f : 250f)));
            }
        }

        void Toggle(Page page)
        {
            m_Page = m_Page == page ? Page.None : page;
            m_Scroll = Vector2.zero;
            m_Copied = null;
            if (m_Page == Page.Invite)
            {
                m_Addresses = LocalAddresses();
            }
        }

        bool Button(ref float y, string text, bool selected)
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
                case Page.Controls:
                    DrawControls();
                    break;
                case Page.Settings:
                    GUILayout.Label("Settings", UiTheme.Heading);
                    m_Scroll = GUILayout.BeginScrollView(m_Scroll);
                    ConnectionMenu.DrawPrankSetting();
                    GameSettings.DrawControls();
                    GUILayout.EndScrollView();
                    break;
                case Page.Invite:
                    DrawInvite();
                    break;
                case Page.ConfirmMenu:
                    DrawConfirm("Back to the main menu?", "You are the host, so this ends the game for everyone.", "Yes, end it", () => m_Session.Leave());
                    break;
                case Page.ConfirmQuit:
                    DrawConfirm("Quit the game?", "You are the host, so this ends the game for everyone.", "Yes, quit", Application.Quit);
                    break;
            }

            GUILayout.EndArea();
        }

        void DrawControls()
        {
            GUILayout.Label("Controls", UiTheme.Heading);
            m_Scroll = GUILayout.BeginScrollView(m_Scroll);
            foreach (var row in s_Controls)
            {
                if (row.Length == 1)
                {
                    GUILayout.Space(6f);
                    GUILayout.Label(row[0], UiTheme.Heading);
                    continue;
                }

                GUILayout.BeginHorizontal();
                GUILayout.Label(row[0], UiTheme.Body, GUILayout.Width(190f));
                GUILayout.Label(row[1], m_Key);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);
            GUILayout.Label("Gamepads: left stick moves, right stick looks, start pauses.", UiTheme.Hint);
            GUILayout.EndScrollView();
        }

        void DrawInvite()
        {
            GUILayout.Label("Invite friends", UiTheme.Heading);
            if (m_Session.State != SessionState.Hosting)
            {
                GUILayout.Label("Only the host can invite. Ask the host for their address.", UiTheme.Small);
                return;
            }

            int port = m_Session.ConnectionMethod is DirectIpConnection direct ? direct.Endpoint.Port : NetworkDefaults.Port;
            GUILayout.Label("Friends choose Join Game and type one of these addresses:", UiTheme.Small);
            GUILayout.Space(6f);
            if (m_Addresses == null || m_Addresses.Count == 0)
            {
                GUILayout.Label($"No network address found. Same PC: 127.0.0.1:{port}", UiTheme.Body);
            }
            else
            {
                foreach (var address in m_Addresses)
                {
                    var text = $"{address}:{port}";
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(text, m_Key, GUILayout.Width(210f));
                    if (UiTheme.Button(m_Copied == text ? "Copied" : "Copy", GUILayout.Width(90f)))
                    {
                        GUIUtility.systemCopyBuffer = text;
                        m_Copied = text;
                    }

                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(8f);
            GUILayout.Label($"Same Wi-Fi or Tailscale: use the first kind. Over the internet the host opens UDP port {port} on the router.", UiTheme.Hint);
            GUILayout.Label($"{FirstPersonPlayerCount()}/{m_Session.MaxPlayers} players are in.", UiTheme.Small);
        }

        void DrawConfirm(string title, string body, string yes, System.Action onYes)
        {
            GUILayout.Label(title, UiTheme.Heading);
            GUILayout.Label(body, UiTheme.Small);
            GUILayout.Space(12f);
            if (UiTheme.Button(yes, GUILayout.Height(40f)))
            {
                onYes();
            }

            if (UiTheme.Button("Never mind", GUILayout.Height(34f)))
            {
                m_Page = Page.None;
            }
        }

        static int FirstPersonPlayerCount() => CircusGame.Player.FirstPersonPlayer.Players.Count;

        // Local IPv4 addresses worth sharing: LAN and Tailscale first, no loopback or link-local.
        static List<string> LocalAddresses()
        {
            var list = new List<string>();
            try
            {
                foreach (var address in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                {
                    if (address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(address))
                    {
                        continue;
                    }

                    var text = address.ToString();
                    if (!text.StartsWith("169.254.") && !list.Contains(text))
                    {
                        list.Add(text);
                    }
                }
            }
            catch (SocketException)
            {
                // No resolver: the page falls back to the same-PC address.
            }

            return list;
        }

        void EnsureStyles()
        {
            m_Key ??= new GUIStyle(UiTheme.Body) { fontStyle = FontStyle.Bold, normal = { textColor = UiTheme.PrintYellow } };
            if (m_BigButton == null)
            {
                m_BigButton = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 21,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(22, 12, 4, 4),
                };
                m_BigButton.font = UiTheme.Heading.font;
                m_BigButtonSelected = new GUIStyle(m_BigButton);
                m_BigButtonSelected.normal = new GUIStyleState { background = m_BigButton.hover.background, textColor = UiTheme.PrintYellow };
            }
        }
    }
}
