using System;
using CircusGame.DayNight;
using CircusGame.Economy;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Coupling
{
    /// <summary>
    /// Runs the phone's marketing page in a session (#85). Any player can ask to book a promotion, but only the server
    /// decides: it pays with clean money from <see cref="SharedWalletNetwork"/>'s wallet, remembers the booking in a
    /// <see cref="MarketingCampaign"/>, tells the buyer the result and sends every client the booking. <see cref="RunDirector"/>
    /// asks it for the fill bonus when a show ends. Named messages like <see cref="PhoneShopNetwork"/>, because the scene has no
    /// networked objects. Added by <see cref="MarketingInstaller"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MarketingNetwork : MonoBehaviour
    {
        const string k_BookRequestMessage = "CircusGame.Marketing.BookRequest";
        const string k_BookResultMessage = "CircusGame.Marketing.BookResult";
        const string k_StateMessage = "CircusGame.Marketing.State";

        readonly MarketingCampaign m_Campaign = new MarketingCampaign(PromotionCatalog.CreateBraila());

        NetworkManager m_NetworkManager;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlersRegistered;
        bool m_HasState;
        int m_LastDay;

        /// <summary>The marketing in the running scene, for the phone UI and the run.</summary>
        public static MarketingNetwork Current { get; private set; }

        /// <summary>The booking. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public MarketingCampaign Campaign => m_Campaign;

        public PromotionCatalog Catalog => m_Campaign.Catalog;

        /// <summary>True while in a session and the booking is known on this machine.</summary>
        public bool IsReady => m_HasState && m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>Raised on the buyer's machine when the server has answered a booking: result, promotion id and the day it is for.</summary>
        public event Action<MarketingResult, string, int> BookingAnswered;

        /// <summary>Raised on every machine when the booking changed.</summary>
        public event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the marketing to the session's network manager. Call once, right after adding the component.</summary>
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

        void Update()
        {
            // Server: a promotion for an earlier day lapses when the run moves to a new day.
            if (!IsReady || !m_NetworkManager.IsServer)
            {
                return;
            }

            var run = RunDirector.Current;
            if (run == null || !run.IsReady || run.State.DayNumber == m_LastDay)
            {
                return;
            }

            m_LastDay = run.State.DayNumber;
            if (m_Campaign.StartDay(m_LastDay))
            {
                BroadcastState();
            }
        }

        /// <summary>Says whether booking would work with what this machine knows. The server checks again.</summary>
        public MarketingResult Check(string promotionId)
        {
            var wallet = SharedWalletNetwork.Current;
            var run = RunDirector.Current;
            if (!IsReady || wallet == null || !wallet.HasBalance || run == null || !run.IsReady)
            {
                return MarketingResult.NotAvailable;
            }

            return m_Campaign.Check(promotionId, wallet.Balance, run.State.DayNumber);
        }

        /// <summary>The day of the show a promotion bought now would be for, as this machine sees it.</summary>
        public int TargetDayNow()
        {
            var run = RunDirector.Current;
            return run != null && run.IsReady ? MarketingCampaign.TargetDayFor(run.State.DayNumber, CurrentStartLock()) : 0;
        }

        /// <summary>Asks the server to book the promotion. The answer comes back through <see cref="BookingAnswered"/>.</summary>
        public void RequestBook(string promotionId)
        {
            if (!IsReady || string.IsNullOrEmpty(promotionId))
            {
                BookingAnswered?.Invoke(MarketingResult.NotAvailable, promotionId, 0);
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                var result = Book(promotionId);
                BookingAnswered?.Invoke(result, promotionId, m_Campaign.TargetDay);
                return;
            }

            var writer = new FastBufferWriter(64, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(promotionId);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_BookRequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Server only: the extra fill the show on this day gets from a booked promotion.</summary>
        public double FillBonusServer(int dayNumber) =>
            m_NetworkManager != null && m_NetworkManager.IsServer ? m_Campaign.FillBonusFor(dayNumber) : 0.0;

        /// <summary>Server only: the show on this day is played, so its promotion is used up.</summary>
        public void ConsumeServer(int dayNumber)
        {
            if (m_NetworkManager != null && m_NetworkManager.IsServer && m_Campaign.Consume(dayNumber))
            {
                BroadcastState();
            }
        }

        // ---------------------------------------------------------------- Server

        void OnServerStarted()
        {
            // A new session starts with nothing booked, like the empty wallet.
            m_Campaign.Restore(null, 0);
            m_LastDay = 0;
            m_HasState = true;
            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_BookRequestMessage, ReceiveBookRequest);
                m_ServerHandlerRegistered = true;
            }

            Changed?.Invoke();
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_HasState && m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        MarketingResult Book(string promotionId)
        {
            var walletNetwork = SharedWalletNetwork.Current;
            var wallet = walletNetwork != null ? walletNetwork.Wallet : null;
            var run = RunDirector.Current;
            if (wallet == null || run == null || !run.IsReady)
            {
                return MarketingResult.NotAvailable;
            }

            var result = m_Campaign.TryBook(promotionId, wallet, run.State.DayNumber, CurrentStartLock());
            if (result == MarketingResult.Booked)
            {
                BroadcastState();
            }

            return result;
        }

        // Same rule as RunDirector.Update: the show can start today, or the booking is for tomorrow (TM-5).
        ShowStartLock CurrentStartLock()
        {
            var run = RunDirector.Current;
            if (run == null || !run.IsReady)
            {
                return ShowStartLock.Night;
            }

            var cycle = DayNightCycle.Current;
            return cycle != null && cycle.IsRunning
                ? run.State.StartLock(!cycle.State.IsNight, cycle.State.SecondsLeftInPhase)
                : run.State.ShowPlayedToday ? ShowStartLock.AlreadyPlayed : ShowStartLock.Open;
        }

        void ReceiveBookRequest(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId ||
                !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out string promotionId);
            var result = Book(promotionId);

            var writer = new FastBufferWriter(64, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)result);
                writer.WriteValueSafe(promotionId ?? string.Empty);
                writer.WriteValueSafe(m_Campaign.TargetDay);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_BookResultMessage, senderClientId, writer, NetworkDelivery.ReliableSequenced);
            }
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

            Changed?.Invoke();
        }

        void SendState(ulong clientId)
        {
            var writer = new FastBufferWriter(64, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Campaign.BookedId ?? string.Empty);
                writer.WriteValueSafe(m_Campaign.TargetDay);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        // ---------------------------------------------------------------- Client

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to send the booking.
            m_HasState = false;
            m_Campaign.Restore(null, 0);
            if (!m_ClientHandlersRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_BookResultMessage, ReceiveBookResult);
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlersRegistered = true;
            }
        }

        void ReceiveBookResult(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte result);
            reader.ReadValueSafe(out string promotionId);
            reader.ReadValueSafe(out int targetDay);
            BookingAnswered?.Invoke((MarketingResult)result, promotionId, targetDay);
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out string bookedId);
            reader.ReadValueSafe(out int targetDay);
            m_Campaign.Restore(bookedId, targetDay);
            m_HasState = true;
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- Shared

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_HasState = false;
            m_LastDay = 0;
            m_Campaign.Restore(null, 0);
            Changed?.Invoke();
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_BookRequestMessage);
            }

            if (m_ClientHandlersRegistered)
            {
                m_ClientHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_BookResultMessage);
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }
    }
}
