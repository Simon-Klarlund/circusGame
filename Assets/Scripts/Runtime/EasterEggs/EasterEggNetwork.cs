using System;
using CircusGame.Abilities;
using CircusGame.DayNight;
using CircusGame.Night;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// Runs the easter-egg houses (Q31, Q40). Only the host owns the <see cref="EasterEggRules"/>: a player who stands
    /// at a door asks to knock with a named message, the host checks where that player really stands, the time of day
    /// and what they carry, and answers with the result. The host also watches the hidden plate and tells everybody
    /// when the hatch opens. A legendary ability comes from <see cref="AbilityNetwork.GrantAbility"/>, once per player
    /// and house. Uses named messages like the ability system, because the scene has no networked objects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EasterEggNetwork : MonoBehaviour
    {
        const string k_KnockMessage = "CircusGame.EasterEggs.Knock";
        const string k_ReplyMessage = "CircusGame.EasterEggs.Reply";
        const string k_PlateMessage = "CircusGame.EasterEggs.Plate";

        NetworkManager m_NetworkManager;
        EasterEggRules m_Rules;
        readonly PressurePlate m_ClientPlate = new PressurePlate();
        bool m_ServerHandlersRegistered;
        bool m_ClientHandlersRegistered;

        /// <summary>The easter eggs in the running scene.</summary>
        public static EasterEggNetwork Current { get; private set; }

        /// <summary>True while in a session.</summary>
        public bool IsReady => m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>True when the hatch behind Knirkehuset is open, on every machine.</summary>
        public bool HatchOpen => m_Rules != null ? m_Rules.Plate.IsOpen : m_ClientPlate.IsOpen;

        /// <summary>Raised on every machine with a Danish line to show.</summary>
        public event Action<string> Message;

        /// <summary>Raised on every machine when the hatch opens.</summary>
        public event Action HatchOpened;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the system to the session's network manager. Call once, right after adding the component.</summary>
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

            m_Rules = null;
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>The host ticks the hidden plate: somebody standing on it long enough opens the hatch for everyone.</summary>
        void Update()
        {
            if (m_Rules == null || !IsReady)
            {
                return;
            }

            var someoneOnPlate = false;
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && EasterEggLocations.FlatDistance(player.transform.position, EasterEggLocations.PlateSpot) <= EasterEggTuning.PlateRadius)
                {
                    someoneOnPlate = true;
                    break;
                }
            }

            if (m_Rules.Plate.Tick(Time.deltaTime, someoneOnPlate))
            {
                foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
                {
                    if (clientId != NetworkManager.ServerClientId)
                    {
                        SendPlate(clientId);
                    }
                }

                Message?.Invoke(EasterEggLines.HatchOpened);
                HatchOpened?.Invoke();
            }
        }

        /// <summary>Asks to knock on a house. The host decides and answers through <see cref="Message"/>.</summary>
        public void RequestKnock(EasterEggHouse house)
        {
            if (!IsReady)
            {
                return;
            }

            if (m_Rules != null)
            {
                ServerKnock(m_NetworkManager.LocalClientId, house);
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)house);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_KnockMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnServerStarted()
        {
            // A new session starts with nothing claimed and the hatch shut.
            m_Rules = new EasterEggRules();
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_ServerHandlersRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_KnockMessage, ReceiveKnock);
                m_ServerHandlersRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_ClientPlate.Reset();
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_ClientHandlersRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_ReplyMessage, ReceiveReply);
                messaging.RegisterNamedMessageHandler(k_PlateMessage, ReceivePlate);
                m_ClientHandlersRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_Rules != null && clientId != NetworkManager.ServerClientId)
            {
                SendPlate(clientId);
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            m_Rules?.Forget(clientId);
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Rules = null;
            m_ClientPlate.Reset();
        }

        void ServerKnock(ulong clientId, EasterEggHouse house)
        {
            if (m_Rules == null || !Enum.IsDefined(typeof(EasterEggHouse), house))
            {
                return;
            }

            // The host decides from where the sender really stands, never from what the client says.
            var close = false;
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && player.OwnerClientId == clientId
                    && EasterEggLocations.FlatDistance(player.transform.position, EasterEggLocations.DoorOf(house))
                        <= EasterEggTuning.KnockRadius + EasterEggTuning.ServerKnockSlack)
                {
                    close = true;
                    break;
                }
            }

            if (!close)
            {
                return;
            }

            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null ? backRoom.Factory : null;
            var held = factory != null ? factory.GetHeld(clientId) : NightItem.Empty;
            var cycle = DayNightCycle.Current;
            var isNight = cycle != null && cycle.IsRunning && cycle.State.IsNight;

            var result = m_Rules.TryKnock(clientId, house, isNight, held);
            if (result == EasterEggResult.Granted)
            {
                var abilities = AbilityNetwork.Current;
                if (abilities == null || !abilities.GrantAbility(clientId, AbilitySource.EasterEgg))
                {
                    m_Rules.Unclaim(clientId, house);
                    return;
                }

                // The fortune teller keeps the pack. Checked above, so this only fails if the hands changed meanwhile.
                if (house == EasterEggHouse.FortuneTeller)
                {
                    factory?.TryTakeHeld(clientId, NightItemKind.Pack, out _);
                }
            }

            Reply(clientId, house, result);
        }

        void Reply(ulong clientId, EasterEggHouse house, EasterEggResult result)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                Message?.Invoke(EasterEggLines.For(house, result));
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)house);
                writer.WriteValueSafe((byte)result);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ReplyMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void SendPlate(ulong clientId)
        {
            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Rules.Plate.IsOpen);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_PlateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveKnock(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId
                || !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out byte house);
            ServerKnock(senderClientId, (EasterEggHouse)house);
        }

        void ReceiveReply(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte house);
            reader.ReadValueSafe(out byte result);
            if (Enum.IsDefined(typeof(EasterEggHouse), (EasterEggHouse)house) && Enum.IsDefined(typeof(EasterEggResult), (EasterEggResult)result))
            {
                Message?.Invoke(EasterEggLines.For((EasterEggHouse)house, (EasterEggResult)result));
            }
        }

        void ReceivePlate(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out bool isOpen);
            var wasOpen = m_ClientPlate.IsOpen;
            m_ClientPlate.Load(isOpen);
            if (isOpen && !wasOpen)
            {
                Message?.Invoke(EasterEggLines.HatchOpened);
                HatchOpened?.Invoke();
            }
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (messaging != null)
            {
                if (m_ServerHandlersRegistered)
                {
                    messaging.UnregisterNamedMessageHandler(k_KnockMessage);
                }

                if (m_ClientHandlersRegistered)
                {
                    messaging.UnregisterNamedMessageHandler(k_ReplyMessage);
                    messaging.UnregisterNamedMessageHandler(k_PlateMessage);
                }
            }

            m_ServerHandlersRegistered = false;
            m_ClientHandlersRegistered = false;
        }
    }
}
