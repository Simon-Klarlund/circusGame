using System.Collections.Generic;
using CircusGame.Bootstrap;
using CircusGame.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Player
{
    /// <summary>
    /// Shares the names players pick on first launch (ST-6). Each player sends their <see cref="PlayerProfile.Name"/> to the
    /// host, which cleans it with <see cref="PlayerNameRules"/> and tells everyone (and later joiners). Players with no
    /// name keep "Player N". Named messages, like the character looks, so the player prefab is unchanged.
    /// <see cref="FirstPersonPlayer.DisplayName"/> reads <see cref="TryGetName"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerNameNetwork : MonoBehaviour
    {
        const string k_SubmitMessage = "CircusGame.Player.NameSubmit";
        const string k_NameMessage = "CircusGame.Player.Name";
        const int k_MessageBytes = 16 + PlayerNameRules.MaxLength * 4;

        static readonly Dictionary<ulong, string> s_Names = new Dictionary<ulong, string>();
        static bool s_Subscribed;

        NetworkManager m_NetworkManager;
        bool m_ServerHandlers;
        bool m_ClientHandler;

        public static PlayerNameNetwork Current { get; private set; }

        /// <summary>Goes up whenever any name changes, so callers can cache what they built from the names.</summary>
        public static int Version { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            s_Subscribed = false;
            s_Names.Clear();
            Version = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnFirstScene()
        {
            if (!s_Subscribed)
            {
                s_Subscribed = true;
                SceneManager.sceneLoaded += (_, _) => Install();
            }

            Install();
        }

        static void Install()
        {
            if (Current != null || FindAnyObjectByType<GameBootstrap>() == null)
            {
                return;
            }

            var networkManager = NetworkManager.Singleton != null ? NetworkManager.Singleton : FindAnyObjectByType<NetworkManager>();
            if (networkManager == null)
            {
                return;
            }

            new GameObject("Player names").AddComponent<PlayerNameNetwork>().Initialize(networkManager);
        }

        /// <summary>The picked name of a client, if it has one.</summary>
        public static bool TryGetName(ulong clientId, out string name) => s_Names.TryGetValue(clientId, out name) && !string.IsNullOrEmpty(name);

        void Awake()
        {
            Current = this;
            PlayerProfile.NameChanged += OnLocalNameChanged;
        }

        void Initialize(NetworkManager networkManager)
        {
            m_NetworkManager = networkManager;
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnClientConnectedCallback += OnClientConnected;
            m_NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            PlayerProfile.NameChanged -= OnLocalNameChanged;
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                m_NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                Unregister();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        void OnServerStarted()
        {
            Clear();
            var messaging = m_NetworkManager.CustomMessagingManager;
            messaging.RegisterNamedMessageHandler(k_SubmitMessage, ReceiveSubmit);
            m_ServerHandlers = true;
            Store(NetworkManager.ServerClientId, PlayerProfile.Name);
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            Clear();
            m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_NameMessage, ReceiveName);
            m_ClientHandler = true;
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer)
            {
                if (clientId == NetworkManager.ServerClientId)
                {
                    return;
                }

                foreach (var pair in s_Names)
                {
                    SendName(clientId, pair.Key, pair.Value);
                }
            }
            else if (clientId == m_NetworkManager.LocalClientId)
            {
                SubmitLocalName();
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && s_Names.Remove(clientId))
            {
                Version++;
            }
        }

        void OnStopped(bool _)
        {
            Unregister();
            Clear();
        }

        void OnLocalNameChanged()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                StoreAndBroadcast(NetworkManager.ServerClientId, PlayerProfile.Name);
            }
            else
            {
                SubmitLocalName();
            }
        }

        void SubmitLocalName()
        {
            if (!PlayerProfile.HasName)
            {
                return;
            }

            var writer = new FastBufferWriter(k_MessageBytes, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(PlayerProfile.Name);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_SubmitMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveSubmit(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out string name);
            StoreAndBroadcast(senderClientId, name);
        }

        void StoreAndBroadcast(ulong owner, string name)
        {
            var clean = PlayerNameRules.Clean(name);
            Store(owner, clean);
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendName(clientId, owner, clean);
                }
            }
        }

        void SendName(ulong target, ulong owner, string name)
        {
            var writer = new FastBufferWriter(k_MessageBytes, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(owner);
                writer.WriteValueSafe(name ?? string.Empty);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_NameMessage, target, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveName(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out ulong owner);
            reader.ReadValueSafe(out string name);
            Store(owner, PlayerNameRules.Clean(name));
        }

        static void Store(ulong owner, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                if (s_Names.Remove(owner))
                {
                    Version++;
                }

                return;
            }

            if (s_Names.TryGetValue(owner, out var known) && known == name)
            {
                return;
            }

            s_Names[owner] = name;
            Version++;
        }

        static void Clear()
        {
            if (s_Names.Count > 0)
            {
                s_Names.Clear();
                Version++;
            }
        }

        void Unregister()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (messaging == null)
            {
                m_ServerHandlers = m_ClientHandler = false;
                return;
            }

            if (m_ServerHandlers)
            {
                messaging.UnregisterNamedMessageHandler(k_SubmitMessage);
                m_ServerHandlers = false;
            }

            if (m_ClientHandler)
            {
                messaging.UnregisterNamedMessageHandler(k_NameMessage);
                m_ClientHandler = false;
            }
        }
    }
}
