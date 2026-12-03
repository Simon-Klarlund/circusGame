using System;
using CircusGame.Police;
using CircusGame.UI;
using CircusGame.Vehicles;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Travel
{
    /// <summary>
    /// The road trip between two towns (issue #80, K3). The server owns the trip (<see cref="RoadTrip"/>): it moves the
    /// truck and everyone seated on it to the grey-box road (<see cref="RoadTripLevel"/>), measures how far the truck
    /// has driven, puts anyone who got out back on the truck (VJ-3) and ends the trip with a callback (the Braila
    /// progress then shows the demo end). Clients get the phase, time and distance as a named message and show the
    /// cutscene and captions in <see cref="RoadTripHud"/>. Only the host can start it and skip the cutscene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoadTripNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Travel.State";

        readonly RoadTrip m_Trip = new RoadTrip();
        readonly RoadTripRiders m_Riders = new RoadTripRiders();

        NetworkManager m_NetworkManager;
        bool m_ClientHandlerRegistered;
        InputAction m_Skip;

        // Server bookkeeping.
        Action m_OnFinished;
        Vector3 m_HomePosition;
        float m_HomeYaw;
        float m_SettleSeconds;
        float m_BroadcastTimer;

        // Local notice (a refusal), shown by the HUD.
        string m_Notice;
        float m_NoticeUntil;

        /// <summary>The road trip in the running scene, for the HUD.</summary>
        public static RoadTripNetwork Current { get; private set; }

        /// <summary>The trip state. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public RoadTrip Trip => m_Trip;

        /// <summary>True on the host.</summary>
        public bool IsHost => m_NetworkManager != null && m_NetworkManager.IsListening && m_NetworkManager.IsServer;

        /// <summary>The current notice line (English), or null when none is showing.</summary>
        public string Notice => m_Notice != null && Time.time < m_NoticeUntil ? m_Notice : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
            m_Trip.PhaseChanged += OnPhaseChanged;

            // Made in code like the intro's keys, so the shared .inputactions asset stays untouched.
            m_Skip = new InputAction("RoadTripSkip", InputActionType.Button);
            m_Skip.AddBinding("<Keyboard>/enter");
            m_Skip.Enable();
        }

        /// <summary>Hooks the trip to the session's network manager. Call once, right after adding the component.</summary>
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
                UnregisterHandlers();
            }

            m_Trip.PhaseChanged -= OnPhaseChanged;
            m_Skip?.Dispose();
            TruckController.DriveLocked = false;

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// Host only: starts the road trip if every player sits in the truck (VJ-2). <paramref name="onFinished"/> runs
        /// on the server when the trip is over. On a refusal the host sees why in the HUD and nothing starts.
        /// </summary>
        public bool TryBegin(Action onFinished)
        {
            if (!IsHost)
            {
                return false;
            }

            var truck = TruckController.Current;
            if (truck == null || !truck.IsSpawned)
            {
                ShowNotice("The truck isn't ready yet.");
                return false;
            }

            var result = m_Trip.IsRunning ? RoadTripStartResult.AlreadyRunning : CheckCrew(truck);
            if (result != RoadTripStartResult.Ok)
            {
                ShowNotice(RoadTripCaptions.RefusalText(result));
                Debug.Log($"[RoadTrip] Start refused: {result}.");
                return false;
            }

            m_OnFinished = onFinished;
            m_HomePosition = truck.transform.position;
            m_HomeYaw = truck.transform.eulerAngles.y;
            m_Riders.Clear();
            Debug.Log($"[RoadTrip] Starting the road trip (RoadTrip.Enabled = {RoadTrip.Enabled}), home pose {m_HomePosition}.");
            return m_Trip.Begin();
        }

        /// <summary>
        /// Host only: the arrival in Braila at the start of a new game (CH-3). Seats everyone in the truck (the host at the
        /// wheel, then the cab passenger, then the bed), moves it to the road into town and plays the city cutscene; the
        /// crew then drives in, and when the trip is over the truck stands at the circus lot where it started.
        /// <paramref name="onFinished"/> runs on the server at the end.
        /// </summary>
        public bool TryBeginArrival(Action onFinished)
        {
            var truck = TruckController.Current;
            if (!IsHost || m_Trip.IsRunning || truck == null || !truck.IsSpawned)
            {
                return false;
            }

            m_OnFinished = onFinished;
            m_HomePosition = truck.transform.position;
            m_HomeYaw = truck.transform.eulerAngles.y;
            m_Riders.Clear();

            // The host first, so the host gets the wheel; anyone already seated keeps their seat.
            truck.TryForceSeat(NetworkManager.ServerClientId);
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (!PoliceJail.IsJailed(clientId))
                {
                    truck.TryForceSeat(clientId);
                }
            }

            MoveTruck(truck, true);
            Debug.Log($"[RoadTrip] Starting the arrival in Braila, lot pose {m_HomePosition}.");
            return m_Trip.BeginArrival();
        }

        RoadTripStartResult CheckCrew(TruckController truck)
        {
            var connected = 0;
            var seated = 0;
            var jailed = 0;
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                connected++;
                if (truck.SeatOf(clientId) >= 0)
                {
                    seated++;
                }

                if (PoliceJail.IsJailed(clientId))
                {
                    jailed++;
                }
            }

            var hasDriver = false;
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                hasDriver |= truck.IsDriver(clientId);
            }

            return RoadTrip.CheckStart(connected, seated, hasDriver, jailed);
        }

        void ShowNotice(string text)
        {
            m_Notice = text;
            m_NoticeUntil = Time.time + RoadTripTuning.NoticeSeconds;
        }

        void Update()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                return;
            }

            if (!m_NetworkManager.IsServer)
            {
                m_Trip.AdvanceClockOnly(Time.deltaTime);
                return;
            }

            if (!m_Trip.IsRunning)
            {
                return;
            }

            var truck = TruckController.Current;
            if (truck == null || !truck.IsSpawned)
            {
                return;
            }

            PullBackStragglers(truck, Time.deltaTime, RoadTripRiders.MayHopOff(m_Trip.Phase));

            if (m_Skip.WasPressedThisFrame() && m_Trip.SkipCutscene())
            {
                Debug.Log("[RoadTrip] The host skipped the cutscene.");
            }

            var meters = 0f;
            m_SettleSeconds = Mathf.Max(0f, m_SettleSeconds - Time.deltaTime);
            if (m_Trip.IsDriving && m_SettleSeconds <= 0f)
            {
                var arriving = m_Trip.Phase == RoadTripPhase.Arriving;
                if (!RoadTripLevel.TryMeasure(arriving, truck.transform.position, out meters))
                {
                    meters = 0f;
                }
            }

            m_Trip.Tick(Time.deltaTime, meters);

            m_BroadcastTimer -= Time.deltaTime;
            if (m_BroadcastTimer <= 0f)
            {
                m_BroadcastTimer = RoadTripTuning.BroadcastSeconds;
                BroadcastState();
            }
        }

        /// <summary>
        /// VJ-3: anyone who stays out of the truck longer than the grace time is put back on it, except while driving
        /// (AR-4d: hop off and stay off). Before the truck is teleported, <paramref name="seatAll"/> puts everyone left
        /// behind back on it, so they come along.
        /// </summary>
        void PullBackStragglers(TruckController truck, float deltaSeconds, bool mayHopOff, bool seatAll = false)
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                // A jailed player sits in the cell and can't be on the truck; the start check refuses a trip with one.
                var seated = truck.SeatOf(clientId) >= 0 || PoliceJail.IsJailed(clientId);
                if ((m_Riders.Report(clientId, seated, deltaSeconds, mayHopOff) || (seatAll && !seated)) && truck.TryForceSeat(clientId))
                {
                    Debug.Log($"[RoadTrip] Client {clientId} left the truck during the trip and was put back on it.");
                }
            }
        }

        /// <summary>Runs on every machine when the phase changes: the truck lock, the fade, and (server) the moves.</summary>
        void OnPhaseChanged(RoadTripPhase phase)
        {
            TruckController.DriveLocked = phase == RoadTripPhase.Cutscene || phase == RoadTripPhase.Arrived;
            // Fade only over a cut: the arrival in Braila ends where the truck stopped, in front of the town (CH-4c).
            if (phase != RoadTripPhase.Arrived && !(phase == RoadTripPhase.Finished && m_Trip.IsArrival))
            {
                LoadingScreen.Flash(0.4f);
            }

            if (m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                return;
            }

            var truck = TruckController.Current;
            switch (phase)
            {
                case RoadTripPhase.Leaving:
                    MoveTruck(truck, false);
                    break;
                case RoadTripPhase.Arriving:
                    MoveTruck(truck, true);
                    break;
                case RoadTripPhase.Finished:
                    // The demo end says "Bliv i Braila lidt endnu", so the crew is taken home before it shows (VJ-6).
                    // The arrival (CH-3, CH-4c, #496) is already in Braila's streets: the truck stays put and the crew
                    // drives through the lot's gate to the parking field themselves.
                    if (truck != null && truck.IsSpawned)
                    {
                        PullBackStragglers(truck, 0f, false, true);
                        if (!m_Trip.IsArrival)
                        {
                            truck.TeleportTo(m_HomePosition, m_HomeYaw);
                        }
                    }

                    m_SettleSeconds = RoadTripTuning.SettleSeconds;
                    var callback = m_OnFinished;
                    m_OnFinished = null;
                    callback?.Invoke();
                    break;
            }

            Debug.Log($"[RoadTrip] Phase {phase}.");
            BroadcastState();
        }

        void MoveTruck(TruckController truck, bool arriving)
        {
            m_SettleSeconds = RoadTripTuning.SettleSeconds;
            if (truck != null && truck.IsSpawned)
            {
                PullBackStragglers(truck, 0f, false, true);
                truck.TeleportTo(RoadTripLevel.StartPosition(arriving), RoadTripLevel.StartYaw(arriving));
            }
        }

        void OnServerStarted()
        {
            m_Trip.Reset();
            m_Riders.Clear();
            m_OnFinished = null;
            TruckController.DriveLocked = false;
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_Trip.Reset();
            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            // A player who joins during the trip gets the phase, and is put on the truck like anyone else outside it.
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId && m_Trip.IsRunning)
            {
                SendState(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Trip.Reset();
            m_OnFinished = null;
            TruckController.DriveLocked = false;
        }

        void BroadcastState()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                }
            }
        }

        void SendState(ulong clientId)
        {
            var writer = new FastBufferWriter(16, Unity.Collections.Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)m_Trip.Phase);
                writer.WriteValueSafe(m_Trip.PhaseSeconds);
                writer.WriteValueSafe(m_Trip.Meters);
                writer.WriteValueSafe(m_Trip.IsArrival);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte phase);
            reader.ReadValueSafe(out float seconds);
            reader.ReadValueSafe(out float meters);
            reader.ReadValueSafe(out bool isArrival);
            m_Trip.SetState((RoadTripPhase)phase, seconds, meters, isArrival);
        }

        void UnregisterHandlers()
        {
            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                m_NetworkManager?.CustomMessagingManager?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }
    }
}
