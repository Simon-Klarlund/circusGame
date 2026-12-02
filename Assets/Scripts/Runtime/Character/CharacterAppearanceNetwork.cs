using System;
using System.Collections.Generic;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// Shares every player's look. Each player picks their own <see cref="CharacterAppearance"/> in the wardrobe and
    /// sends it to the host; the host keeps one look per client, adds the <see cref="SicknessState"/> that only it
    /// decides, and sends both to everyone (also to players who join later). Puts a <see cref="CharacterAvatar"/>
    /// on each spawned player and keeps it up to date.
    /// Uses named messages instead of a NetworkObject, like the day/night cycle, so the player prefab is unchanged.
    /// Face tattoos (#55) are the one part of a look the owner can't choose: the host keeps a <see cref="FaceTattooLedger"/>,
    /// strips any tattoo a player isn't allowed, and gives new ones through <see cref="ServerGrantFaceTattoo"/>.
    /// The local look is saved in PlayerPrefs, so you keep your face between sessions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAppearanceNetwork : MonoBehaviour
    {
        const string k_SubmitMessage = "CircusGame.Character.Submit";
        const string k_LookMessage = "CircusGame.Character.Look";
        const string k_TestSicknessMessage = "CircusGame.Character.TestSickness";
        const string k_PrefsKey = "CircusGame.Character.Appearance";
        const float k_SendInterval = 0.15f;

        readonly Dictionary<ulong, CharacterAppearance> m_Appearances = new Dictionary<ulong, CharacterAppearance>();
        readonly Dictionary<ulong, SicknessState> m_Sickness = new Dictionary<ulong, SicknessState>();

        // Server only: the two layers that make up m_Sickness. The triggered layer comes from the AD3 rules
        // (SicknessDirector), the test layer from the wardrobe's test sliders; players see the stronger of each.
        readonly Dictionary<ulong, SicknessState> m_TriggeredSickness = new Dictionary<ulong, SicknessState>();
        readonly Dictionary<ulong, SicknessState> m_TestLayer = new Dictionary<ulong, SicknessState>();

        // Server only: which face tattoo each player may wear (#55).
        readonly FaceTattooLedger m_Tattoos = new FaceTattooLedger();

        NetworkManager m_NetworkManager;
        bool m_ServerHandlersRegistered;
        bool m_ClientHandlerRegistered;
        bool m_SubmitPending;
        float m_NextSendTime;
        bool m_TestPending;
        SicknessState m_TestSickness;

        /// <summary>The component in the running scene, for the wardrobe and for game systems.</summary>
        public static CharacterAppearanceNetwork Current { get; private set; }

        /// <summary>
        /// While true, any player can try sickness effects on themselves from the wardrobe (the host still applies
        /// them). For testing only: the AD3 triggers exist now (SicknessDirector), so it is on in the Editor and
        /// development builds and off in release builds, where a client could otherwise make itself sick at will.
        /// </summary>
        // Lazy: Unity forbids Debug.isDebugBuild in a static initializer, which runs mid-deserialization after a reload in play mode.
        public static bool AllowSicknessTesting
        {
            get => s_AllowSicknessTesting ??= Debug.isDebugBuild;
            set => s_AllowSicknessTesting = value;
        }

        static bool? s_AllowSicknessTesting;

        /// <summary>The look the local player picked in the wardrobe.</summary>
        public CharacterAppearance LocalAppearance { get; private set; } = CharacterAppearance.Default;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            s_AllowSicknessTesting = null;
        }

        void Awake()
        {
            Current = this;
            if (CharacterAppearance.TryDeserialize(PlayerPrefs.GetString(k_PrefsKey, string.Empty), out var saved))
            {
                LocalAppearance = saved;
            }
        }

        /// <summary>Hooks into the session's network manager. Call once, right after adding the component.</summary>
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

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// Changes the local player's look: shown at once on this machine and sent to everyone shortly after.
        /// </summary>
        public void SetLocalAppearance(CharacterAppearance appearance, bool save)
        {
            if (save)
            {
                PlayerPrefs.SetString(k_PrefsKey, appearance.Serialize());
                PlayerPrefs.Save();
            }

            if (appearance == LocalAppearance)
            {
                return;
            }

            LocalAppearance = appearance;
            m_SubmitPending = true;
        }

        /// <summary>
        /// Host only (#55): gives a player a face tattoo, shows it to everyone through the usual look message and lets
        /// the player keep wearing it. The host's own look changes at once; a client is told by the system that gave it
        /// (the jail's reply), which calls <see cref="ApplyGrantedFaceTattoo"/> there. Returns false on a client.
        /// </summary>
        public bool ServerGrantFaceTattoo(ulong clientId, FaceTattoo tattoo)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                return false;
            }

            m_Tattoos.Grant(clientId, tattoo);
            if (clientId == NetworkManager.ServerClientId)
            {
                ApplyGrantedFaceTattoo(tattoo);
                return true;
            }

            var known = m_Appearances.TryGetValue(clientId, out var appearance) ? appearance : CharacterAppearance.Default;
            m_Appearances[clientId] = known.With(known.Extras.WithFaceTattoo(tattoo));
            BroadcastLook(clientId);
            return true;
        }

        /// <summary>
        /// The local player got a face tattoo from the host (#55): wears it from now on and saves it, like a wardrobe change.
        /// Only call it when the host said so; the host ignores a tattoo it didn't give anyway.
        /// </summary>
        public void ApplyGrantedFaceTattoo(FaceTattoo tattoo)
        {
            SetLocalAppearance(LocalAppearance.With(LocalAppearance.Extras.WithFaceTattoo(tattoo)), true);
        }

        /// <summary>A player's look as this machine knows it: the local player's own pick, or the default when unknown.</summary>
        public CharacterAppearance GetAppearance(ulong clientId)
        {
            if (m_NetworkManager != null && clientId == m_NetworkManager.LocalClientId)
            {
                return LocalAppearance;
            }

            return m_Appearances.TryGetValue(clientId, out var known) ? known : CharacterAppearance.Default;
        }

        /// <summary>A player's sickness as this machine knows it. Healthy when unknown.</summary>
        public SicknessState GetSickness(ulong clientId)
        {
            return m_Sickness.TryGetValue(clientId, out var sickness) ? sickness : SicknessState.Healthy;
        }

        /// <summary>
        /// Server only: sets how sick a player is from the AD3 rules (<see cref="SicknessDirector"/>) and tells
        /// everyone. Wardrobe test sliders are layered on top. Does nothing when the shown sickness doesn't change.
        /// </summary>
        public void SetSickness(ulong clientId, SicknessState sickness)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                Debug.LogWarning("Only the host can change how sick a player is.");
                return;
            }

            m_TriggeredSickness[clientId] = sickness;
            UpdateShownSickness(clientId);
        }

        void SetTestSickness(ulong clientId, SicknessState sickness)
        {
            m_TestLayer[clientId] = sickness;
            UpdateShownSickness(clientId);
        }

        void UpdateShownSickness(ulong clientId)
        {
            m_TriggeredSickness.TryGetValue(clientId, out var triggered);
            m_TestLayer.TryGetValue(clientId, out var test);
            var shown = SicknessState.Max(triggered, test);
            if (m_Sickness.TryGetValue(clientId, out var previous) && previous == shown)
            {
                return;
            }

            m_Sickness[clientId] = shown;
            BroadcastLook(clientId);
        }

        /// <summary>
        /// Wardrobe test panel: asks the host to make the local player sick. Ignored unless
        /// <see cref="AllowSicknessTesting"/> is on.
        /// </summary>
        public void RequestTestSickness(SicknessState sickness)
        {
            if (!AllowSicknessTesting || m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                return;
            }

            m_TestSickness = sickness;
            m_TestPending = true;
        }

        void Update()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                return;
            }

            if ((m_SubmitPending || m_TestPending) && Time.unscaledTime >= m_NextSendTime)
            {
                m_NextSendTime = Time.unscaledTime + k_SendInterval;
                if (m_SubmitPending)
                {
                    m_SubmitPending = false;
                    SubmitLocalAppearance();
                }

                if (m_TestPending)
                {
                    m_TestPending = false;
                    SubmitTestSickness();
                }
            }

            var localId = m_NetworkManager.LocalClientId;
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player == null || !player.IsSpawned)
                {
                    continue;
                }

                if (!player.TryGetComponent<CharacterAvatar>(out var avatar))
                {
                    avatar = player.gameObject.AddComponent<CharacterAvatar>();
                }

                var owner = player.OwnerClientId;

                // Your own look shows at once, without waiting for the host to echo it back.
                var appearance = owner == localId ? LocalAppearance
                    : m_Appearances.TryGetValue(owner, out var known) ? known : CharacterAppearance.Default;
                avatar.Show(appearance, GetSickness(owner));
            }
        }

        void OnServerStarted()
        {
            m_Appearances.Clear();
            m_Sickness.Clear();
            m_TriggeredSickness.Clear();
            m_TestLayer.Clear();
            m_Tattoos.Clear();
            m_Appearances[NetworkManager.ServerClientId] = LocalAppearance;
            RegisterServerHandlers();
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_Appearances.Clear();
            m_Sickness.Clear();
            m_TriggeredSickness.Clear();
            m_TestLayer.Clear();
            RegisterClientHandler();
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer)
            {
                // Tell the newcomer how everyone already looks.
                if (clientId != NetworkManager.ServerClientId)
                {
                    foreach (var owner in m_Appearances.Keys)
                    {
                        SendLook(clientId, owner);
                    }
                }
            }
            else if (clientId == m_NetworkManager.LocalClientId)
            {
                m_SubmitPending = true;
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer)
            {
                m_Appearances.Remove(clientId);
                m_Sickness.Remove(clientId);
                m_TriggeredSickness.Remove(clientId);
                m_TestLayer.Remove(clientId);
                m_Tattoos.Forget(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Appearances.Clear();
            m_Sickness.Clear();
            m_TriggeredSickness.Clear();
            m_TestLayer.Clear();
            m_Tattoos.Clear();
            m_SubmitPending = false;
            m_TestPending = false;
        }

        void SubmitLocalAppearance()
        {
            if (m_NetworkManager.IsServer)
            {
                m_Appearances[NetworkManager.ServerClientId] = LocalAppearance;
                BroadcastLook(NetworkManager.ServerClientId);
                return;
            }

            var writer = new FastBufferWriter(sizeof(ulong) * 2 + sizeof(uint), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(LocalAppearance.PackedSliders);
                writer.WriteValueSafe(LocalAppearance.PackedChoices);
                writer.WriteValueSafe(LocalAppearance.PackedExtras);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_SubmitMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void SubmitTestSickness()
        {
            if (m_NetworkManager.IsServer)
            {
                SetTestSickness(NetworkManager.ServerClientId, m_TestSickness);
                return;
            }

            var writer = new FastBufferWriter(sizeof(ulong), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_TestSickness.Packed);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_TestSicknessMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveSubmit(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out ulong sliders);
            reader.ReadValueSafe(out uint choices);
            reader.ReadValueSafe(out ulong extras);
            var appearance = CharacterAppearance.FromPacked(sliders, choices, extras);
            var tattoo = m_Tattoos.Accept(senderClientId, appearance.Extras.FaceTattoo);
            m_Appearances[senderClientId] = appearance.With(appearance.Extras.WithFaceTattoo(tattoo));
            BroadcastLook(senderClientId);
        }

        void ReceiveTestSickness(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || !AllowSicknessTesting)
            {
                return;
            }

            reader.ReadValueSafe(out ulong packed);
            SetTestSickness(senderClientId, SicknessState.FromPacked(packed));
        }

        void ReceiveLook(ulong senderClientId, FastBufferReader reader)
        {
            // Only the host's word counts.
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out ulong owner);
            reader.ReadValueSafe(out ulong sliders);
            reader.ReadValueSafe(out uint choices);
            reader.ReadValueSafe(out ulong extras);
            reader.ReadValueSafe(out ulong sickness);
            m_Appearances[owner] = CharacterAppearance.FromPacked(sliders, choices, extras);
            m_Sickness[owner] = SicknessState.FromPacked(sickness);
        }

        void BroadcastLook(ulong owner)
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendLook(clientId, owner);
                }
            }
        }

        void SendLook(ulong targetClientId, ulong owner)
        {
            var appearance = m_Appearances.TryGetValue(owner, out var known) ? known : CharacterAppearance.Default;
            var sickness = GetSickness(owner);

            var writer = new FastBufferWriter(sizeof(ulong) * 4 + sizeof(uint), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(owner);
                writer.WriteValueSafe(appearance.PackedSliders);
                writer.WriteValueSafe(appearance.PackedChoices);
                writer.WriteValueSafe(appearance.PackedExtras);
                writer.WriteValueSafe(sickness.Packed);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_LookMessage, targetClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void RegisterServerHandlers()
        {
            if (m_ServerHandlersRegistered || m_NetworkManager.CustomMessagingManager == null)
            {
                return;
            }

            m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_SubmitMessage, ReceiveSubmit);
            m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_TestSicknessMessage, ReceiveTestSickness);
            m_ServerHandlersRegistered = true;
        }

        void RegisterClientHandler()
        {
            if (m_ClientHandlerRegistered || m_NetworkManager.CustomMessagingManager == null)
            {
                return;
            }

            m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_LookMessage, ReceiveLook);
            m_ClientHandlerRegistered = true;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlersRegistered)
            {
                m_ServerHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_SubmitMessage);
                messaging?.UnregisterNamedMessageHandler(k_TestSicknessMessage);
            }

            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_LookMessage);
            }
        }
    }
}
