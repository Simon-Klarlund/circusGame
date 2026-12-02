using System;
using CircusGame.DayNight;
using CircusGame.Pickpocket;
using CircusGame.Economy;
using CircusGame.Lot;
using CircusGame.Player;
using CircusGame.Police;
using CircusGame.Show;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.PreShow
{
    /// <summary>
    /// The time before the first show (SH-1 to SH-4) over the network. Once the crew has hung every poster in town the
    /// audience starts gathering: people join the line at the booth, and players can take the four jobs (ticket seller,
    /// barker, kiosk, Stefan's helper) at their places. "Start the show" stays locked until enough people are inside.
    /// The host owns the <see cref="PreShowCrowd"/> and <see cref="PreShowRoles"/>, players ask with a named message
    /// and every machine gets the numbers back. Needs no NetworkObject; <see cref="PreShowInstaller"/> adds it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PreShowNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.PreShow.State";
        const string k_RequestMessage = "CircusGame.PreShow.Request";
        const string k_ResultMessage = "CircusGame.PreShow.Result";
        const float k_MessageSeconds = 5f;
        const float k_SendInterval = 0.25f;
        const float k_LeaveDistance = 14f;

        enum RequestKind : byte
        {
            Take = 0,
            Leave = 1,
            Work = 2,
            Steal = 3,
        }

        readonly PreShowCrowd m_Crowd = new PreShowCrowd();
        readonly PreShowRoles m_Roles = new PreShowRoles();
        NetworkManager m_NetworkManager;
        readonly PickpocketLedger m_Ledger = new PickpocketLedger();
        readonly System.Random m_Random = new System.Random();
        readonly System.Collections.Generic.Dictionary<ulong, float> m_LastStealAt = new System.Collections.Generic.Dictionary<ulong, float>();
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;
        bool m_Dirty;
        float m_NextSend;
        bool m_BonusSpent;

        /// <summary>The pre-show state in the running scene.</summary>
        public static PreShowNetwork Current { get; private set; }

        /// <summary>The audience numbers. Authoritative on the host, a copy on clients. Read them, don't change them.</summary>
        public PreShowCrowd Crowd => m_Crowd;

        /// <summary>Who has which job. Read only.</summary>
        public PreShowRoles Roles => m_Roles;

        /// <summary>True while the audience gathers for the first show.</summary>
        public bool IsActive { get; private set; }

        bool m_AdmittedTaken;
        bool m_WasInShow;

        /// <summary>
        /// Server only. The people the finished pre-show let in, once, for the show they gathered for (#351); -1 when
        /// there was no pre-show or its crowd has already been counted.
        /// </summary>
        public int TakeAdmittedServer()
        {
            if (!IsFinished || m_AdmittedTaken)
            {
                return -1;
            }

            m_AdmittedTaken = true;
            return m_Crowd.Inside;
        }

        /// <summary>True once the first show has started, so the gathering is over until a new game.</summary>
        public bool IsFinished { get; private set; }

        public bool IsOnline => m_NetworkManager != null && m_NetworkManager.IsListening;
        public bool IsHost => IsOnline && m_NetworkManager.IsServer;
        public ulong LocalClientId => IsOnline ? m_NetworkManager.LocalClientId : ulong.MaxValue;

        /// <summary>Hype the helper has added to the next show's start, until that show has finished.</summary>
        public float StartHypeBonus => m_BonusSpent ? 0f : m_Crowd.StartHypeBonus;

        /// <summary>The latest pickpocket line for this player and when it expires.</summary>
        public string LastMessage { get; private set; }

        public float LastMessageUntil { get; private set; }

        /// <summary>Raised on every machine when the numbers or jobs change.</summary>
        public event Action Changed;

        /// <summary>Raised on the host with the shout line when the barker shouts, so the HUD can show it to everyone.</summary>
        public event Action<ulong, string> Shouted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            ShowDirector.PreShowLockedReason = null;
        }

        void Awake() => Current = this;

        /// <summary>Hooks to the session's network manager. Call once, right after adding the component.</summary>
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
            ShowDirector.ShowFinished += OnShowFinished;
        }

        void OnDestroy()
        {
            ShowDirector.ShowFinished -= OnShowFinished;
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

            ShowDirector.PreShowLockedReason = null;
            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            if (IsHost)
            {
                TickServer(Time.deltaTime);
            }

            // Every machine applies the lock from its own copy, so late joiners and clients agree with the host.
            ShowDirector.PreShowLockedReason = IsOnline && IsActive && !m_Crowd.ReadyToStart
                ? PreShowTexts.StartLockReason(m_Crowd.Inside, m_Crowd.Tuning.MinInsideToStart)
                : null;
        }

        /// <summary>Asks the host to give this player the job. Works on the host too.</summary>
        public void RequestTake(PreShowRole role) => SendRequest(RequestKind.Take, (byte)role, 0);

        /// <summary>Asks the host to let this player put their job down.</summary>
        public void RequestLeave() => SendRequest(RequestKind.Leave, 0, 0);

        /// <summary>Does the job's task once (let a person in, shout, sell, prepare).</summary>
        public void RequestWork() => SendRequest(RequestKind.Work, 0, 0);

        /// <summary>The barker's shout: which shout (0 to 2) and the bar phase (0 to 1) the player pressed at. The host judges it.</summary>
        public void RequestShout(int shout, float phase) =>
            SendRequest(RequestKind.Work, (byte)Mathf.Clamp(Mathf.RoundToInt(phase * 255f), 0, 255), (byte)Mathf.Clamp(shout, 0, BarkerShout.ShoutCount - 1));

        /// <summary>The shared time the shout bar runs on, the same on every machine within network lag.</summary>
        public double BeatClock => IsOnline ? m_NetworkManager.ServerTime.Time : Time.timeAsDouble;

        /// <summary>The seller hands over <paramref name="given"/> lei of change. The host works out what was due and pays any profit itself.</summary>
        public void RequestChange(int given) => SendRequest(RequestKind.Work, (byte)Mathf.Clamp(given, 0, 255), 0);

        /// <summary>The helper uses a tool (0 to 2) at the bar phase (0 to 1) the player pressed at. The host judges it.</summary>
        public void RequestCare(int tool, float phase) => RequestShout(tool, phase);

        /// <summary>Asks the host to lift the wallet of the person at <paramref name="slot"/> in the line.</summary>
        public void RequestSteal(int slot) => SendRequest(RequestKind.Steal, (byte)Mathf.Clamp(slot, 0, 255), 0);

        void TickServer(float deltaTime)
        {
            var lot = LotSetupNetwork.Current;
            var director = ShowDirector.Instance;
            var gathering = lot != null && lot.IsOnline && !lot.Setup.IsActive && lot.Posters.Hung > 0 && lot.Posters.Left == 0;
            if (lot != null && (lot.Posters.Left > 0 || lot.Setup.IsActive))
            {
                // A new game hands out posters again.
                if (IsFinished || m_Crowd.Inside > 0 || m_Crowd.Queue > 0 || IsActive)
                {
                    IsFinished = false;
                    IsActive = false;
                    m_BonusSpent = false;
                    m_AdmittedTaken = false;
                    m_Crowd.Reset();
                    m_Roles.Clear();
                    Commit();
                }

                return;
            }

            // The crowd goes home when night falls, so the stands stop showing them (#351). Also when no show was played (#379).
            var cycle = DayNightCycle.Current;
            var isNight = cycle != null && cycle.IsRunning && cycle.State.IsNight;
            if (isNight && (m_Crowd.Inside > 0 || m_Crowd.Queue > 0) && (director == null || !director.InShow))
            {
                m_Crowd.Reset();
                Commit();
            }

            // A stopped show that played no act gives the pre-show back, with its crowd, for a restart (#402).
            var inShow = director != null && director.InShow;
            if (m_WasInShow && !inShow && IsFinished && !m_AdmittedTaken)
            {
                var run = CircusGame.Coupling.RunDirector.Current;
                if (run != null && run.IsReady && !run.State.ShowPlayedToday)
                {
                    IsFinished = false;
                    IsActive = true;
                    Commit();
                }
            }

            m_WasInShow = inShow;

            if (director != null && director.InShow)
            {
                if (IsActive)
                {
                    IsActive = false;
                    IsFinished = true;
                    m_Roles.Clear();
                    Commit();
                }

                return;
            }

            if (IsActive && isNight)
            {
                return; // nobody queues at night
            }

            if (!IsActive)
            {
                if (gathering && !IsFinished && !isNight)
                {
                    IsActive = true;
                    m_BonusSpent = false;
                    m_Crowd.Reset();
                    m_Roles.Clear();
                    Commit();
                }

                return;
            }

            DropAbsentWorkers();
            var attended = m_Roles.TryGetHolder(PreShowRole.TicketSeller, out _);
            if (m_Crowd.Tick(deltaTime, lot.Posters.Hung, attended))
            {
                m_Dirty = true;
            }

            if (m_Dirty && Time.unscaledTime >= m_NextSend)
            {
                Commit();
            }
        }

        void DropAbsentWorkers()
        {
            for (var i = 1; i <= PreShowRoles.JobCount; i++)
            {
                var role = (PreShowRole)i;
                if (!m_Roles.TryGetHolder(role, out var holder))
                {
                    continue;
                }

                var player = FirstPersonPlayer.ForClient(holder);
                if (player == null || PoliceJail.IsJailed(holder)
                    || !PreShowSpots.IsAt(role, player.transform.position, k_LeaveDistance))
                {
                    m_Roles.Leave(holder);
                    m_Dirty = true;
                }
            }
        }

        void SendRequest(RequestKind kind, byte value, byte extra)
        {
            if (!IsOnline)
            {
                return;
            }

            if (IsHost)
            {
                HandleRequest(m_NetworkManager.LocalClientId, kind, value, extra);
                return;
            }

            var writer = new FastBufferWriter(3, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)kind);
                writer.WriteValueSafe(value);
                writer.WriteValueSafe(extra);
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
            reader.ReadValueSafe(out byte extra);
            HandleRequest(senderClientId, (RequestKind)kind, value, extra);
        }

        void HandleRequest(ulong clientId, RequestKind kind, byte value, byte extra)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            if (!IsActive || player == null || player.IsSeated || PoliceJail.IsJailed(clientId))
            {
                return;
            }

            var reach = m_Crowd.Tuning.StationReach;
            var position = player.transform.position;
            switch (kind)
            {
                case RequestKind.Take:
                    var role = value >= 1 && value <= PreShowRoles.JobCount ? (PreShowRole)value : PreShowRole.None;
                    if (role != PreShowRole.None && PreShowSpots.IsAt(role, position, reach) && m_Roles.TryTake(clientId, role))
                    {
                        Commit();
                    }

                    break;

                case RequestKind.Leave:
                    if (m_Roles.Leave(clientId))
                    {
                        Commit();
                    }

                    break;

                case RequestKind.Steal:
                    if (m_Roles.RoleOf(clientId) == PreShowRole.None)
                    {
                        HandleSteal(clientId, value, position);
                    }

                    break;

                case RequestKind.Work:
                    var own = m_Roles.RoleOf(clientId);
                    if (own != PreShowRole.None && PreShowSpots.IsAt(own, position, reach) && DoWork(clientId, own, value, extra))
                    {
                        Commit();
                    }

                    break;
            }
        }

        void HandleSteal(ulong clientId, int slot, Vector3 position)
        {
            var cycle = DayNightCycle.Current;
            var tuning = m_Crowd.Tuning;
            if (cycle == null || !cycle.IsRunning || slot < 0 || slot >= m_Crowd.Queue)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (m_LastStealAt.TryGetValue(clientId, out var last) && now - last < PickpocketTuning.MinSecondsBetweenTries)
            {
                return;
            }

            m_LastStealAt[clientId] = now;
            var spot = PreShowSpots.QueueSlot(slot, tuning);
            var person = new CircusGame.Police.PlanePoint(spot.x, spot.z);
            var thief = new CircusGame.Police.PlanePoint(position.x, position.z);
            if (!PickpocketRules.InReach(person, thief))
            {
                return;
            }

            var outcome = QueueTheft.Resolve(m_Ledger, clientId, m_Crowd.SerialAt(slot), cycle.State.DayNumber, person, thief,
                m_Random.NextDouble(), m_Random.NextDouble());
            switch (outcome.Result)
            {
                case PickpocketResult.Stolen:
                    SharedWalletNetwork.Current?.Wallet?.AddDirty(outcome.Loot);
                    SendResult(clientId, PickpocketTexts.Stolen(outcome.Loot));
                    break;
                case PickpocketResult.Noticed:
                    SendResult(clientId, PickpocketTexts.Shout + " " + PickpocketTexts.NoticedSelf);
                    if (m_Crowd.Scare() > 0)
                    {
                        Shouted?.Invoke(clientId, PreShowTexts.ThiefInLine);
                        Commit();
                    }

                    PoliceNetwork.Current?.ReportThief(clientId);
                    break;
                case PickpocketResult.DailyCap:
                    SendResult(clientId, PickpocketTexts.DailyCap);
                    break;
                default:
                    SendResult(clientId, PickpocketTexts.AlreadyRobbed);
                    break;
            }
        }

        void SendResult(ulong clientId, string text)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                ShowLine(text);
                return;
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(text);
            var writer = new FastBufferWriter(sizeof(int) + bytes.Length, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(bytes.Length);
                writer.WriteBytesSafe(bytes);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ResultMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveResult(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || IsHost)
            {
                return;
            }

            reader.ReadValueSafe(out int length);
            if (length < 0 || length > 400)
            {
                return;
            }

            var bytes = new byte[length];
            for (var i = 0; i < length; i++)
            {
                reader.ReadByteSafe(out bytes[i]);
            }

            ShowLine(System.Text.Encoding.UTF8.GetString(bytes));
        }

        void ShowLine(string text)
        {
            LastMessage = text;
            LastMessageUntil = Time.unscaledTime + k_MessageSeconds;
        }

        bool DoWork(ulong clientId, PreShowRole role, byte phase, byte shout)
        {
            switch (role)
            {
                case PreShowRole.TicketSeller:
                    if (!m_Crowd.TryMakeChange(phase, out var change))
                    {
                        return false;
                    }

                    if (change.Profit > 0)
                    {
                        // Short change nobody noticed is clean pocket money from a legal job.
                        SharedWalletNetwork.Current?.Wallet?.AddClean(change.Profit);
                    }

                    SendResult(clientId, PreShowTexts.ChangeResultLine(change));
                    if (change.Noticed)
                    {
                        Shouted?.Invoke(clientId, PreShowTexts.NoticedShout);
                    }

                    return true;

                case PreShowRole.Barker:
                    var hit = BarkerShout.Judge(phase / 255f, BeatClock);
                    if (m_Crowd.TryShout(hit))
                    {
                        Shouted?.Invoke(clientId, PreShowTexts.Shouts(shout));
                        SendResult(clientId, PreShowTexts.ShoutResult(hit));
                        return true;
                    }

                    return false;

                case PreShowRole.Kiosk:
                    var lei = m_Crowd.TrySellSnack();
                    if (lei > 0)
                    {
                        // Snack money is clean: it is a legal stall.
                        var wallet = SharedWalletNetwork.Current != null ? SharedWalletNetwork.Current.Wallet : null;
                        wallet?.AddClean(lei);
                        return true;
                    }

                    return false;

                case PreShowRole.Helper:
                    var careHit = BarkerShout.Judge(phase / 255f, BeatClock);
                    if (shout != m_Crowd.Prep)
                    {
                        SendResult(clientId, PreShowTexts.WrongTool(m_Crowd.Prep));
                        return false;
                    }

                    if (m_Crowd.TryCare(shout, careHit))
                    {
                        SendResult(clientId, PreShowTexts.CareResult(careHit));
                        return true;
                    }

                    return false;

                default:
                    return false;
            }
        }

        void OnShowFinished(ShowOutcome outcome)
        {
            // The helper's preparations count for the first show only.
            m_BonusSpent = true;
        }

        void Commit()
        {
            m_Dirty = false;
            m_NextSend = Time.unscaledTime + k_SendInterval;
            BroadcastState();
            Changed?.Invoke();
        }

        void OnServerStarted()
        {
            ResetAll();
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

            ResetAll();
            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_ResultMessage, ReceiveResult);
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
            if (m_NetworkManager != null && m_NetworkManager.IsServer && m_Roles.Leave(clientId))
            {
                Commit();
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            ResetAll();
            Changed?.Invoke();
        }

        void ResetAll()
        {
            IsActive = false;
            IsFinished = false;
            m_BonusSpent = false;
            m_AdmittedTaken = false;
            m_Crowd.Reset();
            m_Roles.Clear();
            m_Ledger.Clear();
            m_LastStealAt.Clear();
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
                messaging?.UnregisterNamedMessageHandler(k_ResultMessage);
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
            var size = 3 * sizeof(bool) + 6 * sizeof(byte) + sizeof(ushort) + PreShowRoles.JobCount * (sizeof(bool) + sizeof(ulong));
            var writer = new FastBufferWriter(size, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(IsActive);
                writer.WriteValueSafe(IsFinished);
                writer.WriteValueSafe(m_BonusSpent);
                writer.WriteValueSafe((byte)Mathf.Clamp(m_Crowd.Queue, 0, 255));
                writer.WriteValueSafe((byte)Mathf.Clamp(m_Crowd.Inside, 0, 255));
                writer.WriteValueSafe((byte)Mathf.Clamp(m_Crowd.SnacksSold, 0, 255));
                writer.WriteValueSafe((byte)Mathf.Clamp(m_Crowd.Prep, 0, 255));
                writer.WriteValueSafe((byte)Mathf.Clamp(Mathf.RoundToInt(m_Crowd.CareHype * 10f), 0, 255));
                writer.WriteValueSafe((byte)Mathf.Clamp(m_Crowd.NoticedCheats, 0, 255));
                writer.WriteValueSafe((ushort)Mathf.Clamp(m_Crowd.LeftTheLine, 0, ushort.MaxValue));
                for (var i = 1; i <= PreShowRoles.JobCount; i++)
                {
                    var taken = m_Roles.TryGetHolder((PreShowRole)i, out var holder);
                    writer.WriteValueSafe(taken);
                    writer.WriteValueSafe(taken ? holder : 0UL);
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
            reader.ReadValueSafe(out bool finished);
            reader.ReadValueSafe(out bool bonusSpent);
            reader.ReadValueSafe(out byte queue);
            reader.ReadValueSafe(out byte inside);
            reader.ReadValueSafe(out byte snacks);
            reader.ReadValueSafe(out byte prep);
            reader.ReadValueSafe(out byte careTenths);
            reader.ReadValueSafe(out byte noticed);
            reader.ReadValueSafe(out ushort left);
            m_Roles.Clear();
            for (var i = 1; i <= PreShowRoles.JobCount; i++)
            {
                reader.ReadValueSafe(out bool taken);
                reader.ReadValueSafe(out ulong holder);
                if (taken)
                {
                    m_Roles.TryTake(holder, (PreShowRole)i);
                }
            }

            IsActive = active;
            IsFinished = finished;
            m_BonusSpent = bonusSpent;
            m_Crowd.SetState(queue, inside, snacks, prep, careTenths, noticed, left);
            Changed?.Invoke();
        }
    }
}
