using System;
using System.Collections.Generic;
using CircusGame.Bootstrap;
using CircusGame.Lobby;
using CircusGame.Player;
using CircusGame.Police;
using CircusGame.Show;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Lot
{
    /// <summary>
    /// Setting up the empty lot (CH-6, CH-12) over the network. A new game started from the lobby (and not with
    /// <c>-skipintro</c>) begins with the tent and the prep room gear packed on the truck bed. Only the host has the
    /// authoritative <see cref="LotSetup"/>: players ask with a named message to take an item, put it down or help
    /// raise the tent, the host checks where they stand, and it sends the whole state to every client. Sessions that
    /// skip the lobby (<c>-host</c>) start with everything standing, like before. Needs no NetworkObject;
    /// <see cref="LotSetupInstaller"/> adds it after the scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LotSetupNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Lot.State";
        const string k_RequestMessage = "CircusGame.Lot.Request";
        const float k_ProgressSendInterval = 0.2f;

        enum RequestKind : byte
        {
            PickUp = 0,
            PutDown = 1,
            Work = 2,
            HangPoster = 3,
            Hammer = 4,
        }

        readonly LotSetup m_Setup = new LotSetup();
        readonly TownPosters m_Posters = new TownPosters();
        readonly HashSet<ulong> m_Workers = new HashSet<ulong>();
        readonly PegHammering m_Pegs = new PegHammering();
        readonly List<ulong> m_Hammerers = new List<ulong>();
        readonly List<ulong> m_Scratch = new List<ulong>();
        readonly LotItemState[] m_StateScratch = new LotItemState[LotSetup.ItemCount];
        readonly ulong[] m_CarrierScratch = new ulong[LotSetup.ItemCount];
        readonly byte[] m_PegScratch = new byte[LotSetup.PegCorners];

        NetworkManager m_NetworkManager;
        LobbyNetwork m_Lobby;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;
        float m_NextProgressSend;
        bool m_ProgressDirty;
        InputAction m_DebugFinish;

        /// <summary>The lot setup in the running scene.</summary>
        public static LotSetupNetwork Current { get; private set; }

        /// <summary>The setup state. Authoritative on the host, a copy on clients. Read it, don't change it.</summary>
        public LotSetup Setup => m_Setup;

        /// <summary>The crew's posters for town (LOT-8, SH-1); <see cref="TownPosters.FillBonus"/> feeds ticket sales.</summary>
        public TownPosters Posters => m_Posters;

        public bool IsOnline => m_NetworkManager != null && m_NetworkManager.IsListening;
        public bool IsHost => IsOnline && m_NetworkManager.IsServer;
        public ulong LocalClientId => IsOnline ? m_NetworkManager.LocalClientId : ulong.MaxValue;

        /// <summary>How many players are raising (or spreading) the tent right now (sent by the host).</summary>
        public int Workers { get; private set; }

        /// <summary>Raised on every machine when the state changes. The argument is the step before the change.</summary>
        public event Action<LotStep> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
            if (Debug.isDebugBuild)
            {
                // Created in code like the other debug keys, so the shared .inputactions asset stays untouched.
                m_DebugFinish = new InputAction("FinishLotSetup", InputActionType.Button);
                m_DebugFinish.AddBinding("<Keyboard>/f4");
                m_DebugFinish.Enable();
            }
        }

        /// <summary>Hooks the setup to the session's network manager. Call once, right after adding the component.</summary>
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

            if (m_Lobby != null)
            {
                m_Lobby.Started -= OnLobbyStarted;
            }

            m_DebugFinish?.Dispose();
            m_DebugFinish = null;
            ShowDirector.SetupLockedReason = null;
            AudienceCrowd.Hidden = false;
            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            HookLobby();

            if (IsHost)
            {
                TickServer(Time.deltaTime);
                if (m_DebugFinish != null && m_DebugFinish.WasPressedThisFrame() && m_Setup.IsActive)
                {
                    var before = m_Setup.Step;
                    m_Setup.CompleteAll();
                    m_Workers.Clear();
                    m_Pegs.Clear();
                    Commit(before);
                }
            }

            // Every machine applies the effects from its own copy, so late joiners and clients agree with the host.
            var step = IsOnline ? m_Setup.Step : LotStep.Done;
            ShowDirector.SetupLockedReason = LotSetupTexts.StartLockReason(step);
            AudienceCrowd.Hidden = IsOnline && m_Setup.IsActive && !m_Setup.TentUp;
        }

        /// <summary>Asks the host to give this player the item from the truck bed. Works on the host too.</summary>
        public void RequestPickUp(LotItem item) => SendRequest(RequestKind.PickUp, (byte)item);

        /// <summary>Asks the host to put the carried item down at <paramref name="place"/>.</summary>
        public void RequestPutDown(LotPlace place) => SendRequest(RequestKind.PutDown, (byte)place);

        /// <summary>Tells the host whether this player is holding E to raise the tent.</summary>
        public void RequestWork(bool working) => SendRequest(RequestKind.Work, working ? (byte)1 : (byte)0);

        /// <summary>Asks the host to hang one of the crew's posters at this spot.</summary>
        public void RequestHangPoster(int spot) => SendRequest(RequestKind.HangPoster, (byte)spot);

        /// <summary>Asks the host to count a hammer swing at this beat phase (0 to 1, from <see cref="PegHammering.BeatPhase"/>) for the peg minigame (#260).</summary>
        public void RequestHammer(float beatPhase) =>
            SendRequest(RequestKind.Hammer, (byte)Mathf.Clamp(Mathf.RoundToInt(beatPhase * 255f), 0, 255));

        /// <summary>The shared time the beat runs on, the same on every machine within network lag.</summary>
        public double BeatClock => m_NetworkManager != null && m_NetworkManager.IsListening ? m_NetworkManager.ServerTime.Time : Time.timeAsDouble;

        void HookLobby()
        {
            // The lobby comes from another installer, in no fixed order, so hook up lazily (like ArrivalDirector).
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

        void OnLobbyStarted()
        {
            if (!IsHost || LaunchOptions.Parse(Environment.GetCommandLineArgs()).SkipIntro)
            {
                return;
            }

            var before = m_Setup.Step;
            m_Setup.Pack();
            m_Posters.HandOut();
            m_Workers.Clear();
            m_Pegs.Clear();
            Commit(before);
        }

        void TickServer(float deltaTime)
        {
            if (!m_Setup.IsActive)
            {
                if (Workers != 0)
                {
                    Workers = 0;
                }

                return;
            }

            // Jailed or vanished players drop what they carry; it goes back on the truck.
            var before = m_Setup.Step;
            var changed = false;
            for (var i = 0; i < LotSetup.ItemCount; i++)
            {
                var item = (LotItem)i;
                if (m_Setup.StateOf(item) != LotItemState.Carried)
                {
                    continue;
                }

                var carrier = m_Setup.CarrierOf(item);
                if (FirstPersonPlayer.ForClient(carrier) == null || PoliceJail.IsJailed(carrier))
                {
                    changed |= m_Setup.DropCarried(carrier);
                }
            }

            m_Scratch.Clear();
            foreach (var clientId in m_Workers)
            {
                if (!CanWork(clientId))
                {
                    m_Scratch.Add(clientId);
                }
            }

            foreach (var clientId in m_Scratch)
            {
                m_Workers.Remove(clientId);
            }

            // Anyone who hit the beat lately counts as one more worker with the same share as someone holding E (#260),
            // but only while at least one player holds the mast; Setup.RaiseRate caps the total at MaxWorkers.
            var effective = m_Workers.Count;
            if (effective > 0 && m_Setup.Step == LotStep.RaiseTent)
            {
                m_Pegs.ActiveClients(BeatClock, m_Hammerers);
                foreach (var hammerer in m_Hammerers)
                {
                    if (CanWork(hammerer))
                    {
                        effective++;
                    }
                }
            }

            if (Workers != effective)
            {
                Workers = effective;
                m_ProgressDirty = true;
            }

            if (effective > 0 && m_Setup.Step == LotStep.SpreadTent)
            {
                // Spreading the folded tent out (#451): hold E at the spot, more hands are faster. Hammering doesn't count here.
                if (m_Setup.Spread(effective, deltaTime))
                {
                    m_Workers.Clear();
                    Workers = 0;
                    changed = true;
                }
                else
                {
                    m_ProgressDirty = true;
                }
            }
            else if (effective > 0 && m_Setup.Step == LotStep.RaiseTent)
            {
                if (m_Setup.Raise(effective, deltaTime))
                {
                    m_Workers.Clear();
                    m_Pegs.Clear();
                    Workers = 0;
                    changed = true;
                }
                else
                {
                    m_ProgressDirty = true;
                }
            }

            if (changed)
            {
                Commit(before);
            }
            else if (m_ProgressDirty && Time.unscaledTime >= m_NextProgressSend)
            {
                m_ProgressDirty = false;
                m_NextProgressSend = Time.unscaledTime + k_ProgressSendInterval;
                BroadcastState();
            }
        }

        bool CanWork(ulong clientId)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            return player != null && !player.IsSeated && !PoliceJail.IsJailed(clientId) && !m_Setup.CarriedBy(clientId).HasValue
                && LotSpots.IsNearTentSpot(player.transform.position, m_Setup.Tuning);
        }

        void SendRequest(RequestKind kind, byte value)
        {
            if (!IsOnline)
            {
                return;
            }

            if (IsHost)
            {
                HandleRequest(m_NetworkManager.LocalClientId, kind, value);
                return;
            }

            var writer = new FastBufferWriter(2, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)kind);
                writer.WriteValueSafe(value);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveRequest(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsHost)
            {
                return;
            }

            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out byte value);
            HandleRequest(senderClientId, (RequestKind)kind, value);
        }

        void HandleRequest(ulong clientId, RequestKind kind, byte value)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            if (kind == RequestKind.HangPoster)
            {
                // Posters work after the lot is set up too, so this skips the setup's own checks.
                if (player != null && !player.IsSeated && !PoliceJail.IsJailed(clientId) && value < TownPosters.SpotCount
                    && LotSpots.IsNearPosterSpot(player.transform.position, value, m_Setup.Tuning) && m_Posters.TryHang(value))
                {
                    Commit(m_Setup.Step);
                }

                return;
            }

            if (!m_Setup.IsActive || player == null || PoliceJail.IsJailed(clientId))
            {
                return;
            }

            var position = player.transform.position;
            var tuning = m_Setup.Tuning;
            var before = m_Setup.Step;
            var result = LotResult.WrongPlace;

            switch (kind)
            {
                case RequestKind.PickUp:
                    if (value < LotSetup.ItemCount && !player.IsSeated && LotSpots.IsNearTruckBed(position, tuning))
                    {
                        result = m_Setup.TryPickUp(clientId, (LotItem)value);
                    }

                    break;

                case RequestKind.PutDown:
                    var place = (LotPlace)value;
                    if (LotSpots.IsAt(place, position, tuning) && !player.IsSeated)
                    {
                        result = m_Setup.TryPutDown(clientId, place);
                    }

                    break;

                case RequestKind.Hammer:
                    if (before == LotStep.RaiseTent && CanWork(clientId))
                    {
                        m_Pegs.Hit(clientId, value / 255f, BeatClock);
                    }
                    else if (before == LotStep.DrivePegs && !player.IsSeated && !m_Setup.CarriedBy(clientId).HasValue)
                    {
                        // A corner peg (#451): the host picks the open corner the player stands at and judges the click on its own beat clock.
                        var corner = LotSpots.NearestOpenPeg(position, m_Setup);
                        if (corner >= 0 && m_Pegs.Hit(clientId, value / 255f, BeatClock) && m_Setup.TryHammerPeg(corner))
                        {
                            Commit(before);
                        }
                    }

                    return;

                case RequestKind.Work:
                    if (value != 0 && CanWork(clientId))
                    {
                        m_Workers.Add(clientId);
                    }
                    else
                    {
                        m_Workers.Remove(clientId);
                    }

                    m_ProgressDirty = true;
                    return;
            }

            if (result == LotResult.Ok)
            {
                Commit(before);
            }
        }

        void Commit(LotStep before)
        {
            m_ProgressDirty = false;
            m_NextProgressSend = Time.unscaledTime + k_ProgressSendInterval;
            BroadcastState();
            Changed?.Invoke(before);
        }

        void OnServerStarted()
        {
            m_Setup.CompleteAll();
            m_Posters.Reset();
            m_Workers.Clear();
            m_Pegs.Clear();
            Workers = 0;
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

            m_Setup.CompleteAll();
            m_Posters.Reset();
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
                SendStateTo(clientId);
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                return;
            }

            m_Workers.Remove(clientId);
            var before = m_Setup.Step;
            if (m_Setup.DropCarried(clientId))
            {
                Commit(before);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            var before = m_Setup.Step;
            m_Setup.CompleteAll();
            m_Posters.Reset();
            m_Workers.Clear();
            m_Pegs.Clear();
            Workers = 0;
            Changed?.Invoke(before);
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

        void BroadcastState()
        {
            if (!IsHost)
            {
                return;
            }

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
            var size = sizeof(bool) + sizeof(float) + sizeof(byte) + LotSetup.ItemCount * (sizeof(byte) + sizeof(ulong)) + 2 * sizeof(byte)
                + sizeof(float) + LotSetup.PegCorners * sizeof(byte);
            var writer = new FastBufferWriter(size, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Setup.IsActive);
                writer.WriteValueSafe(m_Setup.TentProgress);
                writer.WriteValueSafe((byte)Mathf.Clamp(Workers, 0, 255));
                for (var i = 0; i < LotSetup.ItemCount; i++)
                {
                    writer.WriteValueSafe((byte)m_Setup.StateOf((LotItem)i));
                    writer.WriteValueSafe(m_Setup.CarrierOf((LotItem)i));
                }

                writer.WriteValueSafe((byte)Mathf.Clamp(m_Posters.Left, 0, 255));
                writer.WriteValueSafe(m_Posters.HungMask);

                // Appended at the end (#451): how far the tent is spread and each corner peg's knocks.
                writer.WriteValueSafe(m_Setup.SpreadProgress);
                for (var i = 0; i < LotSetup.PegCorners; i++)
                {
                    writer.WriteValueSafe((byte)m_Setup.PegHits(i));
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

            reader.ReadValueSafe(out bool active);
            reader.ReadValueSafe(out float progress);
            reader.ReadValueSafe(out byte workers);
            for (var i = 0; i < LotSetup.ItemCount; i++)
            {
                reader.ReadValueSafe(out byte state);
                reader.ReadValueSafe(out ulong carrier);
                m_StateScratch[i] = state <= (byte)LotItemState.Placed ? (LotItemState)state : LotItemState.Placed;
                m_CarrierScratch[i] = carrier;
            }

            reader.ReadValueSafe(out byte postersLeft);
            reader.ReadValueSafe(out byte postersHung);
            m_Posters.SetState(postersLeft, postersHung);
            reader.ReadValueSafe(out float spread);
            for (var i = 0; i < LotSetup.PegCorners; i++)
            {
                reader.ReadValueSafe(out byte hits);
                m_PegScratch[i] = hits;
            }

            var before = m_Setup.Step;
            m_Setup.SetState(active, progress, m_StateScratch, m_CarrierScratch, spread, m_PegScratch);
            Workers = workers;
            Changed?.Invoke(before);
        }
    }
}
