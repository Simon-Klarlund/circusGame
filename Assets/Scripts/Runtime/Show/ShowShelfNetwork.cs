using System;
using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Show
{
    /// <summary>
    /// The show shelf in the prep room (M4-4, SC-1), in a session. Walk up and press E: with a pack from the night in
    /// your hands it goes on the shelf, with empty hands you take the newest pack down again, and a performer in the
    /// prep room phase takes the next pack as the one for the show. Only the server changes the shelf (and what players
    /// carry, through the back room's <see cref="BackRoomFactory"/>); it sends the contents to every client as a named
    /// message, like <c>PhoneShopNetwork</c>, because the scene has no networked objects. Added by
    /// <see cref="ShowShelfInstaller"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShowShelfNetwork : MonoBehaviour
    {
        const string k_UseMessage = "CircusGame.Show.ShelfUse";
        const string k_ContentsMessage = "CircusGame.Show.ShelfContents";
        const int k_MaxMessageBytes = 1024;

        /// <summary>Where the shelf stands: against the prep room's south wall, clear of the ladder rack and Stefan.</summary>
        public static readonly Vector3 Spot = new Vector3(-12.3f, 0f, 9.45f);

        /// <summary>How close (horizontally, in metres) a player must be to use the shelf.</summary>
        public const float Reach = 1.6f;

        readonly ShowShelf m_Shelf = new ShowShelf();

        NetworkManager m_NetworkManager;
        InputAction m_Interact;
        bool m_OwnsInteract;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;

        /// <summary>The shelf in the running scene, or null.</summary>
        public static ShowShelfNetwork Current { get; private set; }

        /// <summary>The shelf. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public ShowShelf Shelf => m_Shelf;

        /// <summary>True while in a session.</summary>
        public bool IsReady => m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>The local player is close enough to use the shelf.</summary>
        public bool LocalInReach { get; private set; }

        /// <summary>What E at the shelf does for the local player right now.</summary>
        public ShelfAction LocalAction { get; private set; }

        /// <summary>Danish prompt for the local player at the shelf, or null.</summary>
        public string LocalPrompt { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
            m_Shelf.Changed += OnShelfChanged;

            var asset = InputSystem.actions;
            m_Interact = asset != null ? asset.FindAction("Player/Interact") : null;
            if (m_Interact == null)
            {
                m_OwnsInteract = true;
                m_Interact = new InputAction("Interact", InputActionType.Button);
                m_Interact.AddBinding("<Keyboard>/e");
                m_Interact.AddBinding("<Gamepad>/buttonNorth");
            }

            m_Interact.Enable();
        }

        /// <summary>Hooks the shelf to the session's network manager. Call once, right after adding the component.</summary>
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
            m_Shelf.Changed -= OnShelfChanged;
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandlers();
            }

            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Server: an unsmoked pack taken for the show comes back (show over, swapped, performer left).</summary>
        public void ReturnServer(NightItem pack)
        {
            if (m_NetworkManager != null && m_NetworkManager.IsServer)
            {
                m_Shelf.Return(pack);
            }
        }

        void Update()
        {
            var local = FirstPersonPlayer.Local;
            LocalInReach = IsReady && local != null && !local.IsSeated && InReach(local.transform.position);
            if (!LocalInReach)
            {
                LocalAction = ShelfAction.None;
                LocalPrompt = null;
                return;
            }

            var clientId = m_NetworkManager.LocalClientId;
            var held = Held(clientId);
            LocalAction = PlanFor(clientId, held);
            var effects = ShowDirector.Blends;
            LocalPrompt = StageBlendTexts.ShelfPrompt(LocalAction, effects, held, m_Shelf.PackFor(LocalAction));

            if (Cursor.lockState != CursorLockMode.Locked || !m_Interact.WasPressedThisFrame())
            {
                return;
            }

            if (LocalAction == ShelfAction.Put || LocalAction == ShelfAction.TakeDown || LocalAction == ShelfAction.ChooseForShow)
            {
                RequestUse();
            }
        }

        static bool InReach(Vector3 position)
        {
            var offset = position - Spot;
            return Mathf.Abs(offset.y) < 2f && new Vector2(offset.x, offset.z).magnitude <= Reach;
        }

        /// <summary>What the player carries from the night (the back room's factory keeps hands on every machine).</summary>
        static NightItem Held(ulong clientId)
        {
            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null ? backRoom.Factory : null;
            return factory != null ? factory.GetHeld(clientId) : NightItem.Empty;
        }

        ShelfAction PlanFor(ulong clientId, NightItem held)
        {
            var director = ShowDirector.Instance;
            var participant = FindParticipant(clientId);
            var performerInShow = director != null && director.InShow && participant != null && participant.Role == PerformerRole.Performer;
            var prepPhase = director != null && director.Phase == ShowPhase.PrepRoom;
            return m_Shelf.Plan(performerInShow, prepPhase, participant != null && participant.HasSmoked, held);
        }

        void RequestUse()
        {
            if (m_NetworkManager.IsServer)
            {
                UseServer(m_NetworkManager.LocalClientId);
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp, k_MaxMessageBytes);
            using (writer)
            {
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_UseMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Server: a player pressed E at the shelf. Checks reach and decides what happens.</summary>
        void UseServer(ulong clientId)
        {
            var player = FindPlayer(clientId);
            if (player == null || player.IsSeated || !InReach(player.transform.position))
            {
                return;
            }

            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null && backRoom.IsAuthority ? backRoom.Factory : null;
            var held = factory != null ? factory.GetHeld(clientId) : NightItem.Empty;

            switch (PlanFor(clientId, held))
            {
                case ShelfAction.Put:
                    if (factory != null && factory.TryTakeHeld(clientId, NightItemKind.Pack, out var pack) && !m_Shelf.TryPut(pack))
                    {
                        factory.TryGiveToHands(clientId, pack);
                    }

                    break;

                case ShelfAction.TakeDown:
                    if (factory != null && m_Shelf.TryTakeLast(out var taken) && !factory.TryGiveToHands(clientId, taken))
                    {
                        m_Shelf.Return(taken);
                    }

                    break;

                case ShelfAction.ChooseForShow:
                {
                    var participant = FindParticipant(clientId);
                    if (participant != null && m_Shelf.TryCycle(participant.ShelfPackServer, out var next))
                    {
                        participant.GiveShelfPackServer(next);
                    }

                    break;
                }
            }
        }

        static ShowParticipant FindParticipant(ulong clientId)
        {
            foreach (var participant in ShowParticipant.All)
            {
                if (participant != null && participant.OwnerClientId == clientId)
                {
                    return participant;
                }
            }

            return null;
        }

        static FirstPersonPlayer FindPlayer(ulong clientId)
        {
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && player.OwnerClientId == clientId)
                {
                    return player;
                }
            }

            return null;
        }

        // ---------------------------------------------------------------- Session and messages

        void OnServerStarted()
        {
            // A new session starts with an empty shelf, like the empty wallet.
            m_Shelf.Load(null);
            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_UseMessage, ReceiveUse);
                m_ServerHandlerRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_Shelf.Load(null);
            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_ContentsMessage, ReceiveContents);
                m_ClientHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendContents(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_Shelf.Load(null);
        }

        void OnShelfChanged()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer || !m_NetworkManager.IsListening)
            {
                return;
            }

            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendContents(clientId);
                }
            }
        }

        void ReceiveUse(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId ||
                !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            UseServer(senderClientId);
        }

        void SendContents(ulong clientId)
        {
            var writer = new FastBufferWriter(64, Allocator.Temp, k_MaxMessageBytes);
            using (writer)
            {
                writer.WriteValueSafe(m_Shelf.Count);
                foreach (var pack in m_Shelf.Packs)
                {
                    writer.WriteValueSafe(Encode(pack));
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ContentsMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveContents(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int count);
            if (count < 0 || count > 64)
            {
                Debug.LogWarning($"Ignored a show shelf with {count} packs.");
                return;
            }

            var packs = new List<NightItem>(count);
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out int value);
                packs.Add(Decode(value));
            }

            m_Shelf.Load(packs);
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_UseMessage);
            }

            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_ContentsMessage);
            }
        }

        // Same packing as the truck's hidden crate: kind, additive, quality and count in one int.
        static int Encode(NightItem item) =>
            (byte)item.Kind | ((byte)item.Additive << 8) | ((byte)item.Quality << 16) | ((byte)item.Count << 24);

        static NightItem Decode(int value) =>
            new NightItem((NightItemKind)(value & 0xFF), (Additive)((value >> 8) & 0xFF), (value >> 16) & 0xFF, (value >> 24) & 0xFF);
    }
}
