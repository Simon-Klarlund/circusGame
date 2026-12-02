using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Abilities
{
    /// <summary>
    /// Keeps every player's ability inventory (#71, #72). Only the server owns the real <see cref="AbilityInventories"/>:
    /// players ask to use a slot or to swap in a pending offer with named messages, the server decides, and each owner
    /// gets their own inventory back as a named message (nobody sees other players' slots). When an ability is used,
    /// the server tells everybody, so every machine can play the effect and fill its own <see cref="AbilityEffects"/>
    /// for the static queries in <see cref="AbilityEffectQuery"/>. Other systems on the host hand out abilities with
    /// <see cref="GrantAbility"/>. Uses named messages like the shared wallet, because the scene has no networked objects.
    /// Pranks (#73) and their lobby setting are in <c>AbilityNetwork.Pranks.cs</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class AbilityNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Abilities.State";
        const string k_UseMessage = "CircusGame.Abilities.Use";
        const string k_ResolveMessage = "CircusGame.Abilities.Resolve";
        const string k_UsedMessage = "CircusGame.Abilities.Used";
        const string k_GrantedMessage = "CircusGame.Abilities.Granted";
        const string k_EffectsMessage = "CircusGame.Abilities.Effects";
        const int k_MaxEffects = 64;
        const byte k_Decline = 255;

        NetworkManager m_NetworkManager;
        AbilityInventories m_Server;
        AbilityInventory m_Mine = new AbilityInventory();
        readonly AbilityEffects m_Effects = new AbilityEffects();
        bool m_ServerHandlersRegistered;
        bool m_ClientHandlersRegistered;

        /// <summary>The ability system in the running scene.</summary>
        public static AbilityNetwork Current { get; private set; }

        /// <summary>True on the host, the only machine that decides.</summary>
        public bool IsAuthority => m_Server != null;

        /// <summary>True while in a session.</summary>
        public bool IsReady => m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>This machine's client id.</summary>
        public ulong LocalClientId => m_NetworkManager != null ? m_NetworkManager.LocalClientId : 0;

        /// <summary>The local player's inventory: the real one on the host, the server's copy on a client.</summary>
        public AbilityInventory Mine => m_Mine;

        /// <summary>The running effects of every player, as far as this machine knows.</summary>
        public AbilityEffects Effects => m_Effects;

        /// <summary>Raised on every machine with a Danish line to show, for example after getting or using an ability.</summary>
        public event Action<string> Notice;

        /// <summary>Raised on every machine when anybody uses an ability, so a view can play the effect.</summary>
        public event Action<ulong, AbilityDefinition> AbilityUsed;

        /// <summary>Raised on every machine after <see cref="AbilityUsed"/> for a prank: user, target and the prank (#73).</summary>
        public event Action<ulong, ulong, AbilityDefinition> PrankLanded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the system to the session's network manager. Call once, right after adding the component.</summary>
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

            DropServer();

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// Host only: gives a player a random ability of the rarity the source stands for (Q40) and tells them.
        /// Returns false when this machine isn't the host or the pool had nothing.
        /// </summary>
        public bool GrantAbility(ulong clientId, AbilitySource source)
        {
            return m_Server != null && Announce(clientId, m_Server.GrantAbility(clientId, source));
        }

        /// <summary>
        /// Host only: gives a player one named ability, for example a town NPC's town-unique one (#74), and tells them.
        /// Returns false when this machine isn't the host, the id is unknown or there was no room (EV-2).
        /// </summary>
        public bool GrantSpecific(ulong clientId, string abilityId)
        {
            return m_Server != null && Announce(clientId, m_Server.GrantSpecific(clientId, abilityId));
        }

        /// <summary>Host only: the name of the ability the last successful grant gave, so a talk line can name it (#395).</summary>
        public string LastGrantedName { get; private set; }

        /// <summary>Tells the player what they got. False, and nothing said, when nothing was granted.</summary>
        bool Announce(ulong clientId, AbilityGrantOutcome outcome)
        {
            if (!outcome.Granted)
            {
                return false;
            }

            LastGrantedName = outcome.Ability?.Name;
            var text = AbilityTexts.Granted(outcome.Ability, outcome.Result != AbilityAddResult.Added);
            if (clientId == NetworkManager.ServerClientId)
            {
                Notice?.Invoke(text);
            }
            else
            {
                SendGranted(clientId, text);
            }

            return true;
        }

        /// <summary>
        /// Host only, called by the drop-off sale: small chance of a rare ability for the seller (EV-5). Does nothing on a
        /// client or without a session, so callers don't need to check.
        /// </summary>
        public static void ReportDeliverySold(ulong clientId)
        {
            var current = Current;
            if (current != null && current.m_Server != null && current.m_Server.RollDeliveryGrant())
            {
                current.GrantAbility(clientId, AbilitySource.Delivery);
            }
        }

        /// <summary>Asks to use a slot. The host decides; everybody sees the effect if it works.</summary>
        public void RequestUse(int slot)
        {
            if (!IsReady || slot < 0 || slot >= AbilityTuning.SlotCount)
            {
                return;
            }

            if (m_Server != null)
            {
                ServerUse(m_NetworkManager.LocalClientId, slot);
                return;
            }

            SendSlotRequest(k_UseMessage, (byte)slot);
        }

        /// <summary>Swaps the pending offer into a slot, or declines it with a negative slot.</summary>
        public void RequestResolve(int slot)
        {
            if (!IsReady || slot >= AbilityTuning.SlotCount)
            {
                return;
            }

            if (m_Server != null)
            {
                ServerResolve(m_NetworkManager.LocalClientId, slot < 0 ? k_Decline : (byte)slot);
                return;
            }

            SendSlotRequest(k_ResolveMessage, slot < 0 ? k_Decline : (byte)slot);
        }

        void OnServerStarted()
        {
            // A new session starts with empty inventories. Saving them between sessions comes later.
            DropServer();
            m_Server = new AbilityInventories();
            m_Server.Changed += OnServerInventoryChanged;
            m_Mine = m_Server.Get(NetworkManager.ServerClientId);

            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_ServerHandlersRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_UseMessage, ReceiveUse);
                messaging.RegisterNamedMessageHandler(k_ResolveMessage, ReceiveResolve);
                m_ServerHandlersRegistered = true;
            }

            ServerStartPranks();
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_Mine = new AbilityInventory();
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging != null && !m_ClientHandlersRegistered)
            {
                messaging.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                messaging.RegisterNamedMessageHandler(k_UsedMessage, ReceiveUsed);
                messaging.RegisterNamedMessageHandler(k_GrantedMessage, ReceiveGranted);
                messaging.RegisterNamedMessageHandler(k_EffectsMessage, ReceiveEffects);
                messaging.RegisterNamedMessageHandler(k_PrankModeMessage, ReceivePrankMode);
                m_ClientHandlersRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_Server != null && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
                SendEffects(clientId);
                SendPrankMode(clientId);
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_Server != null && clientId != NetworkManager.ServerClientId)
            {
                m_Server.Remove(clientId);
            }

            m_Effects.RemovePlayer(clientId);
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            DropServer();
            m_Effects.Clear();
            m_Mine = new AbilityInventory();
            m_PrankMode = PrankMode.OutsideShows;
        }

        void DropServer()
        {
            if (m_Server != null)
            {
                m_Server.Changed -= OnServerInventoryChanged;
                m_Server = null;
            }
        }

        void OnServerInventoryChanged(ulong clientId)
        {
            if (clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        void ServerUse(ulong clientId, int slot)
        {
            if (m_Server == null)
            {
                return;
            }

            var inventory = m_Server.Get(clientId);
            // A prank needs a target and the lobby's go-ahead before it is spent, so a miss costs no cooldown (PK-2).
            var target = clientId;
            var slotted = inventory.Get(slot);
            if (slotted != null && slotted.IsPrank && inventory.CooldownLeft(slot, Time.timeAsDouble) <= 0f &&
                !ServerTryAimPrank(clientId, out target))
            {
                return;
            }

            if (inventory.Use(slot, Time.timeAsDouble, out var ability) != AbilityUseResult.Used)
            {
                return;
            }

            // The server applies the effect that only it can: waking the crew (one tiny hook in the back room).
            if (ability.Effect == AbilityEffectKind.WakeCrew)
            {
                var factory = CircusGame.Night.BackRoomNetwork.Current != null ? CircusGame.Night.BackRoomNetwork.Current.Factory : null;
                factory?.WakeAllCrew();
            }

            ApplyUsed(clientId, target, ability);

            foreach (var other in m_NetworkManager.ConnectedClientsIds)
            {
                if (other != NetworkManager.ServerClientId)
                {
                    var writer = new FastBufferWriter(24, Allocator.Temp);
                    using (writer)
                    {
                        writer.WriteValueSafe(clientId);
                        writer.WriteValueSafe(target);
                        writer.WriteValueSafe((byte)AbilityCatalog.IndexOf(ability.Id));
                        m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_UsedMessage, other, writer, NetworkDelivery.ReliableSequenced);
                    }
                }
            }
        }

        void ServerResolve(ulong clientId, byte slot)
        {
            if (m_Server == null)
            {
                return;
            }

            var inventory = m_Server.Get(clientId);
            if (slot == k_Decline)
            {
                inventory.DeclinePending();
            }
            else if (!inventory.ResolvePending(slot) && clientId == NetworkManager.ServerClientId)
            {
                Notice?.Invoke("That ability can't replace a rarer one.");
            }
        }

        /// <summary>
        /// On every machine: starts the timed effect and lets views play the flourish. A prank's effect runs on its
        /// target; every other ability's target is the user.
        /// </summary>
        void ApplyUsed(ulong clientId, ulong target, AbilityDefinition ability)
        {
            m_Effects.Activate(ability.IsPrank ? target : clientId, ability, Time.timeAsDouble);
            AbilityUsed?.Invoke(clientId, ability);
            if (ability.IsPrank)
            {
                PrankLanded?.Invoke(clientId, target, ability);
            }
        }

        void SendState(ulong clientId)
        {
            var inventory = m_Server.Get(clientId);
            var now = Time.timeAsDouble;
            var size = AbilityTuning.SlotCount * (sizeof(byte) + sizeof(float)) + sizeof(byte);
            var writer = new FastBufferWriter(size + 16, Allocator.Temp);
            using (writer)
            {
                for (var i = 0; i < AbilityTuning.SlotCount; i++)
                {
                    var ability = inventory.Get(i);
                    writer.WriteValueSafe((byte)(ability == null ? 0 : AbilityCatalog.IndexOf(ability.Id) + 1));
                }

                for (var i = 0; i < AbilityTuning.SlotCount; i++)
                {
                    writer.WriteValueSafe(inventory.CooldownLeft(i, now));
                }

                writer.WriteValueSafe((byte)(inventory.Pending == null ? 0 : AbilityCatalog.IndexOf(inventory.Pending.Id) + 1));
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Tells a late joiner which effects are running right now and for how long.</summary>
        void SendEffects(ulong clientId)
        {
            var active = m_Effects.Snapshot(Time.timeAsDouble);
            if (active.Count > k_MaxEffects)
            {
                active.RemoveRange(k_MaxEffects, active.Count - k_MaxEffects);
            }

            if (active.Count == 0)
            {
                return;
            }

            var size = sizeof(byte) + active.Count * (sizeof(ulong) + sizeof(byte) + 2 * sizeof(float));
            var writer = new FastBufferWriter(size + 16, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)active.Count);
                foreach (var effect in active)
                {
                    writer.WriteValueSafe(effect.ClientId);
                    writer.WriteValueSafe((byte)effect.Kind);
                    writer.WriteValueSafe(effect.SecondsLeft);
                    writer.WriteValueSafe(effect.Magnitude);
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_EffectsMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void SendGranted(ulong clientId, string text)
        {
            var writer = new FastBufferWriter(256, Allocator.Temp, 1024);
            using (writer)
            {
                writer.WriteValueSafe(text);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_GrantedMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void SendSlotRequest(string message, byte slot)
        {
            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(slot);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(message, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        bool IsKnownClient(ulong senderClientId) =>
            m_NetworkManager.IsServer && senderClientId != NetworkManager.ServerClientId &&
            m_NetworkManager.ConnectedClients.ContainsKey(senderClientId);

        void ReceiveUse(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsKnownClient(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out byte slot);
            ServerUse(senderClientId, slot);
        }

        void ReceiveResolve(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsKnownClient(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out byte slot);
            ServerResolve(senderClientId, slot);
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            var ids = new string[AbilityTuning.SlotCount];
            var cooldowns = new float[AbilityTuning.SlotCount];
            for (var i = 0; i < ids.Length; i++)
            {
                reader.ReadValueSafe(out byte index);
                ids[i] = index == 0 ? null : AbilityCatalog.ByIndex(index - 1)?.Id;
            }

            for (var i = 0; i < cooldowns.Length; i++)
            {
                reader.ReadValueSafe(out float left);
                cooldowns[i] = left;
            }

            reader.ReadValueSafe(out byte pending);
            m_Mine.Load(ids, cooldowns, pending == 0 ? null : AbilityCatalog.ByIndex(pending - 1)?.Id, Time.timeAsDouble);
        }

        void ReceiveUsed(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out ulong clientId);
            reader.ReadValueSafe(out ulong target);
            reader.ReadValueSafe(out byte index);
            var ability = AbilityCatalog.ByIndex(index);
            if (ability != null)
            {
                ApplyUsed(clientId, target, ability);
            }
        }

        void ReceiveEffects(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte count);
            var now = Time.timeAsDouble;
            for (var i = 0; i < count && i < k_MaxEffects; i++)
            {
                reader.ReadValueSafe(out ulong clientId);
                reader.ReadValueSafe(out byte kind);
                reader.ReadValueSafe(out float secondsLeft);
                reader.ReadValueSafe(out float magnitude);
                // Load ignores unknown kinds and non-finite or non-positive times.
                m_Effects.Load(clientId, (AbilityEffectKind)kind, secondsLeft, magnitude, now);
            }
        }

        void ReceiveGranted(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out string text);
            Notice?.Invoke(text);
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (messaging != null)
            {
                if (m_ServerHandlersRegistered)
                {
                    messaging.UnregisterNamedMessageHandler(k_UseMessage);
                    messaging.UnregisterNamedMessageHandler(k_ResolveMessage);
                }

                if (m_ClientHandlersRegistered)
                {
                    messaging.UnregisterNamedMessageHandler(k_StateMessage);
                    messaging.UnregisterNamedMessageHandler(k_UsedMessage);
                    messaging.UnregisterNamedMessageHandler(k_GrantedMessage);
                    messaging.UnregisterNamedMessageHandler(k_EffectsMessage);
                    messaging.UnregisterNamedMessageHandler(k_PrankModeMessage);
                }
            }

            m_ServerHandlersRegistered = false;
            m_ClientHandlersRegistered = false;
        }
    }
}
