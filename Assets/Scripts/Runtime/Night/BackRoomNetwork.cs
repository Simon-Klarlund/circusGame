using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Runs the <see cref="BackRoomFactory"/> on the host and mirrors it to every client.
    /// Clients ask to use a station with a named message; the server checks that the player stands close enough,
    /// applies the factory rules and sends the new state to everyone. A client never changes the factory itself.
    /// Uses named messages instead of a NetworkObject because the scene has no networked objects (scene management
    /// is off), the same way the shared wallet does.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BackRoomNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Night.FactoryState";
        const string k_InteractMessage = "CircusGame.Night.FactoryInteract";
        const int k_ItemSize = sizeof(byte) * 4;

        NetworkManager m_NetworkManager;
        BackRoomFactory m_Factory;
        bool m_IsAuthority;
        bool m_StateHandlerRegistered;
        bool m_InteractHandlerRegistered;

        /// <summary>The back room sync in the running scene.</summary>
        public static BackRoomNetwork Current { get; private set; }

        /// <summary>
        /// The factory on this machine: the real one on the host, a read-only mirror on clients. Null outside a session
        /// and on a client until the first state has arrived.
        /// </summary>
        public BackRoomFactory Factory => m_Factory;

        /// <summary>True on the host, the only machine whose factory is real.</summary>
        public bool IsAuthority => m_IsAuthority;

        /// <summary>This machine's client id, used to look up what the local player carries.</summary>
        public ulong LocalClientId => m_NetworkManager != null ? m_NetworkManager.LocalClientId : 0;

        /// <summary>Raised on every machine after the factory changed or first became known.</summary>
        public event Action FactoryChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the back room to the session's network manager. Call once, right after adding the component.</summary>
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

            DropFactory();

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// Asks to use a station. On the host it happens at once; on a client the request goes to the host, and the
        /// result comes back as a new state.
        /// </summary>
        public void RequestInteract(FactoryTarget target)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || target == FactoryTarget.None)
            {
                return;
            }

            if (m_IsAuthority)
            {
                HandleInteract(m_NetworkManager.LocalClientId, target);
                return;
            }

            var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)target);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_InteractMessage, NetworkManager.ServerClientId,
                    writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnServerStarted()
        {
            // A new session starts with a fresh back room and Stefan's starting stock. Saving comes later.
            DropFactory();
            m_IsAuthority = true;
            m_Factory = new BackRoomFactory();
            m_Factory.Changed += OnServerFactoryChanged;

            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_InteractHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_InteractMessage, ReceiveInteract);
                m_InteractHandlerRegistered = true;
            }

            FactoryChanged?.Invoke();
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to send the back room.
            DropFactory();
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_StateHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_StateHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_IsAuthority && m_Factory != null && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_IsAuthority && m_Factory != null)
            {
                m_Factory.RemovePlayer(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            DropFactory();
            FactoryChanged?.Invoke();
        }

        void ReceiveInteract(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_IsAuthority)
            {
                return;
            }

            reader.ReadValueSafe(out byte raw);
            var target = (FactoryTarget)raw;
            if (!Enum.IsDefined(typeof(FactoryTarget), target))
            {
                return;
            }

            HandleInteract(senderClientId, target);
        }

        void HandleInteract(ulong clientId, FactoryTarget target)
        {
            if (m_Factory == null || !IsCloseEnough(clientId, target))
            {
                return;
            }

            m_Factory.Interact(clientId, target);
        }

        /// <summary>A rough anti-cheat and sanity check: the player must stand near the station they use.</summary>
        bool IsCloseEnough(ulong clientId, FactoryTarget target)
        {
            if (target == FactoryTarget.Hands)
            {
                // Dropping what you carry works anywhere.
                return true;
            }

            if (!FactoryTargetMarker.TryGet(target, out var marker))
            {
                return false;
            }

            if (!m_NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
            {
                return false;
            }

            var bounds = marker.TryGetComponent<Collider>(out var collider)
                ? collider.bounds
                : new Bounds(marker.transform.position, Vector3.zero);
            var playerPosition = client.PlayerObject.transform.position;
            return bounds.SqrDistance(playerPosition) <= BackRoomLevel.UseDistance * BackRoomLevel.UseDistance;
        }

        void OnServerFactoryChanged()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                }
            }

            FactoryChanged?.Invoke();
        }

        void SendState(ulong clientId)
        {
            var factory = m_Factory;
            var size = sizeof(int) * 2 + sizeof(byte) * 4 + k_ItemSize
                + factory.Workbench.Count * k_ItemSize
                + factory.Hands.Count * (sizeof(ulong) + k_ItemSize);

            var writer = new FastBufferWriter(size, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(factory.TobaccoStock);
                writer.WriteValueSafe(factory.PaperStock);

                writer.WriteValueSafe((byte)factory.Workbench.Count);
                foreach (var item in factory.Workbench)
                {
                    WriteItem(ref writer, item);
                }

                writer.WriteValueSafe((byte)factory.Hands.Count);
                foreach (var pair in factory.Hands)
                {
                    writer.WriteValueSafe(pair.Key);
                    WriteItem(ref writer, pair.Value);
                }

                var bowl = factory.Bowl;
                WriteItem(ref writer, bowl.Tobacco);
                writer.WriteValueSafe((byte)bowl.Additive);
                writer.WriteValueSafe((byte)bowl.Scoops);

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer,
                    NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            // Only the host's word counts.
            if (senderClientId != NetworkManager.ServerClientId || m_IsAuthority)
            {
                return;
            }

            reader.ReadValueSafe(out int tobacco);
            reader.ReadValueSafe(out int papers);

            reader.ReadValueSafe(out byte benchCount);
            var workbench = new List<NightItem>(benchCount);
            for (var i = 0; i < benchCount; i++)
            {
                workbench.Add(ReadItem(ref reader));
            }

            reader.ReadValueSafe(out byte handCount);
            var hands = new List<KeyValuePair<ulong, NightItem>>(handCount);
            for (var i = 0; i < handCount; i++)
            {
                reader.ReadValueSafe(out ulong clientId);
                hands.Add(new KeyValuePair<ulong, NightItem>(clientId, ReadItem(ref reader)));
            }

            var bowlTobacco = ReadItem(ref reader);
            reader.ReadValueSafe(out byte bowlAdditive);
            reader.ReadValueSafe(out byte bowlScoops);

            m_Factory ??= new BackRoomFactory(0, 0);
            m_Factory.LoadState(tobacco, papers, workbench, hands, bowlTobacco, (Additive)bowlAdditive, bowlScoops);
            FactoryChanged?.Invoke();
        }

        static void WriteItem(ref FastBufferWriter writer, NightItem item)
        {
            writer.WriteValueSafe((byte)item.Kind);
            writer.WriteValueSafe((byte)item.Additive);
            writer.WriteValueSafe((byte)item.Quality);
            writer.WriteValueSafe((byte)item.Count);
        }

        static NightItem ReadItem(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out byte additive);
            reader.ReadValueSafe(out byte quality);
            reader.ReadValueSafe(out byte count);
            return new NightItem((NightItemKind)kind, (Additive)additive, quality, count);
        }

        void DropFactory()
        {
            if (m_Factory != null && m_IsAuthority)
            {
                m_Factory.Changed -= OnServerFactoryChanged;
            }

            m_Factory = null;
            m_IsAuthority = false;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_StateHandlerRegistered)
            {
                m_StateHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }

            if (m_InteractHandlerRegistered)
            {
                m_InteractHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_InteractMessage);
            }
        }
    }
}
