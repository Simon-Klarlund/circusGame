using System;
using CircusGame.Bootstrap;
using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Progress;
using CircusGame.Show;
using CircusGame.Travel;
using CircusGame.Vehicles;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Progress
{
    /// <summary>
    /// The crew's progress through Braila (issues #5, #60, #6): the debt to the tobacco baron, the crew level and the
    /// step of leaving Braila (Q36). Only the server owns the state (<see cref="TobaccoDebt"/>, <see cref="CrewLevels"/>
    /// and the stats); it sends a snapshot to every client as a named message, like <see cref="SharedWalletNetwork"/>.
    /// A client can ask to pay an instalment (the server pays it from the shared clean money); only the host can leave
    /// Braila, and only when all three requirements are met. Crew XP comes from finished shows and from nights in
    /// which the crew sold at least one pack (BR-1).
    /// A host started with <c>-finale</c> plays the finale instead (issue #9, FN-1 to FN-6): only the last instalment is
    /// left, the baron takes it after a successful show (<see cref="FinaleRun"/>), and paying it ends the game.
    /// After that the host can start a new season (issue #10, see <c>BrailaProgressNetwork.Season.cs</c>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class BrailaProgressNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Progress.State";
        const string k_PayRequestMessage = "CircusGame.Progress.PayRequest";
        const string k_PayResultMessage = "CircusGame.Progress.PayResult";

        readonly TobaccoDebt m_Debt = new TobaccoDebt();
        readonly CrewLevels m_Crew = new CrewLevels();
        readonly FinaleRun m_Finale = new FinaleRun();

        NetworkManager m_NetworkManager;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlersRegistered;
        bool m_HasState;

        // Server bookkeeping.
        ShowResults m_LastSeenResults;
        bool m_WasNight;
        bool m_SoldThisNight;
        long m_LastDirty;
        bool m_HasLastDirty;

        /// <summary>The progress in the running scene, for the phone and the demo-end screen.</summary>
        public static BrailaProgressNetwork Current { get; private set; }

        /// <summary>The debt. Authoritative on the server, a copy of the paid amount on clients. Read it, don't change it.</summary>
        public TobaccoDebt Debt => m_Debt;

        /// <summary>The crew level. Authoritative on the server, a copy of the XP on clients. Read it, don't change it.</summary>
        public CrewLevels Crew => m_Crew;

        /// <summary>The finale. Only used while <see cref="IsFinale"/>. Read it, don't change it.</summary>
        public FinaleRun Finale => m_Finale;

        /// <summary>True when this session plays the finale instead of Braila (host started with <c>-finale</c>).</summary>
        public bool IsFinale { get; private set; }

        /// <summary>True once the host has left Braila: the demo is over.</summary>
        public bool HasLeft { get; private set; }

        /// <summary>Shows finished in this session.</summary>
        public int ShowsPlayed { get; private set; }

        /// <summary>Shows that succeeded.</summary>
        public int ShowsWon { get; private set; }

        /// <summary>Nights in which the crew sold at least one pack.</summary>
        public int NightsWorked { get; private set; }

        /// <summary>The day the crew left on, or 0 while still in Braila.</summary>
        public int DaysSpent { get; private set; }

        /// <summary>True while in a session and the state is known on this machine.</summary>
        public bool IsReady => m_HasState && m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>True on the host, the only machine that may leave Braila.</summary>
        public bool IsHost => m_NetworkManager != null && m_NetworkManager.IsListening && m_NetworkManager.IsServer;

        /// <summary>Raised on every machine when anything in the progress changed.</summary>
        public event Action Changed;

        /// <summary>Raised on the payer's machine when the server has answered a payment, with the amount asked for.</summary>
        public event Action<DebtPaymentResult, long> PaymentAnswered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the progress to the session's network manager. Call once, right after adding the component.</summary>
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

        /// <summary>What it takes to leave Braila, from what this machine knows (Q36).</summary>
        public LeaveTownRequirement GetRequirement()
        {
            var truck = TruckController.Current;
            return LeaveTownRequirement.ForBraila(truck != null ? truck.Level : 1, m_Crew.Level, m_Debt.FirstPaymentMade);
        }

        /// <summary>Asks the server to pay the next instalment. The answer comes back through <see cref="PaymentAnswered"/>.</summary>
        public void RequestPay()
        {
            if (!IsReady)
            {
                PaymentAnswered?.Invoke(DebtPaymentResult.NotAvailable, 0);
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                var amount = m_Debt.NextPaymentLei;
                PaymentAnswered?.Invoke(Pay(), amount);
                return;
            }

            var writer = new FastBufferWriter(8, Allocator.Temp);
            using (writer)
            {
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_PayRequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Host only: leaves Braila if all three requirements are met. Returns false otherwise.</summary>
        public bool TryLeaveBraila()
        {
            if (!IsReady || !m_NetworkManager.IsServer || HasLeft || IsFinale || !GetRequirement().AllMet)
            {
                return false;
            }

            // The road trip (#80, VJ-5) comes first: the demo end shows when it is over. Switched off, it ends right away.
            var roadTrip = RoadTripNetwork.Current;
            if (RoadTrip.Enabled && roadTrip != null)
            {
                return roadTrip.TryBegin(CompleteLeaving);
            }

            Debug.Log($"[RoadTrip] Skipped (RoadTrip.Enabled = {RoadTrip.Enabled}), going straight to the demo end.");
            CompleteLeaving();
            return true;
        }

        void CompleteLeaving()
        {
            if (HasLeft)
            {
                return;
            }

            HasLeft = true;
            var cycle = DayNightCycle.Current;
            DaysSpent = cycle != null && cycle.IsRunning ? cycle.State.DayNumber : 1;
            Changed?.Invoke();
            BroadcastState();
        }

        void Update()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || !m_NetworkManager.IsServer || HasLeft)
            {
                return;
            }

            // A finished show gives XP once. LastResults is replaced by a new object for each show.
            var results = ShowDirector.LastResults;
            if (results != null && !ReferenceEquals(results, m_LastSeenResults))
            {
                ShowsPlayed++;
                if (results.Success)
                {
                    ShowsWon++;
                }

                m_Crew.AwardShow(results.Success);
                if (IsFinale)
                {
                    m_Finale.RecordShow(results.Success);
                }

                BroadcastState();
            }

            m_LastSeenResults = results;

            // A night gives XP when the crew sold something (dirty money rose during it) and the night ends.
            var cycle = DayNightCycle.Current;
            var wallet = SharedWalletNetwork.Current;
            if (wallet != null && wallet.HasBalance)
            {
                var dirty = wallet.Balance.Dirty;
                if (m_HasLastDirty && dirty > m_LastDirty && m_WasNight)
                {
                    m_SoldThisNight = true;
                }

                m_LastDirty = dirty;
                m_HasLastDirty = true;
            }

            if (cycle != null && cycle.IsRunning)
            {
                var isNight = cycle.State.IsNight;
                if (m_WasNight && !isNight && m_SoldThisNight)
                {
                    NightsWorked++;
                    m_Crew.AwardNight();
                    BroadcastState();
                }

                if (isNight && !m_WasNight)
                {
                    m_SoldThisNight = false;
                }

                m_WasNight = isNight;
            }
        }

        /// <summary>Server only: pays the first instalment. The demo takes no more than that in Braila (BR-4).</summary>
        DebtPaymentResult Pay()
        {
            var walletNetwork = SharedWalletNetwork.Current;
            if (walletNetwork == null || walletNetwork.Wallet == null || HasLeft)
            {
                return DebtPaymentResult.NotAvailable;
            }

            if (IsFinale)
            {
                var finalResult = m_Finale.TryPayFinal(m_Debt, walletNetwork.Wallet);
                if (finalResult == DebtPaymentResult.Paid)
                {
                    var cycle = DayNightCycle.Current;
                    DaysSpent = cycle != null && cycle.IsRunning ? cycle.State.DayNumber : 1;
                    ServerFinishSeason();
                    BroadcastState();
                }

                return finalResult;
            }

            if (m_Debt.FirstPaymentMade)
            {
                return DebtPaymentResult.NothingToPay;
            }

            var result = m_Debt.TryPayInstallment(walletNetwork.Wallet);
            if (result == DebtPaymentResult.Paid)
            {
                Changed?.Invoke();
                BroadcastState();
            }

            return result;
        }

        void OnServerStarted()
        {
            // A new session starts with the whole debt unpaid and a level 1 crew.
            m_Debt.SetPaid(0);
            m_Crew.SetXp(0);
            m_Finale.Reset();
            ServerStartSeasonSession();
            IsFinale = LaunchOptions.Parse(Environment.GetCommandLineArgs()).Finale;
            if (IsFinale)
            {
                FinaleRun.PrepareDebt(m_Debt);
                Debug.Log("[Finale] Started with -finale: only the last instalment is left, the baron waits for a successful show.");
            }

            HasLeft = false;
            ShowsPlayed = 0;
            ShowsWon = 0;
            NightsWorked = 0;
            DaysSpent = 0;
            m_LastSeenResults = ShowDirector.LastResults;
            m_WasNight = false;
            m_SoldThisNight = false;
            m_HasLastDirty = false;
            m_HasState = true;
            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_PayRequestMessage, ReceivePayRequest);
                m_ServerHandlerRegistered = true;
            }

            Changed?.Invoke();
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to send the state.
            m_HasState = false;
            m_Season.SetState(1, false, 0, 0, 0);
            if (!m_ClientHandlersRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_PayResultMessage, ReceivePayResult);
                m_ClientHandlersRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            m_HasState = false;
        }

        void BroadcastState()
        {
            Changed?.Invoke();
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                }
            }
        }

        void SendState(ulong clientId)
        {
            var writer = new FastBufferWriter(96, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Debt.PaidLei);
                writer.WriteValueSafe(m_Crew.Xp);
                writer.WriteValueSafe(HasLeft);
                writer.WriteValueSafe(ShowsPlayed);
                writer.WriteValueSafe(ShowsWon);
                writer.WriteValueSafe(NightsWorked);
                writer.WriteValueSafe(DaysSpent);
                writer.WriteValueSafe(IsFinale);
                writer.WriteValueSafe((byte)m_Finale.Phase);
                writer.WriteValueSafe(m_Finale.ShowsPlayed);
                writer.WriteValueSafe(m_Finale.ShowsFailed);
                WriteSeason(writer);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out long paid);
            reader.ReadValueSafe(out int xp);
            reader.ReadValueSafe(out bool hasLeft);
            reader.ReadValueSafe(out int shows);
            reader.ReadValueSafe(out int showsWon);
            reader.ReadValueSafe(out int nights);
            reader.ReadValueSafe(out int days);
            reader.ReadValueSafe(out bool isFinale);
            reader.ReadValueSafe(out byte finalePhase);
            reader.ReadValueSafe(out int finaleShows);
            reader.ReadValueSafe(out int finaleFailed);
            ReadSeason(reader);

            m_Debt.SetPaid(paid);
            m_Crew.SetXp(xp);
            HasLeft = hasLeft;
            ShowsPlayed = shows;
            ShowsWon = showsWon;
            NightsWorked = nights;
            DaysSpent = days;
            IsFinale = isFinale;
            m_Finale.SetState((FinalePhase)finalePhase, finaleShows, finaleFailed);
            m_HasState = true;
            Changed?.Invoke();
        }

        void ReceivePayRequest(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId ||
                !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            var amount = m_Debt.NextPaymentLei;
            var result = Pay();

            var writer = new FastBufferWriter(16, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)result);
                writer.WriteValueSafe(amount);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_PayResultMessage, senderClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceivePayResult(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte result);
            reader.ReadValueSafe(out long amount);
            PaymentAnswered?.Invoke((DebtPaymentResult)result, amount);
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_PayRequestMessage);
            }

            if (m_ClientHandlersRegistered)
            {
                m_ClientHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
                messaging?.UnregisterNamedMessageHandler(k_PayResultMessage);
            }
        }
    }
}
