using System;
using CircusGame.Bootstrap;
using CircusGame.DayNight;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Intro
{
    /// <summary>
    /// Runs the first-day intro (issue #4) during a session. Only the host has the authoritative
    /// <see cref="IntroScript"/>: it confirms events (a player is near Stefan, a player pressed E next to her, the
    /// night fell, a player reached the tent or a back room station) and sends the new step to every client as a named
    /// message. Clients only send "I pressed E" and can't change the intro otherwise; the host can skip it (F10, or
    /// <c>-skipintro</c> on the command line). A late joiner gets the current step when they connect.
    /// Like the other systems it needs no NetworkObject; <see cref="IntroInstaller"/> adds it after the scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Intro.State";
        const string k_TalkMessage = "CircusGame.Intro.Talk";

        NetworkManager m_NetworkManager;
        DayNightCycle m_Cycle;
        IntroScript m_Script;
        InputAction m_Talk;
        InputAction m_Skip;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;
        float m_LastTalkTime = -100f;

        /// <summary>The intro in the running scene, for the HUD and for <c>CrewView</c>.</summary>
        public static IntroNetwork Current { get; private set; }

        /// <summary>The intro as this machine knows it, or null before the host's first message.</summary>
        public IntroScript Script => m_Script;

        /// <summary>True while an intro is running that this machine should show.</summary>
        public bool IsRunning => m_Script != null && m_Script.IsActive;

        /// <summary>True on the host.</summary>
        public bool IsAuthority => m_NetworkManager != null && m_NetworkManager.IsServer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;

            // Made in code like the other keys, so the shared .inputactions asset stays untouched.
            m_Talk = new InputAction("IntroTalk", InputActionType.Button);
            m_Talk.AddBinding("<Keyboard>/e");
            m_Talk.AddBinding("<Gamepad>/buttonNorth");
            m_Talk.Enable();

            m_Skip = new InputAction("IntroSkip", InputActionType.Button);
            m_Skip.AddBinding("<Keyboard>/f10");
            m_Skip.Enable();
        }

        /// <summary>Hooks the intro to the session's network manager. Call once, right after adding the component.</summary>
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

            if (m_Cycle != null)
            {
                m_Cycle.PhaseChanged -= OnPhaseChanged;
            }

            m_Talk?.Dispose();
            m_Skip?.Dispose();

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// Where the intro wants Stefan to stand, if it does (by the truck, or in the back room during the tour).
        /// <c>CrewView</c> uses it instead of her bunk, so there is no second Stefan.
        /// </summary>
        public bool TryGetStefanSpot(out Vector3 position, out float yawDegrees)
        {
            position = default;
            yawDegrees = 0f;
            if (!IsRunning || m_Script.StefanSpot == IntroLocation.None)
            {
                return false;
            }

            position = IntroLocations.PositionOf(m_Script.StefanSpot);
            var local = FirstPersonPlayer.Local;
            if (local != null)
            {
                var toPlayer = local.transform.position - position;
                yawDegrees = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
            }

            return true;
        }

        /// <summary>True when the local player stands close enough to Stefan to talk to her.</summary>
        public bool LocalPlayerCanTalk()
        {
            var local = FirstPersonPlayer.Local;
            return IsRunning && m_Script.WaitsForTalk && local != null
                && IntroLocations.FlatDistance(local.transform.position, IntroLocations.StefanByTruck) <= IntroTuning.TalkRadius;
        }

        /// <summary>Host only: skips the whole intro for everyone.</summary>
        public void SkipForEveryone()
        {
            if (!IsAuthority || m_Script == null)
            {
                return;
            }

            if (m_Script.Skip())
            {
                BroadcastState();
            }
        }

        void Update()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || m_Script == null)
            {
                return;
            }

            HookCycle();

            if (m_Skip.WasPressedThisFrame() && IsAuthority)
            {
                SkipForEveryone();
            }

            if (!m_Script.IsActive)
            {
                return;
            }

            if (m_Talk.WasPressedThisFrame() && LocalPlayerCanTalk())
            {
                RequestTalk();
            }

            if (IsAuthority)
            {
                ServerUpdate(Time.deltaTime);
            }
        }

        void HookCycle()
        {
            var cycle = DayNightCycle.Current;
            if (cycle == m_Cycle)
            {
                return;
            }

            if (m_Cycle != null)
            {
                m_Cycle.PhaseChanged -= OnPhaseChanged;
            }

            m_Cycle = cycle;
            if (m_Cycle != null)
            {
                m_Cycle.PhaseChanged += OnPhaseChanged;
            }
        }

        void ServerUpdate(float deltaTime)
        {
            var changed = m_Script.Tick(deltaTime);

            switch (m_Script.Step)
            {
                case IntroStep.Arrive:
                    if (AnyPlayerNear(IntroLocation.StefanTruck))
                    {
                        changed |= m_Script.PlayerNearStefan();
                    }

                    break;
                case IntroStep.GoToTent:
                    if (AnyPlayerNear(IntroLocation.TentPrepRoom))
                    {
                        changed |= m_Script.PlayerReachedTent();
                    }

                    break;
                case IntroStep.BackRoomTour:
                    var target = m_Script.CurrentLine.Where;
                    if (target != IntroLocation.None && AnyPlayerNear(target))
                    {
                        changed |= m_Script.PlayerReachedStation(target);
                    }

                    break;
            }

            if (changed)
            {
                BroadcastState();
            }
        }

        bool AnyPlayerNear(IntroLocation location)
        {
            var spot = IntroLocations.PositionOf(location);
            var radius = IntroLocations.RadiusOf(location);
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && IntroLocations.FlatDistance(player.transform.position, spot) <= radius)
                {
                    return true;
                }
            }

            return false;
        }

        void OnPhaseChanged(DayNightState state)
        {
            if (!IsAuthority || m_Script == null)
            {
                return;
            }

            if (m_Script.PhaseChanged(state.DayNumber, state.IsNight))
            {
                BroadcastState();
            }
        }

        void RequestTalk()
        {
            if (IsAuthority)
            {
                ServerTalk(m_NetworkManager.LocalClientId);
                return;
            }

            var writer = new FastBufferWriter(1, Allocator.Temp);
            using (writer)
            {
                writer.WriteByteSafe(0);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_TalkMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ServerTalk(ulong clientId)
        {
            if (m_Script == null || !m_Script.WaitsForTalk || Time.unscaledTime - m_LastTalkTime < IntroTuning.TalkCooldownSeconds)
            {
                return;
            }

            // The host decides from where the sender really stands, never from what the client says.
            var close = false;
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && player.OwnerClientId == clientId
                    && IntroLocations.FlatDistance(player.transform.position, IntroLocations.StefanByTruck) <= IntroTuning.TalkRadius)
                {
                    close = true;
                    break;
                }
            }

            if (close && m_Script.Talk())
            {
                m_LastTalkTime = Time.unscaledTime;
                BroadcastState();
            }
        }

        void ReceiveTalk(ulong senderClientId, FastBufferReader reader)
        {
            if (m_NetworkManager.IsServer)
            {
                ServerTalk(senderClientId);
            }
        }

        void OnServerStarted()
        {
            // A new session is a new game, so it always starts with the intro unless -skipintro was given.
            var skip = LaunchOptions.Parse(Environment.GetCommandLineArgs()).SkipIntro;
            m_Script = new IntroScript(skip);

            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_TalkMessage, ReceiveTalk);
                m_ServerHandlerRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to tell us which step the crew is at.
            m_Script = null;
            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && m_Script != null && clientId != NetworkManager.ServerClientId)
            {
                SendStateTo(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Script = null;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_TalkMessage);
            }

            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }

        void BroadcastState()
        {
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
            var writer = new FastBufferWriter(sizeof(int) * 2, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((int)m_Script.Step);
                writer.WriteValueSafe(m_Script.LineIndex);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            // Only the host's word counts.
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int step);
            reader.ReadValueSafe(out int line);
            m_Script ??= new IntroScript();
            m_Script.Restore(step, line);
        }
    }
}
