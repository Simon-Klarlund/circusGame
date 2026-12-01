using System;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// The truck's open cargo area for legal goods (#79, TR-5, TR-6). The server owns the real <see cref="TruckCargo"/>: it
    /// sizes it from the truck level, lets the crew's ladders ride along, and moves rolling paper between a player's hands
    /// and the cargo when they ask. Clients only send "load or unload" and copy the state they are sent (named messages,
    /// like <c>PhoneShopNetwork</c>). Cargo is never illegal, so the police bear and the night's sales never touch it;
    /// every change is logged.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckCargoNetwork : MonoBehaviour
    {
        const string k_RequestMessage = "CircusGame.Vehicles.CargoRequest";
        const string k_StateMessage = "CircusGame.Vehicles.CargoState";
        const float k_ServerPollSeconds = 0.5f;

        readonly TruckCargo m_Cargo = new TruckCargo();

        NetworkManager m_NetworkManager;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;
        bool m_HasState;
        float m_NextPoll;

        /// <summary>The cargo in the running session. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public static TruckCargoNetwork Current { get; private set; }

        public TruckCargo Cargo => m_Cargo;

        /// <summary>True while in a session and the cargo state is known on this machine.</summary>
        public bool IsReady => m_HasState && m_NetworkManager != null && m_NetworkManager.IsListening;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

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
            m_Cargo.Changed += OnCargoChanged;
        }

        void OnDestroy()
        {
            m_Cargo.Changed -= OnCargoChanged;
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandlers();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer || !m_NetworkManager.IsListening || Time.unscaledTime < m_NextPoll)
            {
                return;
            }

            m_NextPoll = Time.unscaledTime + k_ServerPollSeconds;
            var truck = TruckController.Current;
            if (truck == null || !truck.IsSpawned || truck.Levels == null)
            {
                return;
            }

            m_Cargo.SetCapacity(truck.Levels.Current.CargoSlots);

            // The crew's ladders ride along on their own (TR-5).
            var shop = PhoneShopNetwork.Current;
            if (shop != null)
            {
                var ladders = shop.Items.Count(ShopCatalog.StableLadderId) + shop.Items.Count(ShopCatalog.TallLadderId);
                m_Cargo.EnsureAtLeast(CargoGood.Ladder, ladders);
            }
        }

        /// <summary>The local player asks to load a carried rolling paper onto the bed, or take one back. The server decides.</summary>
        public void RequestToggle()
        {
            if (!IsReady)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                Handle(m_NetworkManager.LocalClientId);
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)1);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Server only: does one load or unload for <paramref name="clientId"/> after checking where they stand and what they carry.</summary>
        void Handle(ulong clientId)
        {
            var truck = TruckController.Current;
            var player = FindPlayer(clientId);
            if (truck == null || !truck.IsSpawned || player == null || player.IsSeated)
            {
                return;
            }

            var local = truck.transform.InverseTransformPoint(player.transform.position);
            if (!TruckCargo.IsNearBed(local.x, local.y, local.z))
            {
                return;
            }

            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null && backRoom.IsAuthority ? backRoom.Factory : null;
            if (factory == null)
            {
                return;
            }

            var held = factory.GetHeld(clientId);
            if (held.Kind == NightItemKind.RollingPaper)
            {
                if (!m_Cargo.IsFull && factory.TryTakeHeld(clientId, NightItemKind.RollingPaper, out _))
                {
                    m_Cargo.TryAdd(CargoGood.PaperCrate);
                    Debug.Log($"Truck cargo: client {clientId} loaded rolling paper ({m_Cargo.Count}/{m_Cargo.Capacity}). Legal goods, never confiscated.");
                }
            }
            else if (held.IsEmpty && m_Cargo.CountOf(CargoGood.PaperCrate) > 0)
            {
                if (factory.TryGiveToHands(clientId, new NightItem(NightItemKind.RollingPaper)))
                {
                    m_Cargo.TryRemove(CargoGood.PaperCrate);
                    Debug.Log($"Truck cargo: client {clientId} took rolling paper back ({m_Cargo.Count}/{m_Cargo.Capacity}).");
                }
            }
        }

        static FirstPersonPlayer FindPlayer(ulong clientId)
        {
            var players = FirstPersonPlayer.Players;
            for (var i = 0; i < players.Count; i++)
            {
                if (players[i] != null && players[i].OwnerClientId == clientId)
                {
                    return players[i];
                }
            }

            return null;
        }

        void OnCargoChanged()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer || !m_NetworkManager.IsListening)
            {
                return;
            }

            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                }
            }
        }

        void OnServerStarted()
        {
            m_Cargo.Load(TruckStyleTuning.Level1CargoSlots, 0, 0);
            m_HasState = true;
            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_RequestMessage, ReceiveRequest);
                m_ServerHandlerRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_HasState = false;
            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_HasState = false;
            m_Cargo.Load(TruckStyleTuning.Level1CargoSlots, 0, 0);
        }

        void ReceiveRequest(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId ||
                !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            Handle(senderClientId);
        }

        void SendState(ulong clientId)
        {
            var writer = new FastBufferWriter(32, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Cargo.Capacity);
                writer.WriteValueSafe(m_Cargo.CountOf(CargoGood.PaperCrate));
                writer.WriteValueSafe(m_Cargo.CountOf(CargoGood.Ladder));
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int capacity);
            reader.ReadValueSafe(out int paper);
            reader.ReadValueSafe(out int ladders);
            if (capacity < 1 || capacity > 64 || paper < 0 || paper > 64 || ladders < 0 || ladders > 64)
            {
                Debug.LogWarning("Ignored a truck cargo state with odd numbers.");
                return;
            }

            m_Cargo.Load(capacity, paper, ladders);
            m_HasState = true;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_RequestMessage);
            }

            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }
    }
}
