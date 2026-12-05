using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.DayNight
{
    /// <summary>
    /// Runs the shared day/night cycle during a session and drives the sun light from it.
    /// The time of day is derived from Netcode's server time plus an offset that only the server sets, so every
    /// player sees the same day and phase without a NetworkObject in the scene. The server sends the offset (and
    /// who is asleep) to each client when it joins and whenever it changes.
    /// At night every player can go to sleep; when all connected players sleep, the server skips to the next
    /// morning (decision Q35).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightCycle : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.DayNight.State";
        const string k_SleepMessage = "CircusGame.DayNight.Sleep";

        static readonly Color k_DuskColor = new Color(1f, 0.62f, 0.38f);
        static readonly Color k_MoonColor = new Color(0.55f, 0.65f, 1f);

        [Tooltip("Length of a day in real minutes (decision Q35: 20).")]
        [SerializeField] float m_DayMinutes = (float)(DayNightClock.DefaultDaySeconds / 60);

        [Tooltip("Length of a night in real minutes (decision Q35: 20).")]
        [SerializeField] float m_NightMinutes = (float)(DayNightClock.DefaultNightSeconds / 60);

        [Tooltip("Directional light used as sun and moon. Found automatically if left empty.")]
        [SerializeField] Light m_Sun;

        readonly SleepRoster m_Roster = new SleepRoster();
        readonly List<ulong> m_Connected = new List<ulong>();

        NetworkManager m_NetworkManager;
        DayNightClock m_Clock;
        double m_Offset;
        double m_HoldAtSecondsLeft;
        bool m_HasOffset;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;

        // Set while a client is disconnecting, because it may still be listed as connected during the callback.
        ulong? m_LeavingClientId;

        Quaternion m_SunRotation;
        float m_SunIntensity;
        Color m_SunColor;
        float m_AmbientIntensity;
        float m_SunYaw;

        /// <summary>The cycle in the running scene, for HUDs and other systems.</summary>
        public static DayNightCycle Current { get; private set; }

        /// <summary>True while in a session and the time of day is known on this machine.</summary>
        public bool IsRunning => m_HasOffset && m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>The state as of this frame. Only meaningful while <see cref="IsRunning"/>.</summary>
        public DayNightState State { get; private set; }

        /// <summary>True when the local player may go to sleep: only at night.</summary>
        public bool CanSleep => IsRunning && State.IsNight;

        /// <summary>True while the local player is asleep.</summary>
        public bool IsAsleep { get; private set; }

        /// <summary>How many players are asleep, as last reported by the server.</summary>
        public int PlayersAsleep { get; private set; }

        /// <summary>How many players are in the session, as last reported by the server.</summary>
        public int PlayerCount { get; private set; }

        /// <summary>Raised on every machine when the phase or the day number changes.</summary>
        public event Action<DayNightState> PhaseChanged;

        /// <summary>
        /// While offline (the main menu, MM-1), the scene is lit as this moment instead of the scene's own lighting, so
        /// the menu shows the circus at dusk. Set by the menu camera; ignored once a session runs.
        /// </summary>
        public static DayNightState? MenuPreview { get; set; }

        /// <summary>True when the scene shows a time of day: in a session, or the menu preview while offline.</summary>
        public bool HasLook => IsRunning || IsPreviewing;

        /// <summary>The time of day the scene shows: the session's, or the menu preview's. Only meaningful while <see cref="HasLook"/>.</summary>
        public DayNightState LookState => IsRunning ? State : MenuPreview ?? State;

        bool IsPreviewing => MenuPreview.HasValue && (m_NetworkManager == null || !m_NetworkManager.IsListening);

        bool m_PreviewLit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            MenuPreview = null;
        }

        void Awake()
        {
            Current = this;
            m_Clock = new DayNightClock(Math.Max(1.0, m_DayMinutes * 60.0), Math.Max(1.0, m_NightMinutes * 60.0));
            FindSun();
        }

        /// <summary>Hooks the cycle to the session's network manager. Call once, right after adding the component.</summary>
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

            RestoreLighting();

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            if (!IsRunning)
            {
                if (IsPreviewing)
                {
                    m_PreviewLit = true;
                    ApplyLighting(MenuPreview.Value);
                }
                else if (m_PreviewLit)
                {
                    m_PreviewLit = false;
                    RestoreLighting();
                }

                return;
            }

            m_PreviewLit = false;

            if (m_HoldAtSecondsLeft > 0 && m_NetworkManager.IsServer)
            {
                var back = m_Clock.SecondsToHoldDay(m_NetworkManager.ServerTime.Time + m_Offset, m_HoldAtSecondsLeft);
                if (back > 0)
                {
                    m_Offset -= back;
                    BroadcastState();
                }
            }

            var previous = State;
            State = m_Clock.Evaluate(m_NetworkManager.ServerTime.Time + m_Offset);
            if (State.Phase != previous.Phase || State.DayNumber != previous.DayNumber)
            {
                OnPhaseChanged();
                PhaseChanged?.Invoke(State);
            }

            ApplyLighting(State);
        }

        /// <summary>
        /// Server only (#379): keeps the day from ending while less than <paramref name="secondsLeft"/> is left in it; 0 lets
        /// time run again. Used while the first show of day 1 is pending.
        /// </summary>
        public void SetDayHold(double secondsLeft) => m_HoldAtSecondsLeft = secondsLeft;

        /// <summary>
        /// Puts the local player to sleep or wakes them up. Going to sleep only works at night.
        /// The server decides; on a client this sends the request and shows it right away.
        /// </summary>
        public void SetAsleep(bool asleep)
        {
            if (!IsRunning || (asleep && !State.IsNight) || asleep == IsAsleep)
            {
                return;
            }

            IsAsleep = asleep;
            if (m_NetworkManager.IsServer)
            {
                ServerSetAsleep(m_NetworkManager.LocalClientId, asleep);
                return;
            }

            var writer = new FastBufferWriter(sizeof(bool), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(asleep);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_SleepMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnPhaseChanged()
        {
            if (State.IsNight)
            {
                return;
            }

            // Morning: everyone wakes up, whether the night ran out or was slept away.
            IsAsleep = false;
            if (m_NetworkManager.IsServer && m_Roster.Count > 0)
            {
                m_Roster.Clear();
                BroadcastState();
            }
        }

        void ServerSetAsleep(ulong clientId, bool asleep)
        {
            if (asleep && !State.IsNight)
            {
                // Too late (the morning came while the request was on its way): tell the client it is awake.
                SendStateTo(clientId);
                return;
            }

            if (!m_Roster.Set(clientId, asleep))
            {
                return;
            }

            if (!TrySkipNightIfEveryoneSleeps())
            {
                BroadcastState();
            }
        }

        /// <summary>
        /// Server only. Puts the clock back to the first second of day 1 for everyone, so the time spent in the
        /// pre-game lobby (CH-2) doesn't eat into the first day. Returns false on a client or outside a session.
        /// </summary>
        public bool RestartDayOne()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || !m_NetworkManager.IsServer)
            {
                return false;
            }

            m_Offset = -m_NetworkManager.ServerTime.Time;
            m_HasOffset = true;
            m_Roster.Clear();
            IsAsleep = false;
            BroadcastState();
            return true;
        }

        /// <summary>Server only (photo tour): jumps everyone to <paramref name="progress"/> (0 dawn, 1 dusk) of day 1.</summary>
        public bool JumpToDayOne(double progress)
        {
            if (!RestartDayOne())
            {
                return false;
            }

            m_Offset += progress * m_Clock.DaySeconds;
            BroadcastState();
            return true;
        }

        /// <summary>Server only. Jumps everyone to the next morning once all connected players sleep.</summary>
        bool TrySkipNightIfEveryoneSleeps()
        {
            if (!State.IsNight || !m_Roster.EveryoneAsleep(ConnectedPlayers()))
            {
                return false;
            }

            var skip = m_Clock.SecondsToSkipNight(m_NetworkManager.ServerTime.Time + m_Offset);
            if (skip <= 0)
            {
                return false;
            }

            m_Offset += skip;
            m_Roster.Clear();
            IsAsleep = false;
            BroadcastState();
            return true;
        }

        void OnServerStarted()
        {
            // Day 1 starts the moment the host starts the session.
            m_Offset = -m_NetworkManager.ServerTime.Time;
            m_HasOffset = true;
            ResetSessionState();

            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_SleepMessage, ReceiveSleep);
                m_ServerHandlerRegistered = true;
            }

            UpdateLocalCounts();
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to tell us where in the cycle we are.
            m_HasOffset = false;
            ResetSessionState();

            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && m_HasOffset)
            {
                // Everyone needs the new player count; the new player also needs the clock.
                BroadcastState();
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (!m_NetworkManager.IsServer || clientId == NetworkManager.ServerClientId || !m_HasOffset)
            {
                return;
            }

            m_Roster.Remove(clientId);

            // The client may still be listed as connected during this callback, so leave it out by hand.
            m_LeavingClientId = clientId;
            try
            {
                // The one who left may have been the last player awake.
                if (!TrySkipNightIfEveryoneSleeps())
                {
                    BroadcastState();
                }
            }
            finally
            {
                m_LeavingClientId = null;
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_HasOffset = false;
            ResetSessionState();
            RestoreLighting();
        }

        void ResetSessionState()
        {
            State = default;
            m_HoldAtSecondsLeft = 0;
            IsAsleep = false;
            PlayersAsleep = 0;
            PlayerCount = 0;
            m_Roster.Clear();
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_SleepMessage);
            }

            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }

        IReadOnlyList<ulong> ConnectedPlayers()
        {
            m_Connected.Clear();
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != m_LeavingClientId)
                {
                    m_Connected.Add(clientId);
                }
            }

            return m_Connected;
        }

        void UpdateLocalCounts()
        {
            var players = ConnectedPlayers();
            PlayersAsleep = m_Roster.CountAsleep(players);
            PlayerCount = players.Count;
            IsAsleep = m_Roster.IsAsleep(m_NetworkManager.LocalClientId);
        }

        void BroadcastState()
        {
            UpdateLocalCounts();
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId && clientId != m_LeavingClientId)
                {
                    SendStateTo(clientId);
                }
            }
        }

        void SendStateTo(ulong clientId)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                UpdateLocalCounts();
                return;
            }

            var writer = new FastBufferWriter(sizeof(double) + sizeof(int) * 2 + sizeof(bool), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Offset);
                writer.WriteValueSafe(PlayersAsleep);
                writer.WriteValueSafe(PlayerCount);
                writer.WriteValueSafe(m_Roster.IsAsleep(clientId));
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out double offset);
            reader.ReadValueSafe(out int asleep);
            reader.ReadValueSafe(out int players);
            reader.ReadValueSafe(out bool youAreAsleep);
            m_Offset = offset;
            m_HasOffset = true;
            PlayersAsleep = asleep;
            PlayerCount = players;
            IsAsleep = youAreAsleep;
        }

        void ReceiveSleep(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || !m_HasOffset)
            {
                return;
            }

            reader.ReadValueSafe(out bool asleep);
            ServerSetAsleep(senderClientId, asleep);
        }

        void FindSun()
        {
            if (m_Sun == null)
            {
                m_Sun = RenderSettings.sun;
            }

            if (m_Sun == null)
            {
                foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (light.type == LightType.Directional)
                    {
                        m_Sun = light;
                        break;
                    }
                }
            }

            m_AmbientIntensity = RenderSettings.ambientIntensity;
            if (m_Sun != null)
            {
                m_SunRotation = m_Sun.transform.rotation;
                m_SunIntensity = m_Sun.intensity;
                m_SunColor = Color.Lerp(m_Sun.color, new Color(1f, 0.93f, 0.8f), 0.7f); // warm sun; the grade cools the shadows
                m_SunYaw = m_SunRotation.eulerAngles.y;
            }
        }

        void ApplyLighting(DayNightState state)
        {
            if (m_Sun == null)
            {
                return;
            }

            // One continuous path for sun and moon (SunPath), so nothing jumps at dusk or dawn.
            var path = SunPath.For(state);
            m_Sun.transform.rotation = Quaternion.Euler(path.Elevation, m_SunYaw + path.Heading, 0f);
            var sunColour = Color.Lerp(k_DuskColor, m_SunColor, path.DayArc);
            m_Sun.color = Color.Lerp(sunColour, k_MoonColor, path.MoonBlend);
            m_Sun.intensity = m_SunIntensity * path.Intensity;
            RenderSettings.ambientIntensity = m_AmbientIntensity * path.Ambient * Mathf.Lerp(k_DayAmbientBoost, 1f, path.MoonBlend);
        }

        // The day sky's ambient probe is only about 0.22 against a sun of about 2 (photo tour log), so every wall turned from the sun was
        // nearly black (#527). By night the moon and the night sky keep their own tuned balance.
        const float k_DayAmbientBoost = 2.2f;

        void RestoreLighting()
        {
            RenderSettings.ambientIntensity = m_AmbientIntensity;
            if (m_Sun == null)
            {
                return;
            }

            m_Sun.transform.rotation = m_SunRotation;
            m_Sun.intensity = m_SunIntensity;
            m_Sun.color = m_SunColor;
        }
    }
}
