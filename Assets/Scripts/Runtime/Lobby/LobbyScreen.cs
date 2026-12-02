using System.Collections.Generic;
using CircusGame.Networking;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Lobby
{
    /// <summary>
    /// The lobby screen (CH-2), drawn over the live game on the same poster backdrop as the main menu while
    /// <see cref="LobbyNetwork.InLobby"/>: the crew's four seats with Ready marks, the address friends type to join (with
    /// a Copy button), the host's prank setting, and Ready / Play / Leave. It steps aside while the wardrobe is open, so
    /// players can change their look before the game starts.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyScreen : MonoBehaviour
    {
        const float k_CardWidth = 400f;
        const int k_Seats = NetworkDefaults.MaxPlayers;

        readonly Dictionary<ulong, string> m_Names = new Dictionary<ulong, string>();
        string m_InviteLine;
        string m_OtherAddresses;
        float m_CopiedUntil;
        float m_StartPressedAt = -1f;
        float m_ShownAt = -10f;
        float m_LastDrawAt = -10f;
        readonly Dictionary<ulong, float> m_ReadySince = new Dictionary<ulong, float>();

        const float k_StampSeconds = 0.55f;

        static readonly Color[] k_SeatColors =
        {
            new Color(0.89f, 0.24f, 0.16f), new Color(0.95f, 0.76f, 0.31f), new Color(0.35f, 0.58f, 0.78f), new Color(0.50f, 0.72f, 0.42f),
        };
        GUIStyle m_SeatName;
        GUIStyle m_Tag;
        GUIStyle m_BigButton;
        GUIStyle m_InviteStyle;

        void OnGUI()
        {
            var lobby = LobbyNetwork.Current;
            if (lobby == null || !lobby.InLobby || WardrobeMenu.AnyOpen)
            {
                if (lobby == null || !lobby.InLobby)
                {
                    m_InviteLine = null;
                    m_OtherAddresses = null;
                }

                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            EnsureStyles();
            GUI.depth = -20;

            var width = UiTheme.Width;
            var height = UiTheme.Height;
            MenuBackdrop.Draw(width, height, 0.6f);

            const float left = 64f;
            var top = Mathf.Max(24f, height * 0.08f);
            var y = MenuBackdrop.DrawLogo(left, top, Mathf.Min(720f, width - left - 16f), MainMenuTexts.ChapterLine);
            y += 20f;

            // Two cards side by side, or stacked when the window is narrow.
            var crew = new Rect(left, y, k_CardWidth, 250f);
            var invite = new Rect(crew.xMax + 24f, y, k_CardWidth, 250f);
            if (invite.xMax > width - 16f)
            {
                invite = new Rect(left, crew.yMax + 12f, k_CardWidth, 170f);
            }

            DrawCrew(lobby, crew);
            DrawInvite(lobby, invite);

            var buttonsY = Mathf.Min(Mathf.Max(crew.yMax, invite.yMax) + 24f, height - 70f);
            DrawButtons(lobby, new Rect(left, buttonsY, width - left - 16f, 46f));
            DrawStartStamp(lobby, width, height);

            // POL-11/38: the lobby comes up out of black, not with a hard cut from the menu.
            if (Time.unscaledTime - m_LastDrawAt > 0.5f)
            {
                m_ShownAt = Time.unscaledTime;
            }

            m_LastDrawAt = Time.unscaledTime;
            var fade = 1f - Mathf.Clamp01((Time.unscaledTime - m_ShownAt) / 0.5f);
            if (fade > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        /// <summary>
        /// POL-14: Play does not cut straight to the game. A red "LET'S GO" stamp slams in while the screen fades to black,
        /// then the host starts the game (the arrival opens on black with the engine running).
        /// </summary>
        void DrawStartStamp(LobbyNetwork lobby, float width, float height)
        {
            if (m_StartPressedAt < 0f)
            {
                return;
            }

            var t = Mathf.Clamp01((Time.unscaledTime - m_StartPressedAt) / k_StampSeconds);
            var slam = Mathf.Clamp01(t / 0.35f);
            var scale = Mathf.Lerp(2.2f, 1f, 1f - (1f - slam) * (1f - slam));
            GUI.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.3f) / 0.7f)));
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);

            var previous = LoadingPosterArt.PushTransform(new Vector2(width * 0.5f, height * 0.5f), -6f, scale);
            GUI.color = new Color(UiTheme.PosterRed.r, UiTheme.PosterRed.g, UiTheme.PosterRed.b, slam);
            var box = new Rect(width * 0.5f - 190f, height * 0.5f - 44f, 380f, 88f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = new Color(UiTheme.Paper.r, UiTheme.Paper.g, UiTheme.Paper.b, slam);
            GUI.Label(box, "LET'S GO!", UiTheme.Logo);
            GUI.matrix = previous;
            GUI.color = Color.white;

            if (t >= 1f)
            {
                m_StartPressedAt = -1f;
                lobby.StartGame();
            }
        }

        void DrawCrew(LobbyNetwork lobby, Rect area)
        {
            UiTheme.Panel(area);
            var roster = lobby.Roster;
            var others = Mathf.Max(0, roster.Players.Count - 1);
            GUI.Label(new Rect(area.x + 18f, area.y + 12f, area.width - 36f, 26f), MainMenuTexts.Players, UiTheme.Heading);
            GUI.Label(new Rect(area.x + 18f, area.y + 12f, area.width - 36f, 26f),
                others > 0 ? MainMenuTexts.ReadyCount(CountReadyOthers(roster), others) : string.Empty, RightHint);

            RefreshNames();
            var rowY = area.y + 48f;
            for (var seat = 0; seat < k_Seats; seat++)
            {
                var row = new Rect(area.x + 14f, rowY, area.width - 28f, 42f);
                rowY += 46f;
                var previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, seat % 2 == 0 ? 0.06f : 0.03f);
                GUI.DrawTexture(row, Texture2D.whiteTexture);
                GUI.color = previous;

                if (seat >= roster.Players.Count)
                {
                    GUI.Label(new Rect(row.x + 14f, row.y, row.width, row.height), MainMenuTexts.EmptySeat, UiTheme.Hint);
                    continue;
                }

                var id = roster.Players[seat];
                var name = m_Names.TryGetValue(id, out var known) ? known : MainMenuTexts.PlayerName(seat);
                if (id == lobby.LocalClientId)
                {
                    name += "  (you)";
                }

                // Portrait badge in the seat's colour with the player's initial.
                var badge = new Rect(row.x + 8f, row.y + 3f, 36f, 36f);
                GUI.color = k_SeatColors[seat % k_SeatColors.Length];
                GUI.DrawTexture(badge, UiTheme.SoftDot);
                GUI.color = Color.white;
                GUI.Label(badge, string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant(), UiTheme.Center);
                GUI.Label(new Rect(row.x + 54f, row.y, row.width - 170f, row.height), name, m_SeatName);

                string tag;
                Color tagColor;
                if (id == NetworkManagerServerId)
                {
                    tag = MainMenuTexts.HostTag;
                    tagColor = UiTheme.PrintYellow;
                }
                else if (roster.IsReady(id))
                {
                    tag = MainMenuTexts.ReadyTag;
                    tagColor = UiTheme.CleanMoney;
                }
                else
                {
                    tag = MainMenuTexts.NotReadyTag;
                    tagColor = new Color(0.8f, 0.75f, 0.65f, 0.7f);
                }

                // READY slams in as a rubber stamp the moment it flips on (POL-12).
                var isReady = roster.IsReady(id) && id != NetworkManagerServerId;
                if (isReady && !m_ReadySince.ContainsKey(id))
                {
                    m_ReadySince[id] = Time.unscaledTime;
                    UiTheme.PlayConfirm();
                }
                else if (!isReady)
                {
                    m_ReadySince.Remove(id);
                }

                var stamp = new Rect(row.xMax - 116f, row.y + 6f, 106f, row.height - 12f);
                var pop = 1f;
                var angle = 0f;
                if (isReady && m_ReadySince.TryGetValue(id, out var since))
                {
                    var age = Mathf.Clamp01((Time.unscaledTime - since) / 0.25f);
                    pop = Mathf.Lerp(2f, 1f, 1f - (1f - age) * (1f - age));
                    angle = -5f;
                }

                var matrix = LoadingPosterArt.PushTransform(stamp.center, angle, pop);
                if (isReady)
                {
                    GUI.color = new Color(tagColor.r, tagColor.g, tagColor.b, 0.22f);
                    GUI.DrawTexture(stamp, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }

                m_Tag.normal.textColor = tagColor;
                GUI.Label(stamp, tag, m_Tag);
                GUI.matrix = matrix;
            }
        }

        void DrawInvite(LobbyNetwork lobby, Rect area)
        {
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 18f, area.y + 12f, area.width - 36f, area.height - 24f));
            GUILayout.Label(MainMenuTexts.InviteTitle, UiTheme.Heading);
            GUILayout.Label(MainMenuTexts.InviteBody, UiTheme.Small);
            GUILayout.Space(4f);

            m_InviteLine ??= BuildInviteLine();
            GUILayout.BeginHorizontal();
            GUILayout.Label(m_InviteLine, m_InviteStyle ??= new GUIStyle(m_SeatName) { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = UiTheme.PrintYellow } });
            var copied = Time.unscaledTime < m_CopiedUntil;
            if (UiTheme.Button(copied ? MainMenuTexts.Copied : MainMenuTexts.Copy, GUILayout.Width(80f)))
            {
                GUIUtility.systemCopyBuffer = m_InviteLine;
                m_CopiedUntil = Time.unscaledTime + 1.5f;
            }

            GUILayout.EndHorizontal();
            m_OtherAddresses ??= BuildOtherAddresses();
            if (m_OtherAddresses.Length > 0)
            {
                GUILayout.Label(m_OtherAddresses, UiTheme.Hint);
            }

            GUILayout.Space(10f);
            ConnectionMenu.DrawPrankSetting();
            GUILayout.FlexibleSpace();
            GUILayout.Label(MainMenuTexts.Wardrobe, UiTheme.Hint);
            GUILayout.EndArea();
        }

        void DrawButtons(LobbyNetwork lobby, Rect row)
        {
            var x = row.x;
            if (lobby.IsHost)
            {
                var everyone = lobby.Roster.EveryoneReady(NetworkManagerServerId);
                var label = everyone ? MainMenuTexts.Play : MainMenuTexts.PlayWaiting;
                var width = everyone ? 220f : 330f;
                if (GUI.Button(new Rect(x, row.y, width, row.height), label, m_BigButton))
                {
                    if (m_StartPressedAt < 0f)
                    {
                        UiTheme.PlayConfirm();
                        m_StartPressedAt = Time.unscaledTime;
                    }
                }

                x += width + 12f;
            }
            else
            {
                var ready = lobby.Roster.IsReady(lobby.LocalClientId);
                if (GUI.Button(new Rect(x, row.y, 220f, row.height), ready ? MainMenuTexts.NotReady : MainMenuTexts.Ready, m_BigButton))
                {
                    UiTheme.PlayClick();
                    lobby.SetLocalReady(!ready);
                }

                x += 232f;
                GUI.Label(new Rect(x, row.y, 320f, row.height), MainMenuTexts.WaitingForHost, UiTheme.Hint);
                x += 330f;
            }

            var session = SessionService.Current;
            if (session != null && UiTheme.Button(new Rect(x, row.y + 6f, 150f, row.height - 12f), lobby.IsHost ? MainMenuTexts.StopHosting : MainMenuTexts.Leave))
            {
                session.Leave();
            }
        }

        static ulong NetworkManagerServerId => Unity.Netcode.NetworkManager.ServerClientId;

        static int CountReadyOthers(LobbyRoster roster)
        {
            var count = 0;
            foreach (var id in roster.Players)
            {
                if (id != NetworkManagerServerId && roster.IsReady(id))
                {
                    count++;
                }
            }

            return count;
        }

        void RefreshNames()
        {
            m_Names.Clear();
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && player.Slot >= 0)
                {
                    m_Names[player.OwnerClientId] = player.DisplayName;
                }
            }
        }

        static string BuildInviteLine()
        {
            var session = SessionService.Current;
            var port = session != null && session.ConnectionMethod is DirectIpConnection direct ? direct.Endpoint.Port : NetworkDefaults.Port;
            var addresses = LocalAddresses.Find();
            var host = addresses.Count > 0 ? addresses[0] : MainMenuTexts.Unknown;
            return port == NetworkDefaults.Port ? host : $"{host}:{port}";
        }

        /// <summary>Other addresses of this machine (Tailscale, a second network card), in case the first one is wrong.</summary>
        static string BuildOtherAddresses()
        {
            var addresses = LocalAddresses.Find();
            return addresses.Count > 1 ? "Also: " + string.Join(", ", addresses.GetRange(1, addresses.Count - 1)) : string.Empty;
        }

        GUIStyle m_RightHint;

        GUIStyle RightHint => m_RightHint ??= new GUIStyle(UiTheme.Hint) { alignment = TextAnchor.MiddleRight };

        void EnsureStyles()
        {
            m_SeatName ??= new GUIStyle(UiTheme.Body) { fontSize = 17, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            m_Tag ??= new GUIStyle(UiTheme.Hint) { fontSize = 13, alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
            m_BigButton ??= new GUIStyle(GUI.skin.button) { fontSize = 22, font = UiTheme.Heading.font };
        }
    }
}
