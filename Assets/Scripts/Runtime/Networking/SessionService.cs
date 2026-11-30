using System;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Networking
{
    public enum SessionState
    {
        /// <summary>Not in a game. The main menu is showing.</summary>
        Offline,
        /// <summary>This machine is the host (server + player).</summary>
        Hosting,
        /// <summary>Trying to reach a host.</summary>
        Connecting,
        /// <summary>Joined someone else's game.</summary>
        Connected,
    }

    /// <summary>
    /// Starts, joins and leaves co-op sessions. This is the only place that talks to <see cref="NetworkManager"/>
    /// about connections, so the menu (and later a Steam lobby UI) only needs this class and an
    /// <see cref="IConnectionMethod"/>.
    /// </summary>
    public sealed class SessionService : IDisposable
    {
        readonly NetworkManager m_NetworkManager;
        readonly PlayerSlots m_Slots;
        readonly Vector3 m_SpawnCenter;
        readonly Action<NetworkManager.ConnectionApprovalRequest, NetworkManager.ConnectionApprovalResponse> m_ApprovalCallback;

        /// <summary>The running session, if any. Used by players on the server to look up their slot.</summary>
        public static SessionService Current { get; private set; }

        public SessionState State { get; private set; } = SessionState.Offline;

        /// <summary>Last status or error message for the player (Danish).</summary>
        public string StatusMessage { get; private set; } = string.Empty;

        public IConnectionMethod ConnectionMethod { get; private set; }

        public int MaxPlayers => m_Slots.Capacity;

        /// <summary>Raised whenever <see cref="State"/>, <see cref="StatusMessage"/> or the player list changes.</summary>
        public event Action Changed;

        public SessionService(NetworkManager networkManager, int maxPlayers, Vector3 spawnCenter)
        {
            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_Slots = new PlayerSlots(maxPlayers);
            m_SpawnCenter = spawnCenter;

            m_NetworkManager.NetworkConfig.ConnectionApproval = true;
            m_ApprovalCallback = ApproveConnection;
            m_NetworkManager.ConnectionApprovalCallback = m_ApprovalCallback;
            m_NetworkManager.OnClientConnectedCallback += OnClientConnected;
            m_NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            m_NetworkManager.OnTransportFailure += OnTransportFailure;

            Current = this;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public bool TryGetSlot(ulong clientId, out int slot) => m_Slots.TryGetSlot(clientId, out slot);

        public bool Host(IConnectionMethod method)
        {
            if (!CanStart(method))
            {
                return false;
            }

            m_Slots.Clear();
            ConnectionMethod = method;
            method.PrepareHost(m_NetworkManager);

            // Switch to Hosting before StartHost: StartHost spawns the host's own player and raises
            // OnClientConnectedCallback (and so Changed) synchronously. If State were still Offline then, listeners
            // that react to "back at the menu" (GameBootstrap moving the camera to the overview spot) would pull the
            // camera off the host's freshly spawned player, leaving the host with a bird's-eye view and no player.
            SetState(SessionState.Hosting, $"Du er vært ({method.Description}).");

            if (!m_NetworkManager.StartHost())
            {
                m_Slots.Clear();
                SetState(SessionState.Offline, $"Kunne ikke starte spillet på port {DescribePort(method)}. Kører spillet allerede, eller bruger et andet program porten?");
                return false;
            }

            return true;
        }

        public bool Join(IConnectionMethod method)
        {
            if (!CanStart(method))
            {
                return false;
            }

            m_Slots.Clear();
            ConnectionMethod = method;
            method.PrepareClient(m_NetworkManager);

            if (!m_NetworkManager.StartClient())
            {
                SetState(SessionState.Offline, $"Kunne ikke forbinde til {method.Description}.");
                return false;
            }

            SetState(SessionState.Connecting, $"Forbinder til {method.Description} ...");
            return true;
        }

        /// <summary>Leaves the game. As host this ends the session for everyone.</summary>
        public void Leave()
        {
            if (State == SessionState.Offline)
            {
                return;
            }

            var message = State == SessionState.Connecting ? "Forbindelsen blev annulleret." : "Du forlod spillet.";

            // Go offline first, so the disconnect callbacks fired by Shutdown() don't overwrite the message.
            SetState(SessionState.Offline, message);
            m_Slots.Clear();
            m_NetworkManager.Shutdown();
        }

        public void Dispose()
        {
            if (m_NetworkManager != null)
            {
                if (m_NetworkManager.ConnectionApprovalCallback == m_ApprovalCallback)
                {
                    m_NetworkManager.ConnectionApprovalCallback = null;
                }

                m_NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                m_NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                m_NetworkManager.OnTransportFailure -= OnTransportFailure;
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        bool CanStart(IConnectionMethod method)
        {
            if (method == null)
            {
                throw new ArgumentNullException(nameof(method));
            }

            if (State != SessionState.Offline)
            {
                return false;
            }

            if (m_NetworkManager.IsListening || m_NetworkManager.ShutdownInProgress)
            {
                SetState(SessionState.Offline, "Netværket lukker stadig ned. Prøv igen om et øjeblik.");
                return false;
            }

            return true;
        }

        // Runs on the server/host for every client, including the host itself.
        void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            if (!m_Slots.TryAssign(request.ClientNetworkId, out var slot))
            {
                response.Approved = false;
                response.Reason = $"Spillet er fuldt ({MaxPlayers}/{MaxPlayers} spillere).";
                return;
            }

            response.Approved = true;
            response.CreatePlayerObject = true;
            response.Position = SpawnPoints.GetPosition(slot, MaxPlayers, m_SpawnCenter);
            response.Rotation = SpawnPoints.GetRotation(slot, MaxPlayers);
            response.Pending = false;
        }

        void OnClientConnected(ulong clientId)
        {
            if (!m_NetworkManager.IsServer && clientId == m_NetworkManager.LocalClientId)
            {
                SetState(SessionState.Connected, $"Forbundet til {ConnectionMethod?.Description}.");
                return;
            }

            Changed?.Invoke();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (State == SessionState.Offline)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                // Another player left. The host's own disconnect only happens on shutdown, handled in Leave().
                m_Slots.Release(clientId);
                Changed?.Invoke();
                return;
            }

            // As a client we only get this for our own connection: the host left, kicked us or never answered.
            var message = State == SessionState.Connecting
                ? $"Kunne ikke forbinde til {ConnectionMethod?.Description}. Tjek IP-adressen, og at værten er startet."
                : "Forbindelsen til værten blev afbrudt.";

            var reason = m_NetworkManager.DisconnectReason;
            if (!string.IsNullOrEmpty(reason))
            {
                message += " " + reason;
            }

            SetState(SessionState.Offline, message);
        }

        void OnTransportFailure()
        {
            if (State == SessionState.Offline)
            {
                return;
            }

            m_Slots.Clear();
            SetState(SessionState.Offline, "Netværksfejl: forbindelsen gik tabt.");
        }

        void SetState(SessionState state, string message)
        {
            State = state;
            StatusMessage = message ?? string.Empty;
            Changed?.Invoke();
        }

        static string DescribePort(IConnectionMethod method)
        {
            return method is DirectIpConnection direct ? direct.Endpoint.Port.ToString() : method.Description;
        }
    }
}
