using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.DayNight
{
    /// <summary>
    /// Runs the shared day/night cycle during a session and drives the sun light from it.
    /// The time of day is derived from Netcode's server time plus an offset that only the server sets, so every
    /// player sees the same day and phase without a NetworkObject in the scene. The server sends the offset to
    /// each client when it joins and again whenever it changes (when the night is skipped).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightCycle : MonoBehaviour
    {
        const string k_OffsetMessage = "CircusGame.DayNight.Offset";

        static readonly Color k_DuskColor = new Color(1f, 0.62f, 0.38f);
        static readonly Color k_MoonColor = new Color(0.55f, 0.65f, 1f);

        [Tooltip("Length of a day in real minutes (decision Q35: 20).")]
        [SerializeField] float m_DayMinutes = (float)(DayNightClock.DefaultDaySeconds / 60);

        [Tooltip("Length of a night in real minutes (decision Q35: 20).")]
        [SerializeField] float m_NightMinutes = (float)(DayNightClock.DefaultNightSeconds / 60);

        [Tooltip("Directional light used as sun and moon. Found automatically if left empty.")]
        [SerializeField] Light m_Sun;

        NetworkManager m_NetworkManager;
        DayNightClock m_Clock;
        double m_Offset;
        bool m_HasOffset;
        bool m_HandlerRegistered;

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

        /// <summary>True on the host, which decides when the night is skipped.</summary>
        public bool CanSkipNight => IsRunning && m_NetworkManager.IsServer && State.IsNight;

        /// <summary>Raised on every machine when the phase or the day number changes.</summary>
        public event Action<DayNightState> PhaseChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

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
                return;
            }

            var previous = State;
            State = m_Clock.Evaluate(m_NetworkManager.ServerTime.Time + m_Offset);
            if (State.Phase != previous.Phase || State.DayNumber != previous.DayNumber)
            {
                PhaseChanged?.Invoke(State);
            }

            ApplyLighting(State);
        }

        /// <summary>
        /// Sleeps through the rest of the night: jumps every player to the next morning.
        /// Only the server can do it, and only at night. Returns false otherwise.
        /// </summary>
        public bool TrySkipNight()
        {
            if (!CanSkipNight)
            {
                return false;
            }

            var skip = m_Clock.SecondsToSkipNight(m_NetworkManager.ServerTime.Time + m_Offset);
            if (skip <= 0)
            {
                return false;
            }

            m_Offset += skip;
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendOffset(clientId);
                }
            }

            return true;
        }

        void OnServerStarted()
        {
            // Day 1 starts the moment the host starts the session.
            m_Offset = -m_NetworkManager.ServerTime.Time;
            m_HasOffset = true;
            State = default;
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to tell us where in the cycle we are.
            m_HasOffset = false;
            State = default;
            RegisterHandler();
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId && m_HasOffset)
            {
                SendOffset(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandler();
            m_HasOffset = false;
            State = default;
            RestoreLighting();
        }

        void RegisterHandler()
        {
            if (m_HandlerRegistered || m_NetworkManager.CustomMessagingManager == null)
            {
                return;
            }

            m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_OffsetMessage, ReceiveOffset);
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
                m_NetworkManager.CustomMessagingManager.UnregisterNamedMessageHandler(k_OffsetMessage);
            }
        }

        void SendOffset(ulong clientId)
        {
            var writer = new FastBufferWriter(sizeof(double), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Offset);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_OffsetMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveOffset(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out double offset);
            m_Offset = offset;
            m_HasOffset = true;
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
                m_SunColor = m_Sun.color;
                m_SunYaw = m_SunRotation.eulerAngles.y;
            }
        }

        void ApplyLighting(DayNightState state)
        {
            if (m_Sun == null)
            {
                return;
            }

            // 0 at dawn/dusk, 1 at noon/midnight. The sun (or moon) crosses the sky once per phase.
            var progress = (float)state.PhaseProgress;
            var arc = Mathf.Sin(progress * Mathf.PI);
            var elevation = Mathf.Lerp(4f, state.IsNight ? 35f : 60f, arc);
            var heading = Mathf.Lerp(-80f, 80f, progress);
            m_Sun.transform.rotation = Quaternion.Euler(elevation, m_SunYaw + heading, 0f);

            if (state.IsNight)
            {
                m_Sun.color = k_MoonColor;
                m_Sun.intensity = m_SunIntensity * Mathf.Lerp(0.08f, 0.2f, arc);
                RenderSettings.ambientIntensity = m_AmbientIntensity * 0.35f;
            }
            else
            {
                m_Sun.color = Color.Lerp(k_DuskColor, m_SunColor, arc);
                m_Sun.intensity = m_SunIntensity * Mathf.Lerp(0.45f, 1f, arc);
                RenderSettings.ambientIntensity = m_AmbientIntensity * Mathf.Lerp(0.6f, 1f, arc);
            }
        }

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
