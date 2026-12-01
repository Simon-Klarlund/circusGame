using System;
using System.Collections.Generic;
using CircusGame.Bootstrap;
using CircusGame.DayNight;
using CircusGame.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Lobby
{
    /// <summary>
    /// The pre-game lobby (CH-2). A new session opens in the lobby: friends join, press Ready and change their look,
    /// and the host presses Play. Only the server has the authoritative <see cref="LobbyRoster"/>; it sends the whole
    /// state to every client as a named message, and clients only send "ready" or "not ready". When the host presses
    /// Play, the day clock restarts at the morning of day 1, so time spent in the lobby is not lost.
    /// A session started from the command line (<c>-host</c>) skips the lobby, so quick two-build tests stay quick.
    /// Like the other systems it needs no NetworkObject; <see cref="LobbyInstaller"/> adds it after the scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Lobby.State";
        const string k_ReadyMessage = "CircusGame.Lobby.Ready";

        readonly LobbyRoster m_Roster = new LobbyRoster();
        readonly List<ulong> m_ReadyScratch = new List<ulong>();
        readonly List<ulong> m_PlayersScratch = new List<ulong>();

        NetworkManager m_NetworkManager;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;
        bool m_HasState;

        /// <summary>The lobby in the running scene, for the lobby screen.</summary>
        public static LobbyNetwork Current { get; private set; }

        /// <summary>The lobby state. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public LobbyRoster Roster => m_Roster;

        /// <summary>True on the host.</summary>
        public bool IsHost => m_NetworkManager != null && m_NetworkManager.IsListening && m_NetworkManager.IsServer;

        /// <summary>This machine's client id, or ulong.MaxValue when offline.</summary>
        public ulong LocalClientId => m_NetworkManager != null && m_NetworkManager.IsListening ? m_NetworkManager.LocalClientId : ulong.MaxValue;

        /// <summary>
        /// True while this machine is in a session that has not started yet: the lobby screen covers the game.
        /// False offline, after Play, and on a client until the host's first state message arrives.
        /// </summary>
        public bool InLobby => m_NetworkManager != null && m_NetworkManager.IsListening && m_HasState && !m_Roster.Started;

        /// <summary>Raised on every machine when the host presses Play.</summary>
        public event Action Started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the lobby to the session's network manager. Call once, right after adding the component.</summary>
        public void Initialize(NetworkManager networkManager)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnClientConnectedCallback += OnClientConnected;
            m_NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                m_NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandlers();
            }

            UiMenus.LobbyOpen = false;
            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            // The lobby owns the mouse while it is up; the first frame after Play hands it back to the game.
            var inLobby = InLobby;
            if (inLobby != UiMenus.LobbyOpen)
            {
                UiMenus.LobbyOpen = inLobby;
                if (inLobby)
                {
                    UiMenus.FreeCursor();
                }
                else
                {
                    UiMenus.RelockCursor();
                }
            }
            else if (inLobby && Cursor.lockState == CursorLockMode.Locked)
            {
                // The player's own spawn locks the mouse; the lobby needs it free.
                UiMenus.FreeCursor();
            }
        }

        /// <summary>Tells the host this player is (not) ready. Works on the host too.</summary>
        public void SetLocalReady(bool ready)
        {
            if (!InLobby)
            {
                return;
            }

            if (IsHost)
            {
                if (m_Roster.SetReady(m_NetworkManager.LocalClientId, ready))
                {
                    BroadcastState();
                }

                return;
            }

            var writer = new FastBufferWriter(sizeof(bool), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(ready);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ReadyMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Host only: closes the lobby and starts the game for everyone.</summary>
        public bool StartGame()
        {
            if (!IsHost || !m_Roster.TryStart(m_NetworkManager.LocalClientId, NetworkManager.ServerClientId))
            {
                return false;
            }

            DayNightCycle.Current?.RestartDayOne();
            BroadcastState();
            OnStartedLocally();
            return true;
        }

        void OnStartedLocally()
        {
            LoadingScreen.Flash(0.35f);
            Started?.Invoke();
        }

        void OnServerStarted()
        {
            m_Roster.Reset();
            m_Roster.Add(NetworkManager.ServerClientId);
            m_HasState = true;

            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_ReadyMessage, ReceiveReady);
                m_ServerHandlerRegistered = true;
            }

            // Quick tests started with -host go straight into the game, like before the lobby existed.
            if (LaunchOptions.Parse(Environment.GetCommandLineArgs()).Host)
            {
                m_Roster.TryStart(NetworkManager.ServerClientId, NetworkManager.ServerClientId);
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to say whether the game already started.
            m_Roster.Reset();
            m_HasState = false;
            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (!m_NetworkManager.IsServer || clientId == NetworkManager.ServerClientId)
            {
                return;
            }

            // Late joiners after Play are added too, so the list is right if anyone looks; they skip the lobby screen.
            m_Roster.Add(clientId);
            BroadcastState();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_NetworkManager != null && m_NetworkManager.IsServer && m_Roster.Remove(clientId))
            {
                BroadcastState();
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Roster.Reset();
            m_HasState = false;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_ReadyMessage);
            }

            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }

        void ReceiveReady(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out bool ready);
            if (m_Roster.SetReady(senderClientId, ready))
            {
                BroadcastState();
            }
        }

        void BroadcastState()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendStateTo(clientId);
                }
            }
        }

        void SendStateTo(ulong clientId)
        {
            var players = m_Roster.Players;
            var writer = new FastBufferWriter(sizeof(bool) + sizeof(int) + players.Count * (sizeof(ulong) + sizeof(bool)), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Roster.Started);
                writer.WriteValueSafe(players.Count);
                foreach (var id in players)
                {
                    writer.WriteValueSafe(id);
                    writer.WriteValueSafe(m_Roster.IsReady(id));
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out bool started);
            reader.ReadValueSafe(out int count);
            count = Mathf.Clamp(count, 0, 16);
            m_PlayersScratch.Clear();
            m_ReadyScratch.Clear();
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out ulong id);
                reader.ReadValueSafe(out bool ready);
                m_PlayersScratch.Add(id);
                if (ready)
                {
                    m_ReadyScratch.Add(id);
                }
            }

            // A client that joins after Play never sees the lobby, so only a real change from open to started flashes.
            var wasOpen = m_HasState && !m_Roster.Started;
            m_Roster.SetState(started, m_PlayersScratch, m_ReadyScratch);
            m_HasState = true;
            if (wasOpen && started)
            {
                OnStartedLocally();
            }
        }
    }
}
