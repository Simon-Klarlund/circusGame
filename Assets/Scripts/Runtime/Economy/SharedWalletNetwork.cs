using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Economy
{
    /// <summary>
    /// Keeps the crew's <see cref="SharedWallet"/> on the host and shows its balance to every player.
    /// Only the server has a wallet; it sends the balance to each client when the client joins and after every change.
    /// There is no message from clients to the server at all, so a client can't add, spend or launder money: game
    /// systems on the server call <see cref="Wallet"/>, and clients just read <see cref="Balance"/>.
    /// Uses a named message instead of a NetworkObject, because the scene has no networked objects yet.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SharedWalletNetwork : MonoBehaviour
    {
        const string k_BalanceMessage = "CircusGame.Economy.WalletBalance";

        NetworkManager m_NetworkManager;
        SharedWallet m_Wallet;
        bool m_HandlerRegistered;

        /// <summary>The wallet sync in the running scene, for HUDs and game systems.</summary>
        public static SharedWalletNetwork Current { get; private set; }

        /// <summary>
        /// The authoritative wallet. Only set on the server (host) during a session, null everywhere else.
        /// Every change to the crew's money goes through this.
        /// </summary>
        public SharedWallet Wallet => m_Wallet;

        /// <summary>True on the host, the only machine that may change the wallet.</summary>
        public bool IsAuthority => m_Wallet != null;

        /// <summary>True while in a session and the balance is known on this machine.</summary>
        public bool HasBalance { get; private set; }

        /// <summary>The latest balance on this machine. Only meaningful while <see cref="HasBalance"/>.</summary>
        public WalletBalance Balance { get; private set; }

        /// <summary>Raised on every machine when the balance changes or first becomes known.</summary>
        public event Action<WalletBalance> BalanceChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the wallet to the session's network manager. Call once, right after adding the component.</summary>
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
                UnregisterHandler();
            }

            DropWallet();

            if (Current == this)
            {
                Current = null;
            }
        }

        void OnServerStarted()
        {
            // A new session starts with a new, empty wallet. Saving it between sessions comes later.
            DropWallet();
            m_Wallet = new SharedWallet();
            m_Wallet.Changed += OnWalletChanged;
            SetBalance(m_Wallet.Balance);
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to tell us what's in the wallet.
            HasBalance = false;
            Balance = WalletBalance.Empty;
            RegisterHandler();
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_Wallet != null && m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendBalance(clientId, m_Wallet.Balance);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandler();
            DropWallet();
            HasBalance = false;
            Balance = WalletBalance.Empty;
        }

        void OnWalletChanged(WalletBalance balance)
        {
            SetBalance(balance);

            if (m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                return;
            }

            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendBalance(clientId, balance);
                }
            }
        }

        void SetBalance(WalletBalance balance)
        {
            var changed = !HasBalance || balance != Balance;
            Balance = balance;
            HasBalance = true;
            if (changed)
            {
                BalanceChanged?.Invoke(balance);
            }
        }

        void DropWallet()
        {
            if (m_Wallet != null)
            {
                m_Wallet.Changed -= OnWalletChanged;
                m_Wallet = null;
            }
        }

        void RegisterHandler()
        {
            if (m_HandlerRegistered || m_NetworkManager.CustomMessagingManager == null)
            {
                return;
            }

            m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_BalanceMessage, ReceiveBalance);
            m_HandlerRegistered = true;
        }

        void UnregisterHandler()
        {
            if (!m_HandlerRegistered)
            {
                return;
            }

            m_HandlerRegistered = false;
            if (m_NetworkManager != null && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.UnregisterNamedMessageHandler(k_BalanceMessage);
            }
        }

        void SendBalance(ulong clientId, WalletBalance balance)
        {
            var writer = new FastBufferWriter(sizeof(long) * 2, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(balance.Dirty);
                writer.WriteValueSafe(balance.Clean);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_BalanceMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveBalance(ulong senderClientId, FastBufferReader reader)
        {
            // Only the host's word counts.
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out long dirty);
            reader.ReadValueSafe(out long clean);
            if (dirty < 0 || clean < 0)
            {
                Debug.LogWarning($"Ignored a wallet balance with a negative amount (dirty {dirty}, clean {clean}).");
                return;
            }

            SetBalance(new WalletBalance(dirty, clean));
        }
    }
}
