using System;
using CircusGame.Bootstrap;
using CircusGame.Economy;
using CircusGame.Intro;
using CircusGame.Lobby;
using CircusGame.Player;
using CircusGame.Travel;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Hire
{
    /// <summary>
    /// The scene where Stefan Lazar turns up on the empty lot (LOT-1, LOT-3) over the network. A new game from the
    /// lobby (not <c>-skipintro</c>) locks the phones and replaces the old first-day intro; when the drive into town is
    /// over Stefan walks in with her sign, one player hires her with E, and she hands everyone a phone. The host owns the
    /// <see cref="StefanHire"/> and sends phase and seconds as a named message; clients only send "hire". Sessions that
    /// skip the lobby start with everything open, like before. <see cref="HireInstaller"/> adds it after the scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HireNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Hire.State";
        const string k_HireMessage = "CircusGame.Hire.Hire";
        const byte k_RequestHire = 1;
        const byte k_RequestPayRent = 2;

        readonly StefanHire m_Hire = new StefanHire();
        readonly LandlordRent m_Rent = new LandlordRent();
        NetworkManager m_NetworkManager;
        LobbyNetwork m_Lobby;
        Vector3 m_LastTruckPosition;
        float m_ParkedSeconds;
        bool m_ServerHandler;
        bool m_ClientHandler;

        public static HireNetwork Current { get; private set; }

        public StefanHire Hire => m_Hire;
        public LandlordRent Rent => m_Rent;
        public bool IsOnline => m_NetworkManager != null && m_NetworkManager.IsListening;
        public bool IsHost => IsOnline && m_NetworkManager.IsServer;

        /// <summary>True when the phone can be opened: no hire scene, or Stefan has handed them out.</summary>
        public static bool PhonesUnlocked => Current == null || !Current.IsOnline || Current.m_Hire.PhonesUnlocked;

        /// <summary>True when the lot's crates may be handled: no hire scene, or Stefan is hired and the rent paid (LOT-4).</summary>
        public static bool LotOpen => Current == null || !Current.IsOnline || Current.m_Hire.Phase == HirePhase.Off
            || (Current.m_Hire.IsHired && !Current.m_Rent.IsOwed);

        /// <summary>Raised on every machine when the rent has been paid.</summary>
        public event Action RentPaid;

        /// <summary>Raised on every machine when the phase changes.</summary>
        public event Action<HirePhase> PhaseChanged;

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

        HirePhase m_SeenPhase;
        float m_HiredAt = -100f;
        float m_DoneAt = -100f;
        const float k_WalkOffSeconds = 8f;

        void Update()
        {
            HookLobby();
            WatchHired();

            if (IsHost)
            {
                TickHost(Time.deltaTime);
            }
            else if (IsOnline)
            {
                // Clients extrapolate the walk and handout from the last state the host sent.
                var before = m_Hire.Phase;
                m_Hire.Tick(Time.deltaTime);
                if (m_Hire.Phase != before)
                {
                    PhaseChanged?.Invoke(m_Hire.Phase);
                }
            }
        }

        /// <summary>POL-27: every machine sees the phase go Waiting to Handout, so each one plays Stefan's hop and cheer itself, with no new message.</summary>
        void WatchHired()
        {
            var phase = m_Hire.Phase;
            if (phase == HirePhase.Handout && m_SeenPhase == HirePhase.Waiting)
            {
                m_HiredAt = Time.time;
                if (TryGetStefanSpot(out var spot, out _))
                {
                    AudioSource.PlayClipAtPoint(CircusGame.Audio.HireSounds.Cheer, spot + Vector3.up, 1f);
                }
            }

            if (phase == HirePhase.Done && m_SeenPhase == HirePhase.Handout)
            {
                m_DoneAt = Time.time;
            }

            m_SeenPhase = phase;
        }

        /// <summary>Where Stefan stands now, for the crew view, or false when this scene doesn't place her (it is off or done).</summary>
        public bool TryGetStefanSpot(out Vector3 position, out float yawDegrees)
        {
            position = default;
            yawDegrees = 0f;
            if (IsOnline && m_Hire.Phase == HirePhase.Done && Time.time - m_DoneAt < k_WalkOffSeconds)
            {
                // The phones are out: she walks to her bunk instead of popping there (#473).
                var end = CircusGame.Night.CrewView.StefanRestSpot();
                position = Vector3.Lerp(HireSpots.Waiting, end, Mathf.SmoothStep(0f, 1f, (Time.time - m_DoneAt) / k_WalkOffSeconds));
                var ahead = end - HireSpots.Waiting;
                yawDegrees = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
                return true;
            }

            if (!IsOnline || !m_Hire.IsActive)
            {
                return false;
            }

            var progress = m_Hire.WalkProgress01;
            position = HireSpots.StefanAt(m_Hire.Phase, progress);
            if (m_Hire.Phase == HirePhase.Walking)
            {
                var ahead = HireSpots.StefanAt(m_Hire.Phase, Mathf.Min(1f, progress + 0.05f)) - position;
                yawDegrees = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            }
            else
            {
                var local = FirstPersonPlayer.Local;
                if (local != null)
                {
                    var toPlayer = local.transform.position - position;
                    yawDegrees = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
                }
            }

            position.y += HireFx.HopHeight(Time.time - m_HiredAt);
            return true;
        }

        /// <summary>True when the local player stands close enough to Stefan to hire her.</summary>
        public bool LocalPlayerCanHire()
        {
            var local = FirstPersonPlayer.Local;
            if (!IsOnline || !m_Hire.CanBeHired || local == null || local.IsSeated)
            {
                return false;
            }

            return IntroLocations.FlatDistance(local.transform.position, HireSpots.Waiting) <= HireTuning.HireReach;
        }

        /// <summary>Asks the host to hire her. Works on the host too.</summary>
        public void RequestHire() => Send(k_RequestHire);

        /// <summary>True when the local player stands close enough to the landlord to pay him.</summary>
        public bool LocalPlayerCanPayRent()
        {
            var local = FirstPersonPlayer.Local;
            return IsOnline && m_Rent.CanPay(m_Hire) && local != null && !local.IsSeated
                && IntroLocations.FlatDistance(local.transform.position, HireSpots.Landlord) <= HireTuning.LandlordReach;
        }

        /// <summary>Asks the host to pay the rent from the crew's wallet. Works on the host too.</summary>
        public void RequestPayRent() => Send(k_RequestPayRent);

        void Send(byte request)
        {
            if (!IsOnline)
            {
                return;
            }

            if (IsHost)
            {
                ServerRequest(m_NetworkManager.LocalClientId, request);
                return;
            }

            var writer = new FastBufferWriter(1, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(request);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_HireMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void HookLobby()
        {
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

            // Stefan's first meeting is this scene now (LOT-1), so the old Danish intro by her truck doesn't run.
            IntroNetwork.Current?.SkipForEveryone();
            m_Hire.Start();
            // The crew arrives broke: Viorel's envelope holds exactly the lot's rent (LOT-4b), so it costs Braila nothing.
            var wallet = SharedWalletNetwork.Current != null ? SharedWalletNetwork.Current.Wallet : null;
            if (wallet != null)
            {
                wallet.AddClean(HireTuning.RentLei);
                m_Rent.Start();
            }

            Broadcast();
            PhaseChanged?.Invoke(m_Hire.Phase);
        }

        void TickHost(float dt)
        {
            var phase = m_Hire.Phase;
            if (phase == HirePhase.Pending)
            {
                // Wait while the drive into town runs; without a drive she turns up at once.
                var trip = RoadTripNetwork.Current;
                if (trip == null || trip.Trip == null || !trip.Trip.IsRunning)
                {
                    // AR-7: Stefan only turns up once the truck stands still on the lot.
                    if (TruckParked(dt))
                    {
                        m_Hire.Begin();
                    }
                }
            }
            else
            {
                m_Hire.Tick(dt);
            }

            if (m_Hire.Phase != phase)
            {
                Broadcast();
                PhaseChanged?.Invoke(m_Hire.Phase);
            }
        }

        void ServerRequest(ulong clientId, byte request)
        {
            if (request == k_RequestHire)
            {
                ServerHire(clientId);
            }
            else if (request == k_RequestPayRent)
            {
                ServerPayRent(clientId);
            }
        }

        void ServerPayRent(ulong clientId)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            var wallet = SharedWalletNetwork.Current != null ? SharedWalletNetwork.Current.Wallet : null;
            if (player == null || player.IsSeated
                || IntroLocations.FlatDistance(player.transform.position, HireSpots.Landlord) > HireTuning.LandlordReach + 1f
                || !m_Rent.TryPay(m_Hire, wallet))
            {
                return;
            }

            Broadcast();
            RentPaid?.Invoke();
        }

        /// <summary>True after the truck has stood still in the marked parking field for a moment, or when there is no truck.</summary>
        bool TruckParked(float dt)
        {
            var truck = CircusGame.Vehicles.TruckController.Current;
            if (truck == null)
            {
                return true;
            }

            var position = truck.transform.position;
            var still = (position - m_LastTruckPosition).sqrMagnitude < 0.0004f;
            var near = ParkingZone.Contains(position.x, position.z, HireSpots.ParkZone.x, HireSpots.ParkZone.z, HireSpots.ParkZoneYaw);
            m_LastTruckPosition = position;
            m_ParkedSeconds = still && near ? m_ParkedSeconds + dt : 0f;
            return m_ParkedSeconds >= HireTuning.ParkSeconds;
        }

        void ServerHire(ulong clientId)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            if (!m_Hire.CanBeHired || player == null || player.IsSeated
                || IntroLocations.FlatDistance(player.transform.position, HireSpots.Waiting) > HireTuning.HireReach + 1f)
            {
                return;
            }

            if (m_Hire.TryHire())
            {
                Broadcast();
                PhaseChanged?.Invoke(m_Hire.Phase);
            }
        }

        void OnServerStarted()
        {
            m_Hire.Reset();
            m_Rent.Reset();
            if (!m_ServerHandler && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_HireMessage, (sender, reader) =>
                {
                    reader.ReadValueSafe(out byte request);
                    ServerRequest(sender, request);
                });
                m_ServerHandler = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_Hire.Reset();
            m_Rent.Reset();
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
            m_Hire.Reset();
            m_Rent.Reset();
        }

        void Unregister()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandler)
            {
                m_ServerHandler = false;
                messaging?.UnregisterNamedMessageHandler(k_HireMessage);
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
            var writer = new FastBufferWriter(sizeof(byte) + sizeof(float) + sizeof(bool), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)m_Hire.Phase);
                writer.WriteValueSafe(m_Hire.PhaseSeconds);
                writer.WriteValueSafe(m_Rent.IsOwed);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out byte phase);
            reader.ReadValueSafe(out float seconds);
            reader.ReadValueSafe(out bool rentOwed);
            var wasOwed = m_Rent.IsOwed;
            m_Rent.SetState(rentOwed);
            if (wasOwed && !rentOwed)
            {
                RentPaid?.Invoke();
            }

            var before = m_Hire.Phase;
            m_Hire.SetState(phase <= (byte)HirePhase.Done ? (HirePhase)phase : HirePhase.Off, seconds);
            if (m_Hire.Phase != before)
            {
                PhaseChanged?.Invoke(m_Hire.Phase);
            }
        }
    }
}
