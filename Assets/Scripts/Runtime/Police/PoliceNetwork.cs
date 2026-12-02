using System;
using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Networking;
using CircusGame.Night;
using CircusGame.Pickpocket;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Police
{
    /// <summary>
    /// Runs the police bear (#52), the cell (#53) and bail (#54) during a session. Only the server has the real
    /// <see cref="PoliceBear"/> and <see cref="JailRoster"/>: it ticks the bear at night, takes the goods and the fine
    /// from a caught player (through the back room factory and <c>SharedWalletNetwork.Current.Wallet</c>), jails them
    /// until noon and handles bail. Clients get the bear's pose, the roster and event messages as named messages, and
    /// can only ask to pay bail. A jailed local player is teleported into the cell and held there.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoliceNetwork : MonoBehaviour
    {
        const string k_PoseMessage = "CircusGame.Police.Pose";
        const string k_RosterMessage = "CircusGame.Police.Roster";
        const string k_EventMessage = "CircusGame.Police.Event";
        const string k_BailMessage = "CircusGame.Police.Bail";

        const float k_PoseInterval = 0.1f;
        const float k_MessageSeconds = 6f;

        enum EventKind : byte
        {
            Noticed = 0,
            Caught = 1,
            Bailed = 2,
            Released = 3,
            BailFailed = 4,
            Reported = 5,
        }

        readonly JailRoster m_Roster = new JailRoster();
        readonly List<PoliceTarget> m_Targets = new List<PoliceTarget>();

        // Caught pickpockets (#51): client id -> seconds left as wanted. Server only.
        readonly Dictionary<ulong, float> m_Wanted = new Dictionary<ulong, float>();
        readonly List<ulong> m_WantedScratch = new List<ulong>();

        NetworkManager m_NetworkManager;
        PoliceBear m_Bear;
        bool m_IsServer;
        bool m_HandlersRegistered;
        bool m_BailHandlerRegistered;
        bool m_WasActive;
        bool m_ForceActive;
        float m_PoseTimer;
        bool m_LocalWasJailed;

        InputAction m_ForceActiveAction;
        InputAction m_JailSelfAction;

        // The bear's pose as last received (clients) or computed (server).
        bool m_PoseActive;
        PlanePoint m_PosePosition;
        float m_PoseYaw;
        BearMode m_PoseMode;

        /// <summary>The police system in the running scene, for the view and the HUD.</summary>
        public static PoliceNetwork Current { get; private set; }

        /// <summary>Who sits in the cell. On clients a mirror of the server's roster.</summary>
        public JailRoster Roster => m_Roster;

        public bool IsAuthority => m_IsServer;

        public bool BearActive => m_PoseActive;

        public PlanePoint BearPosition => m_PosePosition;

        public float BearYaw => m_PoseYaw;

        public BearMode BearMode => m_PoseMode;

        /// <summary>True while the host's debug switch (F11) keeps the bear on patrol by day.</summary>
        public bool ForceActive => m_ForceActive;

        public ulong LocalClientId => m_NetworkManager != null ? m_NetworkManager.LocalClientId : 0;

        /// <summary>True while the local player sits in the cell.</summary>
        public bool LocalIsJailed => m_Roster.IsJailed(LocalClientId);

        /// <summary>Raised on every machine with an English line to show (for example "The police bear has spotted you!").</summary>
        public event Action<string> MessageRaised;

        /// <summary>Raised on every machine when the bear catches a player: who and the fine in dirty lei (for the morning board, #389).</summary>
        public event Action<ulong, long> PlayerCaught;

        /// <summary>The latest message and when it expires, for the HUD.</summary>
        public string LastMessage { get; private set; }

        public float LastMessageUntil { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            PoliceJail.Bind(null);
        }

        void Awake()
        {
            Current = this;
            PoliceJail.Bind(m_Roster);

            if (!Debug.isDebugBuild)
            {
                return;
            }

            // Debug keys, created in code like the factory's F9 so the shared .inputactions asset stays untouched.
            m_ForceActiveAction = new InputAction("ForceBearPatrol", InputActionType.Button);
            m_ForceActiveAction.AddBinding("<Keyboard>/f11");
            m_ForceActiveAction.Enable();
            m_JailSelfAction = new InputAction("JailHostPlayer", InputActionType.Button);
            m_JailSelfAction.AddBinding("<Keyboard>/f12");
            m_JailSelfAction.Enable();
        }

        /// <summary>Hooks the police to the session's network manager. Call once, right after adding the component.</summary>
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
            m_ForceActiveAction?.Dispose();
            m_JailSelfAction?.Dispose();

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

            m_Roster.Changed -= OnServerRosterChanged;
            if (Current == this)
            {
                Current = null;
                PoliceJail.Bind(null);
            }
        }

        void Update()
        {
            if (m_IsServer && m_Bear != null)
            {
                ServerUpdate(Time.deltaTime);
            }

            UpdateLocalJail();
        }

        /// <summary>
        /// Asks to pay bail for a jailed friend. On the host it happens at once; on a client the request goes to the
        /// host, which checks everything (who is free, who is jailed, the money) and answers with an event.
        /// </summary>
        public void RequestBail(ulong prisoner)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                return;
            }

            if (m_IsServer)
            {
                HandleBail(m_NetworkManager.LocalClientId, prisoner);
                return;
            }

            var writer = new FastBufferWriter(sizeof(ulong), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(prisoner);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_BailMessage, NetworkManager.ServerClientId,
                    writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>
        /// Server only (#51): a pickpocket was noticed. The bear is sent straight after the thief from just outside the
        /// tent yard, by day too, and the yard does not hide a wanted player. The chase ends like any other (caught,
        /// 15 s, out of sight, hiding in the truck). Does nothing on clients, for a jailed player or while the bear is busy.
        /// </summary>
        public void ReportThief(ulong clientId)
        {
            if (!m_IsServer || m_Bear == null || m_Roster.IsJailed(clientId) ||
                !m_NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
            {
                return;
            }

            var position = client.PlayerObject.transform.position;
            var thief = new PlanePoint(position.x, position.z);
            m_Wanted[clientId] = PickpocketTuning.WantedSeconds;
            if (m_Bear.SendAfter(clientId, PickpocketRules.BearArrivalPoint(thief)))
            {
                m_WasActive = true;
                m_PoseTimer = 0f;
                SendEvent(EventKind.Reported, clientId, 0, 0);
            }
        }

        /// <summary>English name of a player for messages.</summary>
        public static string NameOf(ulong clientId)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            return player != null ? player.DisplayName : "A player";
        }

        // ---------------------------------------------------------------- Server

        void ServerUpdate(float deltaTime)
        {
            var cycle = DayNightCycle.Current;
            var running = cycle != null && cycle.IsRunning;
            var now = running ? cycle.State : new DayNightState(1, DayPhase.Night, 0.0, 0.0);

            if (m_ForceActiveAction != null && m_ForceActiveAction.WasPressedThisFrame())
            {
                m_ForceActive = !m_ForceActive;
            }

            if (m_JailSelfAction != null && m_JailSelfAction.WasPressedThisFrame())
            {
                DebugToggleHostJail(now);
            }

            if (running)
            {
                foreach (var id in m_Roster.ReleaseDue(now))
                {
                    SendEvent(EventKind.Released, id, 0, 0);
                }
            }

            TickWanted(deltaTime);
            var active = m_ForceActive || (running && now.IsNight) || m_Wanted.Count > 0;
            if (active != m_WasActive)
            {
                m_WasActive = active;
                if (!active)
                {
                    m_Bear.Reset();
                }

                PublishPose(active);
            }

            if (!active)
            {
                return;
            }

            BuildTargets();
            if (m_Bear.Tick(deltaTime, m_Targets, out var caught))
            {
                HandleCaught(caught, now);
            }

            m_PoseTimer -= deltaTime;
            if (m_PoseTimer <= 0f)
            {
                m_PoseTimer = k_PoseInterval;
                PublishPose(true);
            }
        }

        void TickWanted(float deltaTime)
        {
            if (m_Wanted.Count == 0)
            {
                return;
            }

            m_WantedScratch.Clear();
            m_WantedScratch.AddRange(m_Wanted.Keys);
            foreach (var id in m_WantedScratch)
            {
                var left = m_Wanted[id] - deltaTime;
                if (left <= 0f)
                {
                    m_Wanted.Remove(id);
                }
                else
                {
                    m_Wanted[id] = left;
                }
            }
        }

        void BuildTargets()
        {
            m_Targets.Clear();
            var factory = BackRoomNetwork.Current != null && BackRoomNetwork.Current.IsAuthority ? BackRoomNetwork.Current.Factory : null;
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (m_Roster.IsJailed(clientId) || !m_NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) ||
                    client.PlayerObject == null)
                {
                    continue;
                }

                var position = client.PlayerObject.transform.position;
                var seated = client.PlayerObject.TryGetComponent<FirstPersonPlayer>(out var player) && player.IsSeated;
                // A wizard-dust bear is taken for a colleague, so the police bear lets them pass (#41, TS-4).
                var isBear = CircusGame.Show.WizardEffectQuery.IsBear(clientId);
                var wanted = !isBear && m_Wanted.ContainsKey(clientId);
                // Anything illegal anywhere in the bag counts, not just the hand (BAG-3).
                var carries = !isBear && (wanted || (factory != null && factory.Carries(clientId, PoliceRules.IsIllegal)));
                m_Targets.Add(new PoliceTarget(clientId, new PlanePoint(position.x, position.z), carries, seated, wanted));
            }

            // The crew's tiger guards the circus (#63, CA-3): the bear sees less far while it is hired and not on strike.
            m_Bear.SightRange = PoliceRules.SightRange(factory != null && factory.TigerOnGuard);
        }

        void HandleCaught(ulong clientId, DayNightState now)
        {
            m_Wanted.Remove(clientId);
            var factory = BackRoomNetwork.Current != null && BackRoomNetwork.Current.IsAuthority ? BackRoomNetwork.Current.Factory : null;
            var wallet = SharedWalletNetwork.Current != null ? SharedWalletNetwork.Current.Wallet : null;
            var held = factory != null ? factory.GetHeld(clientId) : NightItem.Empty;
            var hasSecretRoom = factory != null && factory.Expansions.Has(Expansion.SecretRoom);
            var penalty = PoliceRules.PenaltyFor(held, wallet != null ? wallet.Dirty : 0, hasSecretRoom);

            if (!held.IsEmpty)
            {
                factory.TryTakeHeld(clientId, held.Kind, out _);
            }

            // The bear empties the bag of everything illegal; legal things (seeds, paper) stay (BAG-3).
            factory?.TakeWhere(clientId, PoliceRules.IsIllegal);

            if (penalty.Fine > 0 && wallet != null)
            {
                wallet.TrySpendDirty(penalty.Fine);
            }

            SendEvent(EventKind.Caught, clientId, 0, penalty.Fine);
            m_Roster.Jail(clientId, now);
        }

        void HandleBail(ulong payer, ulong prisoner)
        {
            var wallet = SharedWalletNetwork.Current != null ? SharedWalletNetwork.Current.Wallet : null;
            var result = BailRules.TryPay(m_Roster, wallet, payer, prisoner);
            if (result == BailResult.Released)
            {
                SendEvent(EventKind.Bailed, payer, prisoner, PoliceTuning.BailPrice);
            }
            else
            {
                SendEvent(EventKind.BailFailed, payer, (ulong)result, 0, payer);
            }
        }

        void DebugToggleHostJail(DayNightState now)
        {
            var host = NetworkManager.ServerClientId;
            if (m_Roster.IsJailed(host))
            {
                m_Roster.Release(host);
                return;
            }

            SendEvent(EventKind.Caught, host, 0, 0);
            m_Roster.Jail(host, now);
        }

        void PublishPose(bool active)
        {
            m_PoseActive = active;
            m_PosePosition = m_Bear.Position;
            m_PoseYaw = m_Bear.YawDegrees;
            m_PoseMode = m_Bear.Mode;

            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId)
                {
                    continue;
                }

                SendPose(clientId);
            }
        }

        void SendPose(ulong clientId)
        {
            var writer = new FastBufferWriter(2 + sizeof(float) * 3, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_PoseActive ? (byte)1 : (byte)0);
                writer.WriteValueSafe((byte)m_PoseMode);
                writer.WriteValueSafe(m_PosePosition.X);
                writer.WriteValueSafe(m_PosePosition.Z);
                writer.WriteValueSafe(m_PoseYaw);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_PoseMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnServerRosterChanged()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendRoster(clientId);
                }
            }
        }

        void SendRoster(ulong clientId)
        {
            var writer = new FastBufferWriter(sizeof(int) + (sizeof(ulong) + sizeof(int)) * Math.Max(1, m_Roster.Count), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Roster.Count);
                foreach (var pair in m_Roster.Prisoners)
                {
                    writer.WriteValueSafe(pair.Key);
                    writer.WriteValueSafe(pair.Value);
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RosterMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Tells everyone (or just <paramref name="onlyTo"/>) what happened, and shows it on the host too.</summary>
        void SendEvent(EventKind kind, ulong a, ulong b, long amount, ulong? onlyTo = null)
        {
            if (onlyTo == null || onlyTo.Value == NetworkManager.ServerClientId)
            {
                ShowEvent(kind, a, b, amount);
            }

            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId || (onlyTo != null && onlyTo.Value != clientId))
                {
                    continue;
                }

                var writer = new FastBufferWriter(1 + sizeof(ulong) * 2 + sizeof(long), Allocator.Temp);
                using (writer)
                {
                    writer.WriteValueSafe((byte)kind);
                    writer.WriteValueSafe(a);
                    writer.WriteValueSafe(b);
                    writer.WriteValueSafe(amount);
                    m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_EventMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        // ---------------------------------------------------------------- Lifecycle

        void OnServerStarted()
        {
            m_IsServer = true;
            m_Roster.Clear();
            m_Roster.Changed -= OnServerRosterChanged;
            m_Roster.Changed += OnServerRosterChanged;
            m_Bear = new PoliceBear();
            m_Bear.Noticed += OnBearNoticed;
            m_Bear.GaveUp += OnBearGaveUp;
            m_Wanted.Clear();
            m_WasActive = false;
            m_PoseActive = false;
            m_LocalWasJailed = false;

            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_BailHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_BailMessage, ReceiveBail);
                m_BailHandlerRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_IsServer = false;
            m_Roster.Clear();
            m_PoseActive = false;
            m_LocalWasJailed = false;

            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_HandlersRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_PoseMessage, ReceivePose);
                messaging.RegisterNamedMessageHandler(k_RosterMessage, ReceiveRoster);
                messaging.RegisterNamedMessageHandler(k_EventMessage, ReceiveEvent);
                m_HandlersRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendRoster(clientId);
                SendPose(clientId);
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_IsServer)
            {
                // A player who leaves jail is simply forgotten.
                m_Roster.Release(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Roster.Changed -= OnServerRosterChanged;
            if (m_Bear != null)
            {
                m_Bear.Noticed -= OnBearNoticed;
                m_Bear.GaveUp -= OnBearGaveUp;
                m_Bear = null;
            }

            m_IsServer = false;
            m_PoseActive = false;
            m_ForceActive = false;
            m_Wanted.Clear();
            m_Roster.Clear();
            ReleaseLocalPlayerIfHeld();
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_HandlersRegistered)
            {
                m_HandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_PoseMessage);
                messaging?.UnregisterNamedMessageHandler(k_RosterMessage);
                messaging?.UnregisterNamedMessageHandler(k_EventMessage);
            }

            if (m_BailHandlerRegistered)
            {
                m_BailHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_BailMessage);
            }
        }

        void OnBearNoticed(ulong clientId) => SendEvent(EventKind.Noticed, clientId, 0, 0);

        void OnBearGaveUp(ulong clientId) => m_Wanted.Remove(clientId);

        // ---------------------------------------------------------------- Messages

        void ReceiveBail(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out ulong prisoner);
            HandleBail(senderClientId, prisoner);
        }

        void ReceivePose(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte active);
            reader.ReadValueSafe(out byte mode);
            reader.ReadValueSafe(out float x);
            reader.ReadValueSafe(out float z);
            reader.ReadValueSafe(out float yaw);
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsNaN(yaw))
            {
                return;
            }

            m_PoseActive = active != 0;
            m_PoseMode = mode == (byte)BearMode.Chasing ? BearMode.Chasing : BearMode.Patrolling;
            m_PosePosition = new PlanePoint(x, z);
            m_PoseYaw = yaw;
        }

        void ReceiveRoster(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int count);
            var prisoners = new List<KeyValuePair<ulong, int>>();
            for (var i = 0; i < count && i < NetworkDefaults.MaxPlayers * 4; i++)
            {
                reader.ReadValueSafe(out ulong id);
                reader.ReadValueSafe(out int day);
                prisoners.Add(new KeyValuePair<ulong, int>(id, day));
            }

            m_Roster.Load(prisoners);
        }

        void ReceiveEvent(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out ulong a);
            reader.ReadValueSafe(out ulong b);
            reader.ReadValueSafe(out long amount);
            if (kind > (byte)EventKind.Reported)
            {
                return;
            }

            ShowEvent((EventKind)kind, a, b, amount);
        }

        void ShowEvent(EventKind kind, ulong a, ulong b, long amount)
        {
            var local = LocalClientId;
            string text;
            switch (kind)
            {
                case EventKind.Noticed:
                    text = a == local
                        ? "The police bear has spotted you! Drop the goods, run, or hide in the truck."
                        : $"The police bear has spotted {NameOf(a)} and is cycling after them!";
                    break;
                case EventKind.Caught:
                    PlayerCaught?.Invoke(a, amount);
                    text = a == local
                        ? $"You're busted! You lost what you were carrying plus a {amount} lei fine. You're in jail until noon."
                        : $"{NameOf(a)} was caught by the police bear! Pay bail with B, or let them sit.";
                    break;
                case EventKind.Bailed:
                    text = b == local
                        ? $"{NameOf(a)} paid {amount} lei bail. You're free!"
                        : $"{(a == local ? "You" : NameOf(a))} paid {amount} lei bail for {NameOf(b)}.";
                    break;
                case EventKind.Released:
                    text = a == local ? "It's noon. You're released." : $"{NameOf(a)} is released.";
                    break;
                case EventKind.Reported:
                    text = a == local
                        ? "The police bear has been called! Run, or hide in the truck."
                        : $"The police bear has been called on {NameOf(a)}!";
                    break;
                default:
                    text = BailFailText((BailResult)b);
                    break;
            }

            LastMessage = text;
            LastMessageUntil = Time.unscaledTime + k_MessageSeconds;
            MessageRaised?.Invoke(text);
        }

        static string BailFailText(BailResult result)
        {
            switch (result)
            {
                case BailResult.NotEnoughMoney:
                    return $"Not enough dirty money for bail ({PoliceTuning.BailPrice} lei).";
                case BailResult.PayerIsJailed:
                    return "You're in jail yourself.";
                case BailResult.CannotBailSelf:
                    return "You can't pay your own bail.";
                case BailResult.NotJailed:
                    return "That player isn't in jail.";
                default:
                    return "The bail couldn't be paid.";
            }
        }

        // ---------------------------------------------------------------- Local player in the cell

        void UpdateLocalJail()
        {
            var player = FirstPersonPlayer.Local;
            if (player == null)
            {
                return;
            }

            var jailed = m_Roster.IsJailed(player.OwnerClientId);
            if (jailed && !m_LocalWasJailed)
            {
                player.MovementLocked = true;
                player.TeleportTo(PoliceCellLevel.CellSpawn, 0f);
            }
            else if (!jailed && m_LocalWasJailed)
            {
                player.MovementLocked = false;
                player.TeleportTo(PoliceCellLevel.ReleaseSpot, 180f); // face the street
            }
            else if (jailed)
            {
                player.MovementLocked = true;
            }

            m_LocalWasJailed = jailed;
        }

        void ReleaseLocalPlayerIfHeld()
        {
            if (m_LocalWasJailed && FirstPersonPlayer.Local != null)
            {
                FirstPersonPlayer.Local.MovementLocked = false;
            }

            m_LocalWasJailed = false;
        }
    }
}
