using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using CircusGame.Night;
using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Economy
{
    /// <summary>
    /// Runs the phone shop in a session. Any player can ask to buy from their phone, but only the server decides:
    /// it checks the item and pays with clean money from <see cref="SharedWalletNetwork"/>'s wallet, then tells the
    /// buyer the result and sends every client the crew's items. A client never changes money or items itself.
    /// Uses named messages, like <see cref="SharedWalletNetwork"/>, because the scene has no networked objects yet.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhoneShopNetwork : MonoBehaviour
    {
        const string k_BuyRequestMessage = "CircusGame.Economy.BuyRequest";
        const string k_BuyResultMessage = "CircusGame.Economy.BuyResult";
        const string k_ItemsMessage = "CircusGame.Economy.CrewItems";
        const int k_MaxMessageBytes = 8192;

        readonly PhoneShop m_Shop = new PhoneShop(ShopCatalog.CreateBraila())
        {
            ReservedClean = () => CircusGame.Hire.HireNetwork.Current != null && CircusGame.Hire.HireNetwork.Current.Rent.IsOwed ? CircusGame.Hire.HireTuning.RentLei : 0L,
        };
        readonly CrewItems m_Items = new CrewItems();

        NetworkManager m_NetworkManager;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlersRegistered;
        bool m_HasItems;

        /// <summary>The shop in the running scene, for the phone UI.</summary>
        public static PhoneShopNetwork Current { get; private set; }

        public ShopCatalog Catalog => m_Shop.Catalog;

        /// <summary>
        /// Server only: hooks another system's effect to an item (see <see cref="PhoneShop.SetEffect"/>).
        /// Clients don't need it; the server decides what is for sale.
        /// </summary>
        public void SetEffect(string itemId, Func<bool> canApply, Func<bool> apply) => m_Shop.SetEffect(itemId, canApply, apply);

        /// <summary>The crew's items. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public CrewItems Items => m_Items;

        /// <summary>True while in a session and the crew's items are known on this machine.</summary>
        public bool IsReady => m_HasItems && m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>Raised on the buyer's machine when the server has answered one of its purchases.</summary>
        public event Action<PurchaseResult, string> PurchaseAnswered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;

            // The bigger hidden crate is the truck's own upgrade (M4-11, #77): only for sale while the truck exists
            // and isn't upgraded yet, and the truck does the upgrade once the crew has paid.
            m_Shop.SetEffect(ShopCatalog.BiggerStashId,
                () => TruckController.Current != null && TruckController.Current.Stash != null && !TruckController.Current.Stash.IsUpgraded,
                () => TruckController.Current != null && TruckController.Current.TryUpgradeStash());

            // Truck level 2 (LB-1, #76): only for sale while the truck can still level up.
            m_Shop.SetEffect(ShopCatalog.TruckLevelTwoId,
                () => TruckController.Current != null && TruckController.Current.Levels != null && !TruckController.Current.Levels.IsMaxLevel,
                () => TruckController.Current != null && TruckController.Current.TryLevelUp());

            RegisterCrewHires();

            // Back room expansions (#38): the factory unlocks them once the crew has paid.
            RegisterExpansion(ShopCatalog.BigTopRoomId, Expansion.BigTopRoom);
            RegisterExpansion(ShopCatalog.RollingMachineId, Expansion.RollingMachine);
            RegisterExpansion(ShopCatalog.BiggerRackId, Expansion.BiggerRack);
            RegisterExpansion(ShopCatalog.SecretRoomId, Expansion.SecretRoom);
            RegisterExpansion(ShopCatalog.CigarBenchId, Expansion.CigarBench);
        }

        void RegisterExpansion(string itemId, Expansion expansion)
        {
            m_Shop.SetEffect(itemId,
                // The extras for the real back room can only be bought once the crew has it (LOT-7).
                () => HireFactory() != null && !HireFactory().Expansions.Has(expansion)
                      && (expansion == Expansion.BigTopRoom || HireFactory().Expansions.Has(Expansion.BigTopRoom)),
                () => HireFactory() != null && HireFactory().UnlockExpansion(expansion));
        }

        /// <summary>Crew hires (CR-1): the back room's roster must have room, and hires the artist once the crew has paid.</summary>
        void RegisterCrewHires()
        {
            for (var i = 1; i < CrewDefinition.All.Count; i++)
            {
                var id = (CrewId)i;
                m_Shop.SetEffect(CrewRoster.ShopItemId(id),
                    () => HireFactory() != null && HireFactory().Roster.Check(id) == HireResult.Hired,
                    () => HireFactory() != null && HireFactory().HireCrew(id) == HireResult.Hired);
            }
        }

        static BackRoomFactory HireFactory() => BackRoomNetwork.Current != null ? BackRoomNetwork.Current.Factory : null;

        /// <summary>Hooks the shop to the session's network manager. Call once, right after adding the component.</summary>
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

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Says whether buying the item would work with what this machine knows. The server checks again.</summary>
        public PurchaseResult Check(string itemId)
        {
            var wallet = SharedWalletNetwork.Current;
            if (!IsReady || wallet == null || !wallet.HasBalance)
            {
                return PurchaseResult.NotAvailable;
            }

            // The effect predicates read server-only state (the truck's crate and level), so a client skips them.
            return m_Shop.Check(itemId, wallet.Balance, m_Items, m_NetworkManager.IsServer);
        }

        /// <summary>Asks the server to buy the item. The answer comes back through <see cref="PurchaseAnswered"/>.</summary>
        public void RequestBuy(string itemId)
        {
            if (!IsReady || string.IsNullOrEmpty(itemId))
            {
                PurchaseAnswered?.Invoke(PurchaseResult.NotAvailable, itemId);
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                PurchaseAnswered?.Invoke(Buy(itemId), itemId);
                return;
            }

            var writer = new FastBufferWriter(64, Allocator.Temp, k_MaxMessageBytes);
            using (writer)
            {
                writer.WriteValueSafe(itemId);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_BuyRequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void OnServerStarted()
        {
            // A new session starts with no items, like the empty wallet.
            m_Items.ReplaceAll(null);
            m_HasItems = true;
            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_BuyRequestMessage, ReceiveBuyRequest);
                m_ServerHandlerRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to send the crew's items.
            m_HasItems = false;
            m_Items.ReplaceAll(null);
            if (!m_ClientHandlersRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_BuyResultMessage, ReceiveBuyResult);
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_ItemsMessage, ReceiveItems);
                m_ClientHandlersRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendItems(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_HasItems = false;
            m_Items.ReplaceAll(null);
        }

        /// <summary>Server only: runs a purchase and tells every client about the crew's new items.</summary>
        PurchaseResult Buy(string itemId)
        {
            var walletNetwork = SharedWalletNetwork.Current;
            var wallet = walletNetwork != null ? walletNetwork.Wallet : null;
            if (wallet == null)
            {
                return PurchaseResult.NotAvailable;
            }

            var result = m_Shop.TryBuy(itemId, wallet, m_Items);
            if (result == PurchaseResult.Bought)
            {
                SendItemsToAll();
            }

            return result;
        }

        /// <summary>
        /// Server only: uses up one of a consumable the crew owns (for example the posters when a show ends) and tells
        /// every client. Returns false if the crew has none or this machine isn't the server.
        /// </summary>
        public bool TryUseServer(string itemId)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer || !m_Items.TryUse(itemId))
            {
                return false;
            }

            SendItemsToAll();
            return true;
        }

        void SendItemsToAll()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendItems(clientId);
                }
            }
        }

        void ReceiveBuyRequest(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId ||
                !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out string itemId);
            var result = Buy(itemId);

            var writer = new FastBufferWriter(64, Allocator.Temp, k_MaxMessageBytes);
            using (writer)
            {
                writer.WriteValueSafe((byte)result);
                writer.WriteValueSafe(itemId ?? string.Empty);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_BuyResultMessage, senderClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveBuyResult(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte result);
            reader.ReadValueSafe(out string itemId);
            PurchaseAnswered?.Invoke((PurchaseResult)result, itemId);
        }

        void SendItems(ulong clientId)
        {
            var writer = new FastBufferWriter(256, Allocator.Temp, k_MaxMessageBytes);
            using (writer)
            {
                writer.WriteValueSafe(m_Items.Counts.Count);
                foreach (var pair in m_Items.Counts)
                {
                    writer.WriteValueSafe(pair.Key);
                    writer.WriteValueSafe(pair.Value);
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_ItemsMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveItems(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int count);
            if (count < 0 || count > 1024)
            {
                Debug.LogWarning($"Ignored a crew item list with {count} entries.");
                return;
            }

            var counts = new List<KeyValuePair<string, int>>(count);
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out string itemId);
                reader.ReadValueSafe(out int itemCount);
                counts.Add(new KeyValuePair<string, int>(itemId, itemCount));
            }

            m_Items.ReplaceAll(counts);
            m_HasItems = true;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_BuyRequestMessage);
            }

            if (m_ClientHandlersRegistered)
            {
                m_ClientHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_BuyResultMessage);
                messaging?.UnregisterNamedMessageHandler(k_ItemsMessage);
            }
        }
    }
}
