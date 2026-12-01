using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using CircusGame.Abilities;
using CircusGame.Economy;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Runs the <see cref="BackRoomFactory"/> on the host and mirrors it to every client.
    /// Clients ask to use a station with a named message; the server checks that the player stands close enough,
    /// applies the factory rules and sends the new state to everyone. A client never changes the factory itself.
    /// Uses named messages instead of a NetworkObject because the scene has no networked objects (scene management
    /// is off), the same way the shared wallet does.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BackRoomNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Night.FactoryState";
        const string k_InteractMessage = "CircusGame.Night.FactoryInteract";
        const byte k_NoSlot = byte.MaxValue;
        const string k_RollMessage = "CircusGame.Night.FactoryRoll";
        const int k_ItemSize = sizeof(byte) * 4;

        NetworkManager m_NetworkManager;
        BackRoomFactory m_Factory;
        bool m_IsAuthority;
        bool m_StateHandlerRegistered;
        bool m_InteractHandlerRegistered;
        bool m_RollHandlerRegistered;
        readonly System.Random m_Random = new System.Random();

        /// <summary>The back room sync in the running scene.</summary>
        public static BackRoomNetwork Current { get; private set; }

        /// <summary>
        /// The factory on this machine: the real one on the host, a read-only mirror on clients. Null outside a session
        /// and on a client until the first state has arrived.
        /// </summary>
        public BackRoomFactory Factory => m_Factory;

        /// <summary>True on the host, the only machine whose factory is real.</summary>
        public bool IsAuthority => m_IsAuthority;

        /// <summary>This machine's client id, used to look up what the local player carries.</summary>
        public ulong LocalClientId => m_NetworkManager != null ? m_NetworkManager.LocalClientId : 0;

        /// <summary>Raised on every machine after the factory changed or first became known.</summary>
        public event Action FactoryChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Crew at their posts work on the host only (#33); clients see the results in the next state.</summary>
        void Update()
        {
            if (m_IsAuthority && m_Factory != null)
            {
                m_Factory.Tick(Time.deltaTime, m_Random);
            }
        }

        /// <summary>Hooks the back room to the session's network manager. Call once, right after adding the component.</summary>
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

            DropFactory();

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// Asks to use a station. On the host it happens at once; on a client the request goes to the host, and the
        /// result comes back as a new state. With <paramref name="slot"/> set, the host first puts that hotbar slot in
        /// hand (BAG-2); with <see cref="FactoryTarget.None"/> and a slot it only switches slots.
        /// </summary>
        public void RequestInteract(FactoryTarget target, int slot = -1)
        {
            var validSlot = slot >= 0 && slot < PlayerBag.SlotCount;
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || (target == FactoryTarget.None && !validSlot))
            {
                return;
            }

            if (m_IsAuthority)
            {
                HandleInteract(m_NetworkManager.LocalClientId, target, validSlot ? slot : -1);
                return;
            }

            // Show the switch at once; the host's next state confirms it.
            if (validSlot && m_Factory != null)
            {
                m_Factory.SelectSlot(m_NetworkManager.LocalClientId, slot);
            }

            var writer = new FastBufferWriter(sizeof(byte) * 2, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)target);
                writer.WriteValueSafe(validSlot ? (byte)slot : k_NoSlot);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_InteractMessage, NetworkManager.ServerClientId,
                    writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Puts hotbar slot <paramref name="slot"/> (0 to 5) in the local player's hand (BAG-1).</summary>
        public void RequestSelectSlot(int slot) => RequestInteract(FactoryTarget.None, slot);

        /// <summary>
        /// Sends the result of the local rolling minigame to the host, which uses up the paper and blend and makes the
        /// cigarette. On the host it happens at once.
        /// </summary>
        public void SubmitRoll(float amount, float tempo, RollFailure failure)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || failure == RollFailure.Cancelled)
            {
                return;
            }

            if (m_IsAuthority)
            {
                HandleRoll(m_NetworkManager.LocalClientId, amount, tempo, failure);
                return;
            }

            var writer = new FastBufferWriter(sizeof(float) * 2 + sizeof(byte), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(amount);
                writer.WriteValueSafe(tempo);
                writer.WriteValueSafe((byte)failure);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RollMessage, NetworkManager.ServerClientId,
                    writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>
        /// The host pays the crew's wages in cigarettes from the workbench packs (#36, WG-6). Only the host can do
        /// it; a client call does nothing. Returns what was paid, or null when nothing could be done.
        /// </summary>
        public WagePaymentResult? RequestPayWages()
        {
            return m_IsAuthority && m_Factory != null ? m_Factory.PayWages() : (WagePaymentResult?)null;
        }

        void OnServerStarted()
        {
            // A new session starts with a fresh back room and Stefan's starting stock. Saving comes later.
            DropFactory();
            m_IsAuthority = true;
            m_Factory = new BackRoomFactory { RequireRollStart = true };
            m_Factory.Changed += OnServerFactoryChanged;
            m_Factory.Sold += OnServerSold;

            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_InteractHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_InteractMessage, ReceiveInteract);
                m_InteractHandlerRegistered = true;
            }

            if (messaging != null && !m_RollHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_RollMessage, ReceiveRoll);
                m_RollHandlerRegistered = true;
            }

            FactoryChanged?.Invoke();
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to send the back room.
            DropFactory();
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_StateHandlerRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_StateHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_IsAuthority && m_Factory != null && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_IsAuthority && m_Factory != null)
            {
                m_Factory.RemovePlayer(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            DropFactory();
            FactoryChanged?.Invoke();
        }

        void ReceiveInteract(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_IsAuthority)
            {
                return;
            }

            reader.ReadValueSafe(out byte raw);
            var target = (FactoryTarget)raw;
            if (!Enum.IsDefined(typeof(FactoryTarget), target))
            {
                return;
            }

            var slot = k_NoSlot;
            if (reader.TryBeginRead(sizeof(byte)))
            {
                reader.ReadValueSafe(out slot);
            }

            HandleInteract(senderClientId, target, slot < PlayerBag.SlotCount ? slot : -1);
        }

        void ReceiveRoll(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_IsAuthority)
            {
                return;
            }

            reader.ReadValueSafe(out float amount);
            reader.ReadValueSafe(out float tempo);
            reader.ReadValueSafe(out byte failure);
            if (float.IsNaN(amount) || float.IsNaN(tempo) || failure > (byte)RollFailure.Cancelled)
            {
                return;
            }

            HandleRoll(senderClientId, Mathf.Clamp01(amount), Mathf.Clamp01(tempo), (RollFailure)failure);
        }

        void HandleRoll(ulong clientId, float amount, float tempo, RollFailure failure)
        {
            if (m_Factory != null && IsCloseEnough(clientId, FactoryTarget.RollingTable))
            {
                m_Factory.SubmitRoll(clientId, amount, tempo, failure);
            }
        }

        void HandleInteract(ulong clientId, FactoryTarget target, int slot)
        {
            if (m_Factory == null)
            {
                return;
            }

            if (target == FactoryTarget.None)
            {
                if (slot >= 0)
                {
                    m_Factory.SelectSlot(clientId, slot);
                }

                return;
            }

            if (!IsCloseEnough(clientId, target))
            {
                return;
            }

            if (slot >= 0)
            {
                m_Factory.SelectSlot(clientId, slot);
            }

            m_Factory.Interact(clientId, target);
        }

        /// <summary>A rough anti-cheat and sanity check: the player must stand near the station they use.</summary>
        bool IsCloseEnough(ulong clientId, FactoryTarget target)
        {
            if (target == FactoryTarget.Hands)
            {
                // Dropping what you carry works anywhere.
                return true;
            }

            if (!FactoryTargetMarker.TryGet(target, out var marker))
            {
                return false;
            }

            if (!m_NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
            {
                return false;
            }

            var bounds = marker.TryGetComponent<Collider>(out var collider)
                ? collider.bounds
                : new Bounds(marker.transform.position, Vector3.zero);
            var playerPosition = client.PlayerObject.transform.position;
            return bounds.SqrDistance(playerPosition) <= BackRoomLevel.UseDistance * BackRoomLevel.UseDistance;
        }

        void OnServerFactoryChanged()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                }
            }

            FactoryChanged?.Invoke();
        }

        /// <summary>A sale on the host pays into the crew's shared wallet as dirty money (#82).</summary>
        static void OnServerSold(ulong clientId, int price)
        {
            var wallet = SharedWalletNetwork.Current != null ? SharedWalletNetwork.Current.Wallet : null;
            if (wallet == null)
            {
                Debug.LogWarning($"Sold a pack for {price} lei, but there is no shared wallet to pay into.");
                return;
            }

            // Abilities (#72): sweet talk raises what the seller gets, and a delivery may grant a rare ability.
            wallet.AddDirty(AbilityEffectQuery.AdjustSalePrice(clientId, price));
            AbilityNetwork.ReportDeliverySold(clientId);
        }

        void SendState(ulong clientId)
        {
            var factory = m_Factory;
            var size = sizeof(int) * 7 + sizeof(byte) * (10 + CustomerDefinition.All.Count) + k_ItemSize * 2
                + CrewDefinition.All.Count * (sizeof(byte) * 4 + sizeof(ulong)) + sizeof(byte)
                + sizeof(byte) * (GrowTuning.PlantBoxCount * 3 + GrowTuning.DryingHooks * 3)
                // Expansions (#38), appended at the end: mask, extra hooks (3 bytes each), stash count and its packs.
                + sizeof(byte) * (2 + (ExpansionTuning.BiggerRackHooks - GrowTuning.DryingHooks) * 3) + ExpansionTuning.SecretRoomPacks * k_ItemSize
                // Cigar bench (#46), appended after the expansions: state, leaf quality, wrap turns, press percent.
                + sizeof(byte) * 4
                // Hidden talents (#61), one byte after the cigar bench.
                + sizeof(byte)
                // Freakshow artists (#67, FA-7): the high bits of the roster and paid masks, after the talents.
                + sizeof(ushort) * 2
                + factory.Workbench.Count * k_ItemSize
                // Bags (BAG-1): per player the client id, the selected slot and every slot.
                + factory.Bags.Count * (sizeof(ulong) + sizeof(byte) + PlayerBag.SlotCount * k_ItemSize);

            var writer = new FastBufferWriter(size, Allocator.Temp);
            using (writer)
            {
                // Bit 0: the developer switch. Bit 1: whether it is night on the host (QA #8), so clients never guess.
                writer.WriteValueSafe((byte)((factory.ForcedOpen ? 1 : 0) | (factory.IsNight ? 2 : 0)));
                writer.WriteValueSafe(factory.TobaccoStock);
                writer.WriteValueSafe(factory.PaperStock);

                writer.WriteValueSafe((byte)factory.Workbench.Count);
                foreach (var item in factory.Workbench)
                {
                    WriteItem(ref writer, item);
                }

                writer.WriteValueSafe((byte)factory.Bags.Count);
                foreach (var pair in factory.Bags)
                {
                    writer.WriteValueSafe(pair.Key);
                    writer.WriteValueSafe((byte)pair.Value.Selected);
                    foreach (var item in pair.Value.Slots)
                    {
                        WriteItem(ref writer, item);
                    }
                }

                var bowl = factory.Bowl;
                WriteItem(ref writer, bowl.Tobacco);
                writer.WriteValueSafe((byte)bowl.Additive);
                writer.WriteValueSafe((byte)bowl.Scoops);

                WriteItem(ref writer, factory.RollingBlend);
                var holder = factory.PackHolder;
                writer.WriteValueSafe((byte)holder.Count);
                writer.WriteValueSafe((byte)holder.Additive);
                writer.WriteValueSafe(holder.QualitySum);
                writer.WriteValueSafe(factory.CigarettesRolled);
                writer.WriteValueSafe(factory.CigarettesFellApart);

                for (var i = 0; i < CustomerDefinition.All.Count; i++)
                {
                    writer.WriteValueSafe((byte)factory.DemandLeft(i));
                }

                writer.WriteValueSafe(factory.PacksSoldTonight);
                writer.WriteValueSafe(factory.EarnedTonight);

                writer.WriteValueSafe((byte)factory.Roster.Mask);
                foreach (var crew in factory.Crew)
                {
                    writer.WriteValueSafe((byte)crew.Post);
                    writer.WriteValueSafe(crew.Following);
                    writer.WriteValueSafe((byte)crew.Fatigue);
                    writer.WriteValueSafe(crew.IsAsleep ? (byte)1 : (byte)0);
                }

                writer.WriteValueSafe((byte)factory.RecipeAdditive);
                writer.WriteValueSafe((byte)factory.RecipeScoops);

                // Wages (#36): unpaid mornings per crew member, then who is paid today.
                foreach (var missed in factory.Wages.MissedDays)
                {
                    writer.WriteValueSafe((byte)missed);
                }

                writer.WriteValueSafe((byte)factory.Wages.PaidMask);

                // Plant boxes and the drying rack (#37): the server sends whole-percent steps, clients mirror them.
                foreach (var box in factory.PlantBoxes)
                {
                    writer.WriteValueSafe((byte)box.State);
                    writer.WriteValueSafe((byte)box.Water);
                    writer.WriteValueSafe((byte)box.Percent);
                }

                for (var i = 0; i < GrowTuning.DryingHooks; i++)
                {
                    writer.WriteValueSafe((byte)factory.Rack.StateOf(i));
                    writer.WriteValueSafe((byte)factory.Rack.LeafQualityOf(i));
                    writer.WriteValueSafe((byte)factory.Rack.PercentOf(i));
                }

                // Expansions (#38): always the same size, so late additions from other features can follow.
                writer.WriteValueSafe((byte)factory.Expansions.Mask);
                for (var i = GrowTuning.DryingHooks; i < ExpansionTuning.BiggerRackHooks; i++)
                {
                    writer.WriteValueSafe((byte)factory.Rack.StateOf(i));
                    writer.WriteValueSafe((byte)factory.Rack.LeafQualityOf(i));
                    writer.WriteValueSafe((byte)factory.Rack.PercentOf(i));
                }

                writer.WriteValueSafe((byte)factory.Secret.Count);
                for (var i = 0; i < ExpansionTuning.SecretRoomPacks; i++)
                {
                    WriteItem(ref writer, i < factory.Secret.Count ? factory.Secret.Packs[i] : NightItem.Empty);
                }

                // Cigar bench (#46): fixed size, after the expansions.
                var cigars = factory.Cigars;
                writer.WriteValueSafe((byte)cigars.State);
                writer.WriteValueSafe((byte)cigars.LeafQuality);
                writer.WriteValueSafe((byte)cigars.Turns);
                writer.WriteValueSafe((byte)cigars.PressPercent);
                // Hidden talents of the weak artists (#61, CA-8): one bit per crew member, appended after the cigar bench.
                writer.WriteValueSafe((byte)factory.Talents.Mask);
                // The freakshow artists (#67, FA-7) have crew ids 8 and up: the masks' bits 8 to 23, appended last.
                writer.WriteValueSafe((ushort)(factory.Roster.Mask >> 8));
                writer.WriteValueSafe((ushort)(factory.Wages.PaidMask >> 8));

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer,
                    NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            // Only the host's word counts.
            if (senderClientId != NetworkManager.ServerClientId || m_IsAuthority)
            {
                return;
            }

            reader.ReadValueSafe(out byte openFlags);
            var forcedOpen = (openFlags & 1) != 0;
            var isNight = (openFlags & 2) != 0;
            reader.ReadValueSafe(out int tobacco);
            reader.ReadValueSafe(out int papers);

            reader.ReadValueSafe(out byte benchCount);
            var workbench = new List<NightItem>(benchCount);
            for (var i = 0; i < benchCount; i++)
            {
                workbench.Add(ReadItem(ref reader));
            }

            reader.ReadValueSafe(out byte bagCount);
            var bags = new List<KeyValuePair<ulong, PlayerBag>>(bagCount);
            var slots = new NightItem[PlayerBag.SlotCount];
            for (var i = 0; i < bagCount; i++)
            {
                reader.ReadValueSafe(out ulong clientId);
                reader.ReadValueSafe(out byte selected);
                for (var slot = 0; slot < PlayerBag.SlotCount; slot++)
                {
                    slots[slot] = ReadItem(ref reader);
                }

                var bag = new PlayerBag();
                bag.Load(selected, slots);
                bags.Add(new KeyValuePair<ulong, PlayerBag>(clientId, bag));
            }

            var bowlTobacco = ReadItem(ref reader);
            reader.ReadValueSafe(out byte bowlAdditive);
            reader.ReadValueSafe(out byte bowlScoops);

            var rollingBlend = ReadItem(ref reader);
            reader.ReadValueSafe(out byte packCount);
            reader.ReadValueSafe(out byte packAdditive);
            reader.ReadValueSafe(out int packQualitySum);
            reader.ReadValueSafe(out int rolled);
            reader.ReadValueSafe(out int fellApart);

            var demand = new int[CustomerDefinition.All.Count];
            for (var i = 0; i < demand.Length; i++)
            {
                reader.ReadValueSafe(out byte left);
                demand[i] = left;
            }

            reader.ReadValueSafe(out int packsSold);
            reader.ReadValueSafe(out int earned);

            reader.ReadValueSafe(out byte rosterMask);
            var posts = new FactoryTarget[CrewDefinition.All.Count];
            var following = new ulong[CrewDefinition.All.Count];
            var fatigue = new int[CrewDefinition.All.Count];
            var asleep = new bool[CrewDefinition.All.Count];
            for (var i = 0; i < posts.Length; i++)
            {
                reader.ReadValueSafe(out byte post);
                reader.ReadValueSafe(out ulong follows);
                reader.ReadValueSafe(out byte tired);
                reader.ReadValueSafe(out byte sleeping);
                posts[i] = (FactoryTarget)post;
                following[i] = follows;
                fatigue[i] = tired;
                asleep[i] = sleeping != 0;
            }

            reader.ReadValueSafe(out byte recipeAdditive);
            reader.ReadValueSafe(out byte recipeScoops);

            var missedDays = new int[CrewDefinition.All.Count];
            for (var i = 0; i < missedDays.Length; i++)
            {
                reader.ReadValueSafe(out byte missed);
                missedDays[i] = missed;
            }

            reader.ReadValueSafe(out byte paidMask);

            var plantStates = new byte[GrowTuning.PlantBoxCount * 3];
            for (var i = 0; i < plantStates.Length; i++)
            {
                reader.ReadValueSafe(out plantStates[i]);
            }

            var hookStates = new byte[GrowTuning.DryingHooks * 3];
            for (var i = 0; i < hookStates.Length; i++)
            {
                reader.ReadValueSafe(out hookStates[i]);
            }

            reader.ReadValueSafe(out byte expansionMask);
            var extraHooks = new byte[(ExpansionTuning.BiggerRackHooks - GrowTuning.DryingHooks) * 3];
            for (var i = 0; i < extraHooks.Length; i++)
            {
                reader.ReadValueSafe(out extraHooks[i]);
            }

            reader.ReadValueSafe(out byte secretCount);
            var secretPacks = new List<NightItem>();
            for (var i = 0; i < ExpansionTuning.SecretRoomPacks; i++)
            {
                var pack = ReadItem(ref reader);
                if (i < secretCount)
                {
                    secretPacks.Add(pack);
                }
            }

            reader.ReadValueSafe(out byte cigarState);
            reader.ReadValueSafe(out byte cigarLeafQuality);
            reader.ReadValueSafe(out byte cigarTurns);
            reader.ReadValueSafe(out byte cigarPercent);
            reader.ReadValueSafe(out byte talentMask);
            reader.ReadValueSafe(out ushort rosterMaskHigh);
            reader.ReadValueSafe(out ushort paidMaskHigh);
            var fullRosterMask = rosterMask | (rosterMaskHigh << 8);
            var fullPaidMask = paidMask | (paidMaskHigh << 8);

            m_Factory ??= new BackRoomFactory(0, 0);
            m_Factory.LoadExpansions(expansionMask, secretPacks);
            m_Factory.LoadCigarBench((CigarBenchState)cigarState, cigarLeafQuality, cigarTurns, cigarPercent);
            for (var i = 0; i < GrowTuning.PlantBoxCount; i++)
            {
                m_Factory.PlantBoxes[i].Load((PlantState)plantStates[i * 3], (WaterCare)plantStates[i * 3 + 1],
                    plantStates[i * 3 + 2]);
            }

            for (var i = 0; i < GrowTuning.DryingHooks; i++)
            {
                m_Factory.Rack.Load(i, (HookState)hookStates[i * 3], hookStates[i * 3 + 1], hookStates[i * 3 + 2]);
            }

            for (var i = 0; i < extraHooks.Length / 3; i++)
            {
                m_Factory.Rack.Load(GrowTuning.DryingHooks + i, (HookState)extraHooks[i * 3], extraHooks[i * 3 + 1],
                    extraHooks[i * 3 + 2]);
            }

            m_Factory.LoadMarket(demand, packsSold, earned);
            m_Factory.LoadCrew(posts, following, (Additive)recipeAdditive, recipeScoops, fatigue, asleep, fullRosterMask);
            m_Factory.LoadWages(missedDays, fullPaidMask);
            m_Factory.LoadTalents(talentMask);
            m_Factory.LoadRolling(rollingBlend, packCount, (Additive)packAdditive, packQualitySum, rolled, fellApart);
            m_Factory.LoadState(forcedOpen, tobacco, papers, workbench, Array.Empty<KeyValuePair<ulong, NightItem>>(), bowlTobacco,
                (Additive)bowlAdditive, bowlScoops, isNight);
            m_Factory.LoadBags(bags);
            FactoryChanged?.Invoke();
        }

        static void WriteItem(ref FastBufferWriter writer, NightItem item)
        {
            writer.WriteValueSafe((byte)item.Kind);
            writer.WriteValueSafe((byte)item.Additive);
            writer.WriteValueSafe((byte)item.Quality);
            writer.WriteValueSafe((byte)item.Count);
        }

        static NightItem ReadItem(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out byte additive);
            reader.ReadValueSafe(out byte quality);
            reader.ReadValueSafe(out byte count);
            return new NightItem((NightItemKind)kind, (Additive)additive, quality, count);
        }

        void DropFactory()
        {
            if (m_Factory != null && m_IsAuthority)
            {
                m_Factory.Changed -= OnServerFactoryChanged;
                m_Factory.Sold -= OnServerSold;
            }

            m_Factory = null;
            m_IsAuthority = false;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_StateHandlerRegistered)
            {
                m_StateHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }

            if (m_RollHandlerRegistered)
            {
                m_RollHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_RollMessage);
            }

            if (m_InteractHandlerRegistered)
            {
                m_InteractHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_InteractMessage);
            }
        }
    }
}
