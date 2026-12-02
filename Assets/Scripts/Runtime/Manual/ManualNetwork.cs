using System;
using CircusGame.Bootstrap;
using CircusGame.Lobby;
using CircusGame.Player;
using CircusGame.Vehicles;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Manual
{
    /// <summary>
    /// Viorel's manual (LOT-2) over the network: one crew flag, "the book has been found in the glovebox". A new game
    /// from the lobby (not <c>-skipintro</c>) starts without it; the first player to open the glovebox (from the
    /// passenger seat or at the cab's passenger door) finds it, and from then on everyone has it in their inventory and
    /// can open it with M. Sessions that skip the lobby start with the book. The host decides and syncs the flag as a
    /// named message; reading the book is local. <see cref="ManualInstaller"/> adds it after the scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ManualNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Manual.State";
        const string k_FoundMessage = "CircusGame.Manual.Found";

        static readonly Vector3 k_PassengerDoorLocal = new Vector3(1.6f, 0.9f, 2.9f);

        NetworkManager m_NetworkManager;
        LobbyNetwork m_Lobby;
        bool m_ServerHandler;
        bool m_ClientHandler;

        public static ManualNetwork Current { get; private set; }

        /// <summary>True when the crew has found the book (every machine's copy).</summary>
        public bool HasBook { get; private set; } = true;

        public bool IsOnline => m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>Raised on every machine when the book is found.</summary>
        public event Action Found;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() => Current = this;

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
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                Unregister();
            }

            if (m_Lobby != null)
            {
                m_Lobby.Started -= OnLobbyStarted;
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            // The lobby comes from another installer, in no fixed order, so hook up lazily.
            var lobby = LobbyNetwork.Current;
            if (lobby == m_Lobby)
            {
                return;
            }

            if (m_Lobby != null)
            {
                m_Lobby.Started -= OnLobbyStarted;
            }

            m_Lobby = lobby;
            if (m_Lobby != null)
            {
                m_Lobby.Started += OnLobbyStarted;
            }
        }

        /// <summary>True when the local player can reach the glovebox now: in the passenger seat, or standing at the cab's passenger door.</summary>
        public static bool CanReachGlovebox(FirstPersonPlayer player)
        {
            var truck = TruckController.Current;
            if (player == null || truck == null)
            {
                return false;
            }

            var seat = truck.SeatOf(player.OwnerClientId);
            if (seat >= 0)
            {
                return seat == ManualTuning.GloveboxSeat;
            }

            var door = truck.transform.TransformPoint(k_PassengerDoorLocal);
            var flat = player.transform.position - door;
            flat.y = 0f;
            return flat.magnitude <= ManualTuning.DoorReach;
        }

        /// <summary>Tells the host the local player opened the glovebox. Works on the host too.</summary>
        public void ReportGloveboxOpened()
        {
            if (!IsOnline || HasBook)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                ServerFound(m_NetworkManager.LocalClientId);
                return;
            }

            var writer = new FastBufferWriter(1, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)1);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_FoundMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnLobbyStarted()
        {
            if (!m_NetworkManager.IsServer || LaunchOptions.Parse(Environment.GetCommandLineArgs()).SkipIntro)
            {
                return;
            }

            HasBook = false;
            Broadcast();
        }

        void ServerFound(ulong clientId)
        {
            if (HasBook || !CanReachGlovebox(FirstPersonPlayer.ForClient(clientId)))
            {
                return;
            }

            HasBook = true;
            Broadcast();
            Found?.Invoke();
        }

        void OnServerStarted()
        {
            HasBook = true;
            if (!m_ServerHandler && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_FoundMessage, (sender, reader) => ServerFound(sender));
                m_ServerHandler = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            HasBook = true;
            if (!m_ClientHandler && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandler = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendTo(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            Unregister();
            HasBook = true;
        }

        void Unregister()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandler)
            {
                m_ServerHandler = false;
                messaging?.UnregisterNamedMessageHandler(k_FoundMessage);
            }

            if (m_ClientHandler)
            {
                m_ClientHandler = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }

        void Broadcast()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendTo(clientId);
                }
            }
        }

        void SendTo(ulong clientId)
        {
            var writer = new FastBufferWriter(sizeof(bool), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(HasBook);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out bool hasBook);
            var found = hasBook && !HasBook;
            HasBook = hasBook;
            if (found)
            {
                Found?.Invoke();
            }
        }
    }
}
