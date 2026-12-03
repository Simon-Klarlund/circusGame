using System;
using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Show;
using CircusGame.World;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Coupling
{
    /// <summary>
    /// Runs the coupling between day and night on the server (docs/milestone-4.md, sections 3 to 5 and 10): listens to
    /// the day/night cycle and to the end of the show, keeps the <see cref="RunState"/> (day number, today's show,
    /// Braila's reputation, today's laundering cap), pays the ticket sales as clean money into the shared wallet,
    /// launders when the host presses "Vask" on the <see cref="DayBoard"/>, locks "Start show" after today's show and
    /// in the last 3 minutes of the day (M4-8), and warms up the audience's start hype with the reputation.
    /// <para>
    /// Clients get a copy of the state as named messages, like <see cref="SharedWalletNetwork"/>, because the scene
    /// has no networked objects. Only the host launders (it is the server), so clients never send anything.
    /// Added by <see cref="CouplingInstaller"/>; it doesn't change the day/night cycle.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunDirector : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Coupling.RunState";
        const string k_DraftMessage = "CircusGame.Coupling.LaunderDraft";

        static readonly CouplingTuning s_Tuning = new CouplingTuning();

        // Towns travel by their index on the tour (#104), so the message stays small.
        static readonly TourRoute s_Tour = TourRoute.CreateTour();

        RunState m_State = new RunState(s_Tuning);
        NetworkManager m_NetworkManager;
        DayNightCycle m_Cycle;
        bool m_HasState;
        bool m_ServerHooked;
        bool m_ClientHandlersRegistered;
        long m_Draft;
        float m_DefaultStartHype;
        float m_DefaultIdlePerSecond;

        /// <summary>The run in the running scene, for the day board and other systems.</summary>
        public static RunDirector Current { get; private set; }

        /// <summary>Every number of the coupling. Shared by all machines; only the server's copy decides.</summary>
        public static CouplingTuning Tuning => s_Tuning;

        /// <summary>The run. Authoritative on the server, a copy on clients. Read it, don't change it.</summary>
        public RunState State => m_State;

        /// <summary>True while in a session and the run is known on this machine.</summary>
        public bool IsReady => m_HasState && m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>True on the host, the only machine that may launder.</summary>
        public bool IsAuthority => IsReady && m_NetworkManager.IsServer;

        /// <summary>The amount on the day board's slider, as the host last set it. Everyone sees it.</summary>
        public long LaunderDraft => m_Draft;

        /// <summary>Raised on every machine when the run or the slider changed.</summary>
        public event Action StateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
            m_DefaultStartHype = ShowDirector.Tuning.StartHype;
            m_DefaultIdlePerSecond = ShowDirector.Tuning.IdlePerSecond;
        }

        /// <summary>Hooks the run to the session's network manager. Call once, right after adding the component.</summary>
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
            }

            Unhook();
            HookCycle(null);

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            if (!IsReady)
            {
                ShowDirector.StartLockedReason = null;
                return;
            }

            HookCycle(DayNightCycle.Current);

            // Every machine works out the lock from the synced run and its own clock, so the prompt at the start
            // button says why; the server's copy is the one that refuses the start.
            var cycle = m_Cycle;
            var startLock = cycle != null && cycle.IsRunning
                ? m_State.StartLock(!cycle.State.IsNight, cycle.State.SecondsLeftInPhase)
                : m_State.ShowPlayedToday ? ShowStartLock.AlreadyPlayed : ShowStartLock.Open;
            ShowDirector.StartLockedReason = CouplingTexts.StartLockReason(startLock);

            if (m_NetworkManager.IsServer)
            {
                UpdateStartHype();
                UpdateDayHold();
            }
        }

        /// <summary>Host only: the day waits while the first show of day 1 is pending (#379).</summary>
        void UpdateDayHold()
        {
            if (m_Cycle == null)
            {
                return;
            }

            var preShow = CircusGame.PreShow.PreShowNetwork.Current;
            var director = ShowDirector.Instance;
            var running = (preShow != null && preShow.IsActive) || (director != null && director.InShow);
            m_Cycle.SetDayHold(m_State.HoldsDayForFirstShow(running) ? m_State.Tuning.FirstShowHoldSecondsBeforeNight : 0.0);
        }

        /// <summary>
        /// Host only: launders up to <paramref name="requested"/> lei of dirty money through today's ticket sales and
        /// closes today's cap (what is left is lost). Returns the amount laundered.
        /// </summary>
        public long RequestLaunder(long requested)
        {
            if (!IsAuthority || !m_State.LaunderOpen)
            {
                return 0;
            }

            var walletNetwork = SharedWalletNetwork.Current;
            var wallet = walletNetwork != null ? walletNetwork.Wallet : null;
            if (wallet == null)
            {
                return 0;
            }

            var amount = m_State.Launder(requested, wallet.Dirty);
            if (amount > 0 && !wallet.TryLaunder(amount))
            {
                // Can't happen: the run never asks for more than the dirty money. Keep the books straight anyway.
                Debug.LogWarning($"The wallet refused to launder {amount} lei.");
                amount = 0;
            }

            m_Draft = 0;
            Broadcast();
            return amount;
        }

        /// <summary>Host only: moves the day board's slider. Clients see it move.</summary>
        public void SetLaunderDraft(long amount)
        {
            if (!IsAuthority)
            {
                return;
            }

            var max = LaunderingModel.MaxLaunder(m_State.LaunderCap, DirtyMoney());
            var snapped = LaunderingModel.Snap(amount, max, s_Tuning);
            if (snapped == m_Draft)
            {
                return;
            }

            m_Draft = snapped;
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendDraft(clientId);
                }
            }

            StateChanged?.Invoke();
        }

        // ---------------------------------------------------------------- Server

        void OnServerStarted()
        {
            // A new session starts a new run, like the empty wallet. Saving between sessions comes later.
            m_State = new RunState(s_Tuning);
            m_Draft = 0;
            m_HasState = true;
            if (!m_ServerHooked)
            {
                ShowDirector.ShowFinished += OnShowFinished;
                m_ServerHooked = true;
            }

            StateChanged?.Invoke();
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_HasState && m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
                SendDraft(clientId);
            }
        }

        void OnPhaseChanged(DayNightState state)
        {
            if (!m_HasState || m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                return;
            }

            // A night belongs to the day before it, so the day number only moves at dawn.
            var changed = m_State.StartDay(state.DayNumber);
            if (state.IsNight && m_State.LaunderOpen)
            {
                m_State.CloseLaunderWindow();
                changed = true;
            }

            if (changed)
            {
                m_Draft = 0;
                Broadcast();
            }
        }

        void OnShowFinished(ShowOutcome outcome)
        {
            if (!m_HasState || m_NetworkManager == null || !m_NetworkManager.IsServer || outcome == null)
            {
                return;
            }

            var shop = PhoneShopNetwork.Current;
            var items = shop != null ? shop.Items : null;
            var benches = items != null ? items.Count(ShopCatalog.ExtraBenchId) : 0;
            var posters = items != null && items.Owns(ShopCatalog.PostersId);
            var marketing = MarketingNetwork.Current;
            var showDay = m_State.DayNumber;
            var fillBonus = marketing != null ? marketing.FillBonusServer(showDay) : 0.0;
            // The crew's posters in town bring more people to every show here (SH-1, LOT-8b).
            var lot = CircusGame.Lot.LotSetupNetwork.Current;
            fillBonus += lot != null ? lot.Posters.FillBonus : 0.0;
            // So does the crew's decor on the lot, capped (#502).
            var decor = CircusGame.Decor.DecorNetwork.Current;
            fillBonus += decor != null ? decor.FillBonus : 0.0;
            // The first show's audience is the people the pre-show let in (#351); later shows fill from reputation.
            var preShow = CircusGame.PreShow.PreShowNetwork.Current;
            var admitted = preShow != null ? preShow.TakeAdmittedServer() : -1;
            if (!m_State.TryRecordShow(outcome.Stars, outcome.Success, benches, posters, fillBonus, admitted))
            {
                Debug.LogWarning("A second show ended on the same day; it sold no tickets (M4-8).");
                return;
            }

            if (posters)
            {
                shop.TryUseServer(ShopCatalog.PostersId);
            }

            // A promotion from the phone's marketing page is used up by the show it filled seats for (#85).
            marketing?.ConsumeServer(showDay);

            var walletNetwork = SharedWalletNetwork.Current;
            var wallet = walletNetwork != null ? walletNetwork.Wallet : null;
            if (wallet != null)
            {
                wallet.AddClean(m_State.TicketSalesLei);
                outcome.TicketSalesLei = m_State.TicketSalesLei;
            }

            // The slider starts at the most the crew can launder; the host pulls it down to keep cash for the night.
            m_Draft = LaunderingModel.MaxLaunder(m_State.LaunderCap, DirtyMoney());
            Broadcast();
        }

        /// <summary>A known freakshow gets a warmer welcome (section 5). Only between shows, so a running show keeps its start.</summary>
        void UpdateStartHype()
        {
            var director = ShowDirector.Instance;
            if (director != null && director.InShow)
            {
                return;
            }

            var shop = PhoneShopNetwork.Current;
            var posters = shop != null && shop.Items.Owns(ShopCatalog.PostersId);
            var startHype = ReputationModel.StartHype(m_State.ReputationModel.ForNextShow(posters), s_Tuning);

            // A later season's audience starts colder and gets bored faster (#10, NS-3).
            // Stefan's helper in the prep room adds a little before the first show (SH-2).
            var preShow = CircusGame.PreShow.PreShowNetwork.Current;
            if (preShow != null)
            {
                startHype += preShow.StartHypeBonus;
            }

            // A lot the crew has dressed gives a warmer welcome (#502).
            var decor = CircusGame.Decor.DecorNetwork.Current;
            if (decor != null)
            {
                startHype += decor.StartHype;
            }

            ShowDirector.Tuning.StartHype = m_State.Difficulty.ApplyStartHype(startHype);
            ShowDirector.Tuning.IdlePerSecond = m_State.Difficulty.ApplyIdlePerSecond(m_DefaultIdlePerSecond);
        }

        /// <summary>
        /// Server only: a new season after the finale (#10, NS-2): the run starts over (day, reputation in every town,
        /// today's show and cap) on day 1 with the season's harder audience. Put the day/night clock back to day 1 too.
        /// </summary>
        public void ServerStartNewSeason(AudienceDifficulty difficulty)
        {
            if (!m_HasState || m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                return;
            }

            m_State = new RunState(s_Tuning);
            m_State.SetDifficulty(difficulty);

            // The clock was just put back to day 1; its State only catches up next frame, so don't read it here.
            m_State.StartDay(1);
            m_Draft = 0;
            Broadcast();
        }

        static long DirtyMoney()
        {
            var walletNetwork = SharedWalletNetwork.Current;
            return walletNetwork != null && walletNetwork.HasBalance ? walletNetwork.Balance.Dirty : 0;
        }

        void Broadcast()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                    SendDraft(clientId);
                }
            }

            StateChanged?.Invoke();
        }

        void SendState(ulong clientId)
        {
            var s = m_State.Snapshot();
            var writer = new FastBufferWriter(64 + 2 + s_Tour.Count * (sizeof(byte) + sizeof(double)), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(s.DayNumber);
                writer.WriteValueSafe(s.ShowPlayedToday);
                writer.WriteValueSafe(s.Reputation);
                writer.WriteValueSafe(s.TicketSalesLei);
                writer.WriteValueSafe(s.Audience);
                writer.WriteValueSafe(s.Seats);
                writer.WriteValueSafe(s.ShowSuccess);
                writer.WriteValueSafe(s.ShowStars);
                writer.WriteValueSafe(s.LaunderCap);
                writer.WriteValueSafe(s.LaunderedToday);
                WriteTowns(writer);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Every visited town's reputation (#104): count, then tour index and reputation, then the current town's index.</summary>
        void WriteTowns(FastBufferWriter writer)
        {
            var towns = m_State.Towns;
            var count = 0;
            foreach (var id in towns.Visited)
            {
                if (s_Tour.IndexOf(id) >= 0)
                {
                    count++;
                }
            }

            writer.WriteValueSafe((byte)count);
            foreach (var id in towns.Visited)
            {
                var index = s_Tour.IndexOf(id);
                if (index >= 0 && towns.TryGet(id, out var reputation))
                {
                    writer.WriteValueSafe((byte)index);
                    writer.WriteValueSafe(reputation);
                }
            }

            writer.WriteValueSafe((byte)Math.Max(0, s_Tour.IndexOf(towns.CurrentTownId)));
        }

        void ReadTowns(FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte count);
            var towns = m_State.Towns;
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out byte index);
                reader.ReadValueSafe(out double reputation);
                if (index < s_Tour.Count && !double.IsNaN(reputation) && !double.IsInfinity(reputation))
                {
                    towns.Restore(s_Tour.Cities[index].Id, reputation, false);
                }
            }

            reader.ReadValueSafe(out byte current);
            if (current < s_Tour.Count)
            {
                towns.Restore(s_Tour.Cities[current].Id, towns.TryGet(s_Tour.Cities[current].Id, out var known) ? known : s_Tuning.StartReputation, true);
            }
        }

        /// <summary>The name of the town the crew plays in now, for the boards.</summary>
        public static string TownName(RunState state)
        {
            var index = state != null ? s_Tour.IndexOf(state.Towns.CurrentTownId) : -1;
            return index >= 0 ? s_Tour.Cities[index].Name : "town";
        }

        void SendDraft(ulong clientId)
        {
            var writer = new FastBufferWriter(sizeof(long), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Draft);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_DraftMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        // ---------------------------------------------------------------- Client

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            // Wait for the host to send the run.
            m_State = new RunState(s_Tuning);
            m_Draft = 0;
            m_HasState = false;
            if (!m_ClientHandlersRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_DraftMessage, ReceiveDraft);
                m_ClientHandlersRegistered = true;
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            // Only the host's word counts.
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int dayNumber);
            reader.ReadValueSafe(out bool showPlayedToday);
            reader.ReadValueSafe(out double reputation);
            reader.ReadValueSafe(out long ticketSalesLei);
            reader.ReadValueSafe(out int audience);
            reader.ReadValueSafe(out int seats);
            reader.ReadValueSafe(out bool showSuccess);
            reader.ReadValueSafe(out int showStars);
            reader.ReadValueSafe(out long launderCap);
            reader.ReadValueSafe(out long launderedToday);

            ReadTowns(reader);
            m_State.Restore(new RunSnapshot(dayNumber, showPlayedToday, reputation, ticketSalesLei, audience, seats, showSuccess,
                showStars, launderCap, launderedToday));
            m_HasState = true;
            StateChanged?.Invoke();
        }

        void ReceiveDraft(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out long draft);
            m_Draft = Math.Max(0, draft);
            StateChanged?.Invoke();
        }

        // ---------------------------------------------------------------- Shared

        void OnStopped(bool wasHost)
        {
            Unhook();

            // Hook the cycle again next session, so the run catches up with the new session's day.
            HookCycle(null);
            m_HasState = false;
            m_Draft = 0;
            m_State = new RunState(s_Tuning);
            ShowDirector.StartLockedReason = null;
            ShowDirector.Tuning.StartHype = m_DefaultStartHype;
            ShowDirector.Tuning.IdlePerSecond = m_DefaultIdlePerSecond;
            StateChanged?.Invoke();
        }

        void HookCycle(DayNightCycle cycle)
        {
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

                // The cycle may have started before the run hooked in; catch up with where it is.
                if (m_Cycle.IsRunning)
                {
                    OnPhaseChanged(m_Cycle.State);
                }
            }
        }

        void Unhook()
        {
            if (m_ServerHooked)
            {
                ShowDirector.ShowFinished -= OnShowFinished;
                m_ServerHooked = false;
            }

            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ClientHandlersRegistered)
            {
                m_ClientHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
                messaging?.UnregisterNamedMessageHandler(k_DraftMessage);
            }
        }
    }
}
