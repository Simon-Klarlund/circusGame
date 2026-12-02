using System;
using System.Collections.Generic;
using System.Text;
using CircusGame.Character;
using CircusGame.DayNight;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Stage;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CircusGame.Show
{
    /// <summary>
    /// Runs the show on the server: phases, Stefan's beats, the ladder, hype and the result
    /// (docs/milestone-2.md, sections 3 to 6), and replicates what clients need to draw it.
    /// <para>
    /// It sits on the player prefab, and only the copy on the host's own player is the director. That way the
    /// show needs no extra network prefab while scene management is off (see GameBootstrap). The show ends when
    /// the host leaves anyway. Move it to its own NetworkObject when the game gets proper scenes.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class ShowDirector : NetworkBehaviour
    {
        const float k_PrepRoomSeconds = 45f;
        const float k_EntreSeconds = 7f;
        const float k_FinaleSeconds = 5f;
        const float k_StefanClimbSeconds = 7f;
        const float k_StefanQuickClimbSeconds = 1.5f;
        const float k_HoldReach = 2.2f;
        const float k_InteractReach = 2.6f;
        const int k_MaxPerformers = ShowRules.MaxPerformers;
        const int k_TomatoesPerShow = 3;
        const int k_MaxBeers = 8;
        const float k_ThrowCooldown = 3f;
        const float k_JudgeReactionCooldown = 3f;
        const float k_HeightTolerance = 0.6f;

        static readonly ShowTuning s_Tuning = new ShowTuning();

        readonly NetworkVariable<ShowPhase> m_Phase = new NetworkVariable<ShowPhase>(ShowPhase.Lobby);
        readonly NetworkVariable<double> m_PhaseEndsAt = new NetworkVariable<double>(0);
        readonly NetworkVariable<int> m_BeatIndex = new NetworkVariable<int>(-1);
        readonly NetworkVariable<bool> m_ActHasLadder = new NetworkVariable<bool>(true);
        readonly NetworkVariable<bool> m_ActHasCigarettes = new NetworkVariable<bool>(false);
        readonly NetworkVariable<bool> m_ActHasStage = new NetworkVariable<bool>(false);
        readonly NetworkVariable<float> m_Hype = new NetworkVariable<float>(30f);
        readonly NetworkVariable<double> m_LastCymbalAt = new NetworkVariable<double>(-100);

        readonly NetworkVariable<LadderMode> m_LadderMode = new NetworkVariable<LadderMode>(LadderMode.InRack);
        readonly NetworkVariable<ulong> m_LadderCarrier = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<Vector3> m_LadderPosition = new NetworkVariable<Vector3>(Vector3.zero);
        readonly NetworkVariable<float> m_LadderYaw = new NetworkVariable<float>(0f);
        readonly NetworkVariable<float> m_LadderSway = new NetworkVariable<float>(0f);

        readonly NetworkVariable<Vector3> m_StefanPosition = new NetworkVariable<Vector3>(Vector3.zero);
        readonly NetworkVariable<float> m_StefanYaw = new NetworkVariable<float>(90f);
        readonly NetworkVariable<StefanPose> m_StefanPose = new NetworkVariable<StefanPose>(StefanPose.Hidden);

        // Server-only state.
        HypeModel m_Model;
        IReadOnlyList<BeatDefinition> m_ServerBeats;
        double m_BeatStartedAt;
        bool m_CymbalPlayed;
        bool m_BeatGoalReached;
        double m_BeatEndsEarlyAt;
        float m_StefanClimb;
        bool m_StefanRidesLadder;
        bool m_StefanQuickClimb;
        StefanPose m_StefanPoseAfterClimb = StefanPose.OnTop;
        double m_ReerectAt = -1;
        float m_SwayVelocity;
        float m_SwayNoise;
        float m_SwayNoiseTimer;
        float m_HoldTickTimer;
        double m_LastGaspAt = -100;
        double m_PrepStartedAt;
        Vector3 m_LastCarrierPosition;
        float m_HypeSyncTimer;
        readonly Dictionary<(ulong, int), double> m_RateLimits = new Dictionary<(ulong, int), double>();

        // Client-side cache of the act, rebuilt from the replicated flags.
        IReadOnlyList<BeatDefinition> m_ClientBeats;
        bool m_ClientBeatsLadder;
        bool m_ClientBeatsCigarettes;
        bool m_ClientBeatsStage;

        /// <summary>The director of the running session, on every machine. Null when not in a game.</summary>
        public static ShowDirector Instance { get; private set; }

        /// <summary>The last result board, kept until the next show starts.</summary>
        public static ShowResults LastResults { get; private set; }

        /// <summary>Raised on every machine for crowd reactions and drum/cymbal cues.</summary>
        public static event Action<CrowdReaction> ReactionPlayed;

        /// <summary>Raised on every machine with a short English line for the event feed.</summary>
        public static event Action<string> Announced;

        /// <summary>Raised on every machine when a smoke ring is blown (origin, direction).</summary>
        public static event Action<Vector3, Vector3> SmokeRingBlown;

        /// <summary>Raised on every machine when a judge throws something. The bool is true on the server, whose copy decides hits.</summary>
        public static event Action<ThrowableKind, Vector3, Vector3, ulong, bool> PropThrown;

        /// <summary>
        /// Raised on the server when a show reaches the result board (M4 "show slut"). The run pays the tickets and
        /// sets <see cref="ShowOutcome.TicketSalesLei"/>, which the board then shows.
        /// </summary>
        public static event Action<ShowOutcome> ShowFinished;

        /// <summary>Set on every machine by the run (M4-8): why "Start show" is locked now, or null when it is open.</summary>
        public static string StartLockedReason { get; set; }

        /// <summary>Set on every machine by the lot setup (CH-6): why "Start show" is locked while the tent or prep room isn't up, or null.</summary>
        public static string SetupLockedReason { get; set; }

        /// <summary>Set on every machine by the pre-show (SH-4): why "Start show" is locked until enough people are inside, or null.</summary>
        public static string PreShowLockedReason { get; set; }

        /// <summary>The reason "Start show" is locked now, from the lot setup, the pre-show or the run, or null when it is open.</summary>
        public static string StartLock => !string.IsNullOrEmpty(SetupLockedReason) ? SetupLockedReason
            : !string.IsNullOrEmpty(PreShowLockedReason) ? PreShowLockedReason : StartLockedReason;

        public static ShowTuning Tuning => s_Tuning;

        public ShowPhase Phase => m_Phase.Value;
        public bool InShow => m_Phase.Value != ShowPhase.Lobby;
        public float Hype => m_Hype.Value;
        public CrowdMood Mood => HypeModel.MoodFor(m_Hype.Value);
        public double LastCymbalAt => m_LastCymbalAt.Value;
        public double Now => NetworkManager != null ? NetworkManager.ServerTime.Time : 0d;
        public float SecondsLeft => m_PhaseEndsAt.Value > 0 ? Mathf.Max(0f, (float)(m_PhaseEndsAt.Value - Now)) : 0f;

        public LadderMode LadderMode => m_LadderMode.Value;
        public ulong LadderCarrier => m_LadderCarrier.Value;
        public Vector3 LadderPosition => m_LadderPosition.Value;
        public float LadderYaw => m_LadderYaw.Value;
        public float LadderSway => m_LadderSway.Value;
        public Vector3 LadderTop => LadderGeometry.TopCenter(m_LadderPosition.Value, m_LadderYaw.Value, m_LadderSway.Value);

        public Vector3 StefanPosition => m_StefanPosition.Value;
        public float StefanYaw => m_StefanYaw.Value;
        public StefanPose StefanPose => m_StefanPose.Value;

        /// <summary>The beat that is running, or null outside the act.</summary>
        public BeatDefinition CurrentBeat
        {
            get
            {
                if (m_Phase.Value != ShowPhase.Act)
                {
                    return null;
                }

                var beats = ClientBeats;
                var index = m_BeatIndex.Value;
                return index >= 0 && index < beats.Count ? beats[index] : null;
            }
        }

        public int BeatIndex => m_BeatIndex.Value;
        public int BeatCount => ClientBeats.Count;

        IReadOnlyList<BeatDefinition> ClientBeats
        {
            get
            {
                if (m_ClientBeats == null || m_ClientBeatsLadder != m_ActHasLadder.Value || m_ClientBeatsCigarettes != m_ActHasCigarettes.Value ||
                    m_ClientBeatsStage != m_ActHasStage.Value)
                {
                    m_ClientBeatsLadder = m_ActHasLadder.Value;
                    m_ClientBeatsCigarettes = m_ActHasCigarettes.Value;
                    m_ClientBeatsStage = m_ActHasStage.Value;
                    m_ClientBeats = ActDefinition.Build(m_ClientBeatsLadder, m_ClientBeatsCigarettes, m_ClientBeatsStage);
                }

                return m_ClientBeats;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            LastResults = null;
            ReactionPlayed = null;
            Announced = null;
            SmokeRingBlown = null;
            SmokeRingBlended = null;
            StefanHopped = null;
            PropThrown = null;
            ShowFinished = null;
            StartLockedReason = null;
            SetupLockedReason = null;
            PreShowLockedReason = null;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwnedByServer)
            {
                enabled = false;
                return;
            }

            Instance = this;
            if (IsServer)
            {
                m_Model = new HypeModel(s_Tuning);
                ResetShowState();
                NetworkManager.OnClientConnectedCallback += OnClientConnected;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
                LastResults = null;
                if (IsServer && NetworkManager != null)
                {
                    NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                }
            }
        }

        /// <summary>A player who joins while the result board is up gets the board too (the board is a one-shot RPC).</summary>
        void OnClientConnected(ulong clientId)
        {
            if (!IsSpawned || clientId == NetworkManager.ServerClientId || m_Phase.Value != ShowPhase.Results || LastResults == null)
            {
                return;
            }

            var r = LastResults;
            ResultsRpc(r.Score, r.AudienceHype, r.JudgeShift, r.Stars, r.Success, r.BestTrick, r.FirstFail, r.TicketSalesLei,
                r.JudgeLines, r.HadJudges, r.HypeBreakdown, RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        public override void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            base.OnDestroy();
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || Instance != this)
            {
                return;
            }

            var deltaTime = Time.deltaTime;
            UpdateLadder(deltaTime);
            UpdateStefanOnLadder(deltaTime);
            UpdateStageBlends();
            UpdateCrowdCues();

            switch (m_Phase.Value)
            {
                case ShowPhase.PrepRoom:
                    UpdatePrepRoom();
                    break;
                case ShowPhase.Entre:
                    UpdateEntre();
                    break;
                case ShowPhase.Act:
                    UpdateAct(deltaTime);
                    break;
                case ShowPhase.Finale:
                    if (Now >= m_PhaseEndsAt.Value)
                    {
                        BeginResults();
                    }

                    break;
                case ShowPhase.Results:
                    var cycle = DayNightCycle.Current;
                    if (ShowRules.ResultsExpired(ShowPhase.Results, Now, m_PhaseEndsAt.Value, ShowReplayNetwork.IsPlaying,
                        cycle != null && cycle.IsRunning && cycle.State.IsNight))
                    {
                        EndShow(null); // #341: closes the board and the show HUD on every machine through the synced phase
                    }

                    break;
            }

            if (ShowRules.ShouldAbort(m_Phase.Value, CountRole(PerformerRole.Performer)))
            {
                EndShow("Show stopped: no performers left.");
            }

            m_HypeSyncTimer -= deltaTime;
            if (m_HypeSyncTimer <= 0f && Mathf.Abs(m_Hype.Value - m_Model.Hype) > 0.05f)
            {
                m_Hype.Value = m_Model.Hype;
                m_HypeSyncTimer = 0.1f;
            }
        }

        // ---------------------------------------------------------------- Phases (server)

        void ResetShowState()
        {
            m_Model.Reset();
            m_Hype.Value = m_Model.Hype;
            m_BeatIndex.Value = -1;
            m_PhaseEndsAt.Value = 0;
            m_LadderMode.Value = LadderMode.InRack;
            m_LadderCarrier.Value = ulong.MaxValue;
            m_LadderPosition.Value = ShowArena.LadderRack;
            m_LadderSway.Value = 0f;
            m_SwayVelocity = 0f;
            m_ReerectAt = -1;
            m_StefanPose.Value = StefanPose.Hidden;
            m_StefanPosition.Value = ShowArena.StefanBackstage;
            m_StefanRidesLadder = false;
            m_StefanQuickClimb = false;
            m_RateLimits.Clear();
            ResetStageActs();
            m_Audience.CancelShow();
        }

        static bool AllJailed()
        {
            foreach (var participant in ShowParticipant.All)
            {
                if (!CircusGame.Police.PoliceJail.IsJailed(participant.OwnerClientId)) { return false; }
            }

            return true;
        }

        void StartShow()
        {
            ResetShowState();
            ClearResultsRpc();
            BeginTownAudience();
            BeginCrewTalents();
            BeginFreakshowArtists();

            var all = ShowParticipant.All;
            var current = new PerformerRole[all.Count];
            for (var i = 0; i < current.Length; i++)
            {
                current[i] = all[i].Role;
            }

            var roles = ShowRules.AssignStartRoles(current, k_MaxPerformers);
            for (var i = 0; i < roles.Length; i++)
            {
                // PB-6: someone in the police cell is not in the show (M4-9).
                if (CircusGame.Police.PoliceJail.IsJailed(all[i].OwnerClientId)) { roles[i] = PerformerRole.None; }

                if (all[i].Role != roles[i])
                {
                    all[i].SetRoleServer(roles[i]);
                }
            }

            int performerIndex = 0, judgeIndex = 0;
            foreach (var participant in ShowParticipant.All)
            {
                participant.ResetForShowServer(k_TomatoesPerShow);
                if (participant.Role == PerformerRole.Performer)
                {
                    var spawn = ShowArena.PrepRoomSpawns[performerIndex++ % ShowArena.PrepRoomSpawns.Length];
                    participant.TeleportRpc(spawn, 90f);
                }
                else if (participant.Role == PerformerRole.Judge)
                {
                    var seat = ShowArena.JudgeSeat(judgeIndex++);
                    participant.TeleportRpc(seat, ShowArena.YawTowardsRing(seat));
                }
            }

            m_StefanPose.Value = StefanPose.Idle;
            m_StefanPosition.Value = ShowArena.StefanBackstage;
            m_StefanYaw.Value = 90f;
            m_PrepStartedAt = Now;
            SetPhase(ShowPhase.PrepRoom, k_PrepRoomSeconds);
            AnnounceRpc("The show begins! Performers: pick your tools in the prep room. Judges: take your seats at the table.");
        }

        void UpdatePrepRoom()
        {
            var anyInside = false;
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role == PerformerRole.Performer && ShowArena.IsInPrepRoom(participant.transform.position))
                {
                    anyInside = true;
                    break;
                }
            }

            if (ShowRules.PrepRoomDone(Now - m_PrepStartedAt, anyInside, Now >= m_PhaseEndsAt.Value))
            {
                BeginEntre();
            }
        }

        void BeginEntre()
        {
            var index = 0;
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role == PerformerRole.Performer && ShowArena.IsInPrepRoom(participant.transform.position))
                {
                    participant.TeleportRpc(ShowArena.PrepDoorOutside + new Vector3(0.5f, 0.05f, index++ * 1.2f - 0.6f), 90f);
                }
            }

            var hasCigarettes = false;
            foreach (var participant in ShowParticipant.All)
            {
                hasCigarettes |= participant.Role == PerformerRole.Performer && participant.HasCigarettes;
            }

            m_ActHasLadder.Value = m_LadderMode.Value != LadderMode.InRack;
            m_ActHasCigarettes.Value = hasCigarettes;
            m_ActHasStage.Value = RingHasTrickParts();
            m_ServerBeats = ActDefinition.Build(m_ActHasLadder.Value, hasCigarettes, m_ActHasStage.Value);

            m_StefanPose.Value = StefanPose.Walk;
            m_StefanPosition.Value = ShowArena.StefanBackstage;
            SetPhase(ShowPhase.Entre, k_EntreSeconds);
            ReactionRpc(CrowdReaction.DrumRoll);

            if (!m_ActHasLadder.Value)
            {
                AnnounceRpc("Nobody took the ladder! Stefan sighs and does the short version.");
            }
        }

        void UpdateEntre()
        {
            var t = Mathf.Clamp01(1f - SecondsLeft / k_EntreSeconds);
            var path = Vector3.Lerp(ShowArena.StefanBackstage, ShowArena.StefanRingSpot, Mathf.SmoothStep(0f, 1f, t));
            m_StefanPosition.Value = path;
            FaceStefan(ShowArena.StefanRingSpot - ShowArena.StefanBackstage);

            if (Now >= m_PhaseEndsAt.Value)
            {
                m_StefanPose.Value = StefanPose.Idle;
                FaceStefan(ShowArena.AudienceCenter - m_StefanPosition.Value);
                m_Phase.Value = ShowPhase.Act;
                ReactionRpc(CrowdReaction.Applause);
                StartBeat(0);
            }
        }

        void BeginFinale()
        {
            var score = ScoreCalculator.FinalScore(m_Model.Hype, JudgeCards(), s_Tuning);
            var success = ScoreCalculator.IsSuccess(score, s_Tuning);
            m_BeatIndex.Value = -1;
            SetPhase(ShowPhase.Finale, k_FinaleSeconds);
            m_StefanPose.Value = StefanPose.Bow;
            ReactionRpc(success ? CrowdReaction.Cheer : CrowdReaction.Boo);
            if (!success)
            {
                ReactionRpc(CrowdReaction.Splat);
            }

            CallForEncore(success, ScoreCalculator.Stars(score, s_Tuning));
        }

        void BeginResults()
        {
            var cards = JudgeCards();
            var score = ScoreCalculator.FinalScore(m_Model.Hype, cards, s_Tuning);
            var stars = ScoreCalculator.Stars(score, s_Tuning);
            var success = ScoreCalculator.IsSuccess(score, s_Tuning);
            var shift = ScoreCalculator.JudgeShift(cards, s_Tuning);

            var judges = new StringBuilder();
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role != PerformerRole.Judge)
                {
                    continue;
                }

                var card = participant.Card > 0 ? participant.Card.ToString() : "no card";
                judges.AppendLine($"{participant.DisplayName}: {card} · {participant.Beers} beers · {participant.Throws} throws");
            }

            var best = m_Model.BestTrick.HasValue ? ShowTexts.Trick(m_Model.BestTrick.Value) : "none";
            var fail = m_Model.FirstFail.HasValue ? ShowTexts.Fail(m_Model.FirstFail.Value) : "none";

            // Playtest 2: a show with tricks ended on score 0 with no clue why. The board now shows where the hype went.
            var breakdown = ShowTexts.HypeBreakdown(s_Tuning.StartHype, m_Model.FromTricks, m_Model.FromFails, m_Model.FailCount,
                m_Model.FromIdle, m_Model.FromOther, m_Model.FromCigaretteTricks);
            var townNote = EndTownAudience();
            if (!string.IsNullOrEmpty(townNote))
            {
                breakdown += "\n" + townNote;
            }

            var outcome = new ShowOutcome(score, stars, success);
            ShowFinished?.Invoke(outcome);

            SetPhase(ShowPhase.Results, (float)ShowRules.ResultsSeconds);
            m_StefanPose.Value = StefanPose.Idle;
            ResultsRpc(score, Mathf.RoundToInt(m_Model.Hype), shift, stars, success, best, fail,
                (int)outcome.TicketSalesLei, judges.ToString(), cards.Count > 0, breakdown, RpcTarget.ClientsAndHost);
        }

        void EndShow(string message)
        {
            foreach (var participant in ShowParticipant.All)
            {
                participant.ResetForShowServer(0);
            }

            ResetShowState();
            SetPhase(ShowPhase.Lobby, 0f);
            if (!string.IsNullOrEmpty(message))
            {
                AnnounceRpc(message);
            }
        }

        void SetPhase(ShowPhase phase, float seconds)
        {
            m_Phase.Value = phase;
            m_PhaseEndsAt.Value = seconds > 0f ? Now + seconds : 0;
        }

        // ---------------------------------------------------------------- Helpers (server)

        float ApplyTrick(TrickType trick, float timing, float extra = 1f, ShowParticipant actor = null)
        {
            var gain = m_Model.ApplyTrick(trick, timing, extra * TownTasteFactor(trick) * ArtistFamilyFactor(trick));
            MarkStunt(trick, gain, actor);
            return gain;
        }

        void ApplyFail(FailType fail, string message, ShowParticipant actor = null)
        {
            m_Model.ApplyFail(fail);
            MarkFail(fail, actor);
            ReactionRpc(CrowdReaction.Laugh);
            if (CrowdCues.Faints(fail))
            {
                ReactionRpc(CrowdReaction.Faint);
            }
            if (!string.IsNullOrEmpty(message))
            {
                AnnounceRpc(message);
            }
        }

        float TimingFor(TrickType trick)
        {
            var beat = ServerBeat;
            var counts = beat != null && beat.Counts(trick);
            return m_Model.TimingMultiplier((float)(Now - m_LastCymbalAt.Value), counts);
        }

        bool PassRateLimit(ShowParticipant sender, int key, double seconds)
        {
            var id = (sender.OwnerClientId, key);
            if (m_RateLimits.TryGetValue(id, out var last) && Now - last < seconds)
            {
                return false;
            }

            m_RateLimits[id] = Now;
            return true;
        }

        List<int> JudgeCards()
        {
            var cards = new List<int>();
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role == PerformerRole.Judge && participant.Card > 0)
                {
                    cards.Add(participant.Card);
                }
            }

            return cards;
        }

        static int CountRole(PerformerRole role)
        {
            var count = 0;
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role == role)
                {
                    count++;
                }
            }

            return count;
        }

        static ShowParticipant SeatedParticipant()
        {
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Player != null && participant.Player.IsSeated)
                {
                    return participant;
                }
            }

            return null;
        }

        static ShowParticipant NearestPerformer(Vector3 position)
        {
            ShowParticipant best = null;
            var bestDistance = float.MaxValue;
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role != PerformerRole.Performer)
                {
                    continue;
                }

                var distance = LadderGeometry.HorizontalDistance(participant.transform.position, position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = participant;
                }
            }

            return best;
        }

        // ---------------------------------------------------------------- RPCs to everyone

        [Rpc(SendTo.ClientsAndHost)]
        void ReactionRpc(CrowdReaction reaction)
        {
            ReactionPlayed?.Invoke(reaction);
        }

        /// <summary>Shows a line in this machine's announcement strip only (no network).</summary>
        public static void AnnounceLocal(string message) => Announced?.Invoke(message);

        [Rpc(SendTo.ClientsAndHost)]
        void AnnounceRpc(string message)
        {
            Announced?.Invoke(message);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void SmokeRingRpc(Vector3 origin, Vector3 direction, Additive additive, int quality)
        {
            SmokeRingBlended?.Invoke(origin, direction, additive, quality);
            SmokeRingBlown?.Invoke(origin, direction);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ThrowRpc(ThrowableKind kind, Vector3 origin, Vector3 velocity, ulong throwerClientId)
        {
            PropThrown?.Invoke(kind, origin, velocity, throwerClientId, IsServer);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ClearResultsRpc()
        {
            LastResults = null;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void ResultsRpc(int score, int hype, float judgeShift, int stars, bool success, string bestTrick, string firstFail,
            int ticketSales, string judgeLines, bool hadJudges, string hypeBreakdown, RpcParams rpcParams)
        {
            LastResults = new ShowResults(score, hype, judgeShift, stars, success, bestTrick, firstFail, ticketSales, judgeLines, hadJudges,
                hypeBreakdown);
        }
    }
}
