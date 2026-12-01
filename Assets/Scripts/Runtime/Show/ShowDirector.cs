using System;
using System.Collections.Generic;
using System.Text;
using CircusGame.Character;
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

        /// <summary>Raised on every machine with a short Danish line for the event feed.</summary>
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
            }

            if (ShowRules.ShouldAbort(m_Phase.Value, CountRole(PerformerRole.Performer)))
            {
                EndShow("Showet stoppede: der er ingen optrædende tilbage.");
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
            AnnounceRpc("Showet begynder! Optrædende: vælg tools i prep room. Dommere: sæt jer ved bordet.");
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
                AnnounceRpc("Ingen tog stigen med! Stefan sukker og laver den korte udgave.");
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

                var card = participant.Card > 0 ? participant.Card.ToString() : "intet kort";
                judges.AppendLine($"{participant.DisplayName}: {card} · {participant.Beers} øl · {participant.Throws} kast");
            }

            var best = m_Model.BestTrick.HasValue ? ShowTexts.Trick(m_Model.BestTrick.Value) : "ingen";
            var fail = m_Model.FirstFail.HasValue ? ShowTexts.Fail(m_Model.FirstFail.Value) : "ingen";

            // Playtest 2: a show with tricks ended on score 0 with no clue why. The board now shows where the hype went.
            var breakdown = ShowTexts.HypeBreakdown(s_Tuning.StartHype, m_Model.FromTricks, m_Model.FromFails, m_Model.FailCount,
                m_Model.FromIdle, m_Model.FromOther, m_Model.FromCigaretteTricks);

            var outcome = new ShowOutcome(score, stars, success);
            ShowFinished?.Invoke(outcome);

            SetPhase(ShowPhase.Results, 0f);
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

        // ---------------------------------------------------------------- Beats (server)

        BeatDefinition ServerBeat => m_ServerBeats != null && m_BeatIndex.Value >= 0 && m_BeatIndex.Value < m_ServerBeats.Count
            ? m_ServerBeats[m_BeatIndex.Value]
            : null;

        void StartBeat(int index)
        {
            if (m_ServerBeats == null || index >= m_ServerBeats.Count)
            {
                BeginFinale();
                return;
            }

            var beat = m_ServerBeats[index];
            m_BeatIndex.Value = index;
            m_BeatStartedAt = Now;
            m_PhaseEndsAt.Value = Now + beat.DurationSeconds;
            m_BeatGoalReached = false;
            m_BeatEndsEarlyAt = -1;
            m_CymbalPlayed = false;
            m_HoldTickTimer = 0f;

            if (beat.CymbalAtSeconds > 0f)
            {
                ReactionRpc(CrowdReaction.DrumRoll);
            }
            else
            {
                PlayCymbal();
            }

            switch (beat.Type)
            {
                case BeatType.PlaceLadder:
                    StefanAt(ShowArena.StefanRingSpot, StefanPose.Idle);
                    break;
                case BeatType.HoldLadder:
                    EnsureLadderStanding();
                    m_StefanClimb = 0f;
                    m_StefanQuickClimb = false;
                    m_StefanRidesLadder = true;
                    m_StefanPose.Value = StefanPose.Climb;
                    break;
                case BeatType.GrabBeard:
                    EnsureLadderStanding();
                    PutStefanOnTop(StefanPose.BeardDown);
                    break;
                case BeatType.FreeAct:
                case BeatType.StageAct:
                case BeatType.SmokeRing:
                case BeatType.Jump:
                    if (beat.Type == BeatType.StageAct)
                    {
                        AnnounceRpc("Scenenummer! Stefan giver scenen til jer.");
                    }

                    if (m_ActHasLadder.Value)
                    {
                        EnsureLadderStanding();
                        PutStefanOnTop(StefanPose.OnTop);
                    }
                    else
                    {
                        StefanAt(ShowArena.StefanRingSpot, StefanPose.Idle);
                    }

                    break;
                case BeatType.Bow:
                    StefanAt(ShowArena.StefanRingSpot, StefanPose.Idle);
                    break;
                case BeatType.BeardLift:
                    StefanAt(ShowArena.RingCenter, StefanPose.BeardDown);
                    break;
            }
        }

        void EndBeat()
        {
            StartBeat(m_BeatIndex.Value + 1);
        }

        void UpdateAct(float deltaTime)
        {
            var beat = ServerBeat;
            if (beat == null)
            {
                BeginFinale();
                return;
            }

            var sinceStart = Now - m_BeatStartedAt;
            if (!m_CymbalPlayed && beat.CymbalAtSeconds > 0f && sinceStart >= beat.CymbalAtSeconds)
            {
                PlayCymbal();
                if (beat.Type == BeatType.Bow)
                {
                    m_StefanPose.Value = StefanPose.Bow;
                }
            }

            m_Model.Tick(deltaTime, IsAnyoneInDanger());

            if (m_ReerectAt > 0 && Now >= m_ReerectAt)
            {
                m_ReerectAt = -1;
                StandLadder(ShowArena.LadderSpot, m_LadderYaw.Value);
                AnnounceRpc("Stefan rejser surt stigen igen.");
                if (beat.Type == BeatType.PlaceLadder)
                {
                    // Stefan put it on the spot himself: that is not "ladder placed" for the performers.
                    EndBeat();
                    return;
                }

                if (beat.Type == BeatType.HoldLadder)
                {
                    PutStefanOnTop(StefanPose.OnTop);
                    EndBeat();
                    return;
                }

                if (beat.Type != BeatType.PlaceLadder && beat.Type != BeatType.Bow)
                {
                    PutStefanOnTop(beat.Type == BeatType.GrabBeard ? StefanPose.BeardDown : StefanPose.OnTop);
                }
            }

            switch (beat.Type)
            {
                case BeatType.PlaceLadder:
                    if (m_LadderMode.Value == LadderMode.Standing &&
                        LadderGeometry.HorizontalDistance(m_LadderPosition.Value, ShowArena.LadderSpot) <= ShowArena.LadderSpotRadius)
                    {
                        ApplyTrick(TrickType.LadderPlaced, 1f);
                        ReactionRpc(CrowdReaction.Applause);
                        EndBeat();
                        return;
                    }

                    break;

                case BeatType.HoldLadder:
                    UpdateHoldLadder(deltaTime);
                    if (ServerBeat != beat)
                    {
                        return;
                    }

                    break;
            }

            if (m_BeatEndsEarlyAt > 0 && Now >= m_BeatEndsEarlyAt)
            {
                EndBeat();
                return;
            }

            if (Now >= m_PhaseEndsAt.Value)
            {
                OnBeatTimeout(beat);
            }
        }

        void OnBeatTimeout(BeatDefinition beat)
        {
            switch (beat.Type)
            {
                case BeatType.PlaceLadder:
                    ApplyFail(FailType.LadderNotPlaced, "Stigen kom aldrig op. Stefan stiller den selv op og sukker til publikum.");
                    StandLadder(ShowArena.LadderSpot, 0f);
                    m_StefanPose.Value = StefanPose.Grumpy;
                    break;

                case BeatType.GrabBeard:
                case BeatType.BeardLift:
                    if (!m_BeatGoalReached)
                    {
                        var nearest = NearestPerformer(m_StefanPosition.Value);
                        ApplyFail(FailType.MissedBeard, nearest != null
                            ? $"{nearest.DisplayName} missede skægget og bliver slæbt hen ad gulvet!"
                            : "Ingen greb skægget!");
                        if (nearest != null)
                        {
                            var away = nearest.transform.position - m_StefanPosition.Value;
                            away.y = 0f;
                            nearest.LaunchRpc(away.normalized * 6f + Vector3.up * 2f);
                            // Stefan still hauls them up so the jump beat later can run. Only onto a standing
                            // ladder: the top of a fallen one is in mid-air.
                            if (beat.Type == BeatType.GrabBeard && m_LadderMode.Value == LadderMode.Standing)
                            {
                                nearest.TeleportRpc(LadderTop + Vector3.up * 0.1f, m_LadderYaw.Value + 180f);
                            }
                        }
                    }

                    break;
            }

            EndBeat();
        }

        void UpdateHoldLadder(float deltaTime)
        {
            if (m_LadderMode.Value != LadderMode.Standing || m_StefanPose.Value != StefanPose.Climb)
            {
                return;
            }

            m_StefanClimb = Mathf.Min(1f, m_StefanClimb + deltaTime / k_StefanClimbSeconds);
            m_StefanPosition.Value = StefanClimbPosition(m_StefanClimb);
            m_StefanYaw.Value = m_LadderYaw.Value;

            m_HoldTickTimer += deltaTime;
            if (m_HoldTickTimer >= 1f)
            {
                m_HoldTickTimer -= 1f;
                if (CountHolders() > 0 && Mathf.Abs(m_LadderSway.Value) < 8f)
                {
                    ApplyTrick(TrickType.HoldSteady, 1f);
                }
            }

            if (m_StefanClimb >= 1f)
            {
                PutStefanOnTop(StefanPose.OnTop);
                ReactionRpc(CrowdReaction.Applause);
                EndBeat();
            }
        }

        void PlayCymbal()
        {
            m_CymbalPlayed = true;
            m_LastCymbalAt.Value = Now;
            ReactionRpc(CrowdReaction.Cymbal);
        }

        // ---------------------------------------------------------------- Ladder (server)

        void UpdateLadder(float deltaTime)
        {
            if (m_LadderMode.Value == LadderMode.Carried)
            {
                var carrier = FindParticipant(m_LadderCarrier.Value);
                var present = carrier != null && carrier.Role == PerformerRole.Performer;
                if (present)
                {
                    m_LastCarrierPosition = carrier.transform.position;
                }

                if (ShowRules.AfterCarrierLeft(LadderMode.Carried, present) == LadderMode.Fallen)
                {
                    // The carrier left the game (or is no longer a performer): drop it where they last were.
                    var dropAt = m_LastCarrierPosition;
                    dropAt.y = 0f;
                    m_LadderPosition.Value = dropAt;
                    m_LadderCarrier.Value = ulong.MaxValue;
                    m_LadderSway.Value = 0f;
                    m_LadderMode.Value = LadderMode.Fallen;
                }
            }

            if (m_LadderMode.Value != LadderMode.Standing)
            {
                return;
            }

            var stefanOnLadder = m_ActHasLadder.Value && m_Phase.Value == ShowPhase.Act &&
                                 (m_StefanPose.Value == StefanPose.Climb || m_StefanPose.Value == StefanPose.OnTop ||
                                  m_StefanPose.Value == StefanPose.BeardDown);
            var playersOnTop = CountPlayersOnTop();
            var sway = m_LadderSway.Value;

            if (!stefanOnLadder && playersOnTop == 0)
            {
                m_SwayVelocity = 0f;
                m_LadderSway.Value = Mathf.MoveTowards(sway, 0f, 20f * deltaTime);
                return;
            }

            var climbing = m_StefanPose.Value == StefanPose.Climb;
            var holders = CountHolders();

            m_SwayNoiseTimer -= deltaTime;
            if (m_SwayNoiseTimer <= 0f)
            {
                m_SwayNoiseTimer = 0.5f;
                m_SwayNoise = Random.Range(-1f, 1f);
            }

            var instability = climbing ? 1.3f : 0.5f;
            var noise = (holders > 0 ? 12f : climbing ? 30f : 8f + 4f * playersOnTop) * LadderBlendSwayFactor();
            var holderPush = 0f;
            foreach (var participant in ShowParticipant.All)
            {
                if (IsHolding(participant))
                {
                    holderPush += participant.SteadyInput;
                }
            }

            var acceleration = instability * sway + noise * m_SwayNoise - holderPush * 80f - 1.2f * m_SwayVelocity;
            m_SwayVelocity += acceleration * deltaTime;
            sway += m_SwayVelocity * deltaTime;
            m_LadderSway.Value = sway;

            if (Mathf.Abs(sway) > 10f && Now - m_LastGaspAt > 2.5)
            {
                m_LastGaspAt = Now;
                ReactionRpc(CrowdReaction.Gasp);
            }

            if (Mathf.Abs(sway) > LadderGeometry.FallAngle)
            {
                LadderFell(stefanOnLadder);
            }
        }

        void LadderFell(bool stefanWasOnIt)
        {
            m_LadderMode.Value = LadderMode.Fallen;
            m_SwayVelocity = 0f;
            ReactionRpc(CrowdReaction.Gasp);

            if (m_Phase.Value != ShowPhase.Act)
            {
                return;
            }

            if (stefanWasOnIt)
            {
                var side = Quaternion.Euler(0f, m_LadderYaw.Value, 0f) * new Vector3(Mathf.Sign(m_LadderSway.Value) * -1.5f, 0f, -1f);
                StefanAt(m_LadderPosition.Value + side, StefanPose.ArmsUp);
                ApplyFail(FailType.LadderFell, "Stigen væltede! Stefan lander med armene oppe, som om det var meningen.");
            }
            else
            {
                ApplyFail(FailType.LadderFell, "Stigen væltede!");
            }

            m_ReerectAt = Now + 2.5;
        }

        void EnsureLadderStanding()
        {
            if (m_LadderMode.Value != LadderMode.Standing)
            {
                StandLadder(ShowArena.LadderSpot, m_LadderYaw.Value);
            }
        }

        void StandLadder(Vector3 position, float yaw)
        {
            position.y = 0f;
            m_LadderPosition.Value = position;
            m_LadderYaw.Value = yaw;
            m_LadderSway.Value = 0f;
            m_SwayVelocity = 0f;
            m_LadderCarrier.Value = ulong.MaxValue;
            m_LadderMode.Value = LadderMode.Standing;
        }

        int CountPlayersOnTop()
        {
            var count = 0;
            foreach (var participant in ShowParticipant.All)
            {
                if (IsOnTop(participant))
                {
                    count++;
                }
            }

            return count;
        }

        bool IsOnTop(ShowParticipant participant)
        {
            return m_LadderMode.Value == LadderMode.Standing &&
                   LadderGeometry.IsOnTop(participant.transform.position, m_LadderPosition.Value, m_LadderYaw.Value, m_LadderSway.Value);
        }

        int CountHolders()
        {
            var count = 0;
            foreach (var participant in ShowParticipant.All)
            {
                if (IsHolding(participant))
                {
                    count++;
                }
            }

            return count;
        }

        bool IsHolding(ShowParticipant participant)
        {
            return participant.Role == PerformerRole.Performer && participant.IsHoldingLadder &&
                   m_LadderMode.Value == LadderMode.Standing &&
                   LadderGeometry.HorizontalDistance(participant.transform.position, m_LadderPosition.Value) <= k_HoldReach + 0.5f;
        }

        bool IsAnyoneInDanger()
        {
            return (Mathf.Abs(m_LadderSway.Value) > 4f && CountPlayersOnTop() > 0) || IsAnyoneHighOnSwayingStage();
        }

        /// <summary>Someone stands high on a built structure that sways or leans (SB-9).</summary>
        static bool IsAnyoneHighOnSwayingStage()
        {
            var stage = StageBuildNetwork.Current;
            if (stage == null || !stage.IsServer)
            {
                return false;
            }

            foreach (var structure in stage.Structures)
            {
                if (structure.Riders > 0 && structure.HeightMeters >= s_Tuning.StageDangerHeightMeters &&
                    (structure.Sway > 0.3f || structure.Lean > 0.6f))
                {
                    return true;
                }
            }

            return false;
        }

        // ---------------------------------------------------------------- Stefan (server)

        void StefanAt(Vector3 position, StefanPose pose)
        {
            m_StefanRidesLadder = false;
            m_StefanQuickClimb = false;
            position.y = 0f;
            m_StefanPosition.Value = position;
            m_StefanPose.Value = pose;
            FaceStefan(ShowArena.AudienceCenter - position);
        }

        void PutStefanOnTop(StefanPose pose)
        {
            var alreadyOnTop = m_StefanRidesLadder && !m_StefanQuickClimb &&
                               (m_StefanPose.Value == StefanPose.OnTop || m_StefanPose.Value == StefanPose.BeardDown);
            m_StefanRidesLadder = true;

            if (alreadyOnTop || m_LadderMode.Value != LadderMode.Standing)
            {
                m_StefanQuickClimb = false;
                m_StefanPosition.Value = StefanTopPosition();
                m_StefanYaw.Value = m_LadderYaw.Value + 180f;
                m_StefanPose.Value = pose;
                return;
            }

            // Playtest 2: Stefan used to pop straight back onto the top of the ladder. He now climbs up quickly
            // from the foot instead (see UpdateStefanOnLadder).
            m_StefanQuickClimb = true;
            m_StefanPoseAfterClimb = pose;
            m_StefanClimb = 0f;
            m_StefanPose.Value = StefanPose.Climb;
        }

        /// <summary>
        /// Keeps Stefan on the ladder while it sways (playtest 2: he floated in the air next to a swaying ladder) and
        /// runs his quick climbs back up. The slow climb in the hold-the-ladder beat is driven by UpdateHoldLadder.
        /// </summary>
        void UpdateStefanOnLadder(float deltaTime)
        {
            if (!m_StefanRidesLadder || m_LadderMode.Value != LadderMode.Standing)
            {
                return;
            }

            var pose = m_StefanPose.Value;
            if (pose == StefanPose.Climb && m_StefanQuickClimb)
            {
                m_StefanClimb = Mathf.Min(1f, m_StefanClimb + deltaTime / k_StefanQuickClimbSeconds);
                m_StefanPosition.Value = StefanClimbPosition(m_StefanClimb);
                m_StefanYaw.Value = m_LadderYaw.Value;
                if (m_StefanClimb >= 1f)
                {
                    m_StefanQuickClimb = false;
                    m_StefanYaw.Value = m_LadderYaw.Value + 180f;
                    m_StefanPose.Value = m_StefanPoseAfterClimb;
                }
            }
            else if (pose == StefanPose.OnTop || pose == StefanPose.BeardDown)
            {
                // Only send a new position when it really moved, to keep network traffic down.
                var top = StefanTopPosition();
                if ((top - m_StefanPosition.Value).sqrMagnitude > 0.0004f)
                {
                    m_StefanPosition.Value = top;
                }
            }
        }

        Vector3 StefanTopPosition()
        {
            return LadderTop + Quaternion.Euler(0f, m_LadderYaw.Value, 0f) * new Vector3(0.55f, 0f, -0.3f);
        }

        Vector3 StefanClimbPosition(float progress)
        {
            var basePosition = m_LadderPosition.Value + Quaternion.Euler(0f, m_LadderYaw.Value, 0f) * new Vector3(0f, 0f, -0.4f);
            return Vector3.Lerp(basePosition, StefanTopPosition(), progress);
        }

        void FaceStefan(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
            {
                m_StefanYaw.Value = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            }
        }

        // ---------------------------------------------------------------- Requests from players (server)

        internal void HandleInteraction(ShowParticipant sender, ShowInteraction interaction)
        {
            var position = sender.transform.position;
            var isHost = sender.OwnerClientId == NetworkManager.ServerClientId;
            if (!ShowRules.IsAllowed(interaction, m_Phase.Value, isHost, sender.Role))
            {
                return;
            }

            switch (interaction)
            {
                case ShowInteraction.StartShow:
                    if (AllJailed()) { AnnounceRpc("Alle sidder i fængsel. Der er intet show i dag."); break; }

                    var rider = SeatedParticipant();
                    if (!string.IsNullOrEmpty(StartLockedReason))
                    {
                        AnnounceRpc(StartLockedReason);
                    }
                    else if (rider != null)
                    {
                        // The truck pins seated players to their seat every frame, so the show's teleport into
                        // the prep room or onto a judge seat would not stick (PT-9).
                        AnnounceRpc($"{rider.DisplayName} sidder i lastbilen. Stå af først, så kan showet begynde.");
                    }
                    else
                    {
                        StartShow();
                    }

                    break;

                case ShowInteraction.ChoosePerformer:
                case ShowInteraction.ChooseJudge:
                {
                    if (CircusGame.Police.PoliceJail.IsJailed(sender.OwnerClientId)) { AnnounceRpc($"{sender.DisplayName} sidder i fængsel og kan ikke være med i showet."); break; }

                    var wanted = interaction == ShowInteraction.ChoosePerformer ? PerformerRole.Performer : PerformerRole.Judge;
                    var role = ShowRules.ToggleRole(sender.Role, wanted, CountRole(PerformerRole.Performer), out var full, k_MaxPerformers);
                    if (full)
                    {
                        AnnounceRpc($"Der er allerede {k_MaxPerformers} optrædende. {sender.DisplayName} må dømme.");
                    }
                    else if (role != sender.Role)
                    {
                        sender.SetRoleServer(role);
                    }

                    break;
                }

                case ShowInteraction.TakeLadder:
                    if (ShowRules.CanTakeLadderFromRack(m_LadderMode.Value) &&
                        Vector3.Distance(position, ShowArena.LadderRack) <= k_InteractReach + 0.5f)
                    {
                        m_LadderMode.Value = LadderMode.Carried;
                        m_LadderCarrier.Value = sender.OwnerClientId;
                        m_LastCarrierPosition = position;
                    }

                    break;

                case ShowInteraction.TakeCigarettes:
                    if (Vector3.Distance(position, ShowArena.CigaretteRack) <= k_InteractReach + 0.5f)
                    {
                        sender.GiveCigarettesServer();
                    }

                    break;

                case ShowInteraction.PickUpLadder:
                    if (ShowRules.CanPickUpLadder(m_LadderMode.Value, CountPlayersOnTop(), IsStefanOnLadder()) &&
                        LadderGeometry.HorizontalDistance(position, m_LadderPosition.Value) <= k_InteractReach + 0.5f)
                    {
                        m_ReerectAt = -1;
                        m_LadderMode.Value = LadderMode.Carried;
                        m_LadderCarrier.Value = sender.OwnerClientId;
                        m_LastCarrierPosition = position;
                    }

                    break;

                case ShowInteraction.GrabBeard:
                    TryGrabBeard(sender);
                    break;

                case ShowInteraction.BackToLobby:
                    EndShow(null);
                    break;

                case ShowInteraction.StopShow:
                    EndShow("Værten stoppede showet.");
                    break;
            }
        }

        bool IsStefanOnLadder()
        {
            var pose = m_StefanPose.Value;
            return pose == StefanPose.Climb || pose == StefanPose.OnTop || pose == StefanPose.BeardDown;
        }

        internal void HandlePlaceLadder(ShowParticipant sender, Vector3 position, float yaw)
        {
            if (m_LadderMode.Value != LadderMode.Carried || m_LadderCarrier.Value != sender.OwnerClientId)
            {
                return;
            }

            if (LadderGeometry.HorizontalDistance(position, sender.transform.position) > 3f)
            {
                position = sender.transform.position;
            }

            StandLadder(position, yaw);
        }

        void TryGrabBeard(ShowParticipant sender)
        {
            var beat = ServerBeat;
            if (beat == null || sender.Role != PerformerRole.Performer || m_BeatGoalReached ||
                (beat.Type != BeatType.GrabBeard && beat.Type != BeatType.BeardLift))
            {
                return;
            }

            if (LadderGeometry.HorizontalDistance(sender.transform.position, m_StefanPosition.Value) > 3f)
            {
                return;
            }

            // The beard only hangs down while Stefan is up on a standing ladder (the client prompt checks the same).
            if (beat.Type == BeatType.GrabBeard &&
                (m_StefanPose.Value != StefanPose.BeardDown || m_LadderMode.Value != LadderMode.Standing ||
                 sender.transform.position.y >= TrickDetector.LadderHeight))
            {
                return;
            }

            m_BeatGoalReached = true;
            ApplyTrick(TrickType.GrabBeard, TimingFor(TrickType.GrabBeard));
            ReactionRpc(CrowdReaction.Ooh);

            if (beat.Type == BeatType.GrabBeard)
            {
                sender.TeleportRpc(LadderTop + Vector3.up * 0.1f, m_LadderYaw.Value + 180f);
                AnnounceRpc($"Stefan hejser {sender.DisplayName} op i skægget!");
                m_BeatEndsEarlyAt = Now + 1.0;
            }
            else
            {
                var toCenter = ShowArena.RingCenter - sender.transform.position;
                toCenter.y = 0f;
                sender.LaunchRpc(Vector3.ClampMagnitude(toCenter, 1f) * 2f + Vector3.up * 11f);
                AnnounceRpc($"Stefan kaster {sender.DisplayName} op i luften med skægget!");
                m_BeatEndsEarlyAt = Now + 3.5;
            }
        }

        /// <summary>
        /// A trick on a built stage part (SB-7). Only counts when the part is really there, gives that trick and is
        /// near the performer, so a client can't make up tricks.
        /// </summary>
        internal void HandleStageTrick(ShowParticipant sender, TrickType trick, int partId)
        {
            var stage = StageBuildNetwork.Current;
            if (sender.Role != PerformerRole.Performer || m_Phase.Value != ShowPhase.Act || !StageTricks.IsStageTrick(trick) ||
                stage == null || !stage.Layout.TryGet(partId, out var part) || !StageTricks.Gives(part.Kind, trick) ||
                !StagePlayZones.IsNear(part, sender.transform.position) || !PassRateLimit(sender, 300 + (int)trick, 0.4))
            {
                return;
            }

            var gain = ApplyTrick(trick, TimingFor(trick));
            ApplyStageCombos(sender, trick);
            switch (trick)
            {
                case TrickType.RingDive:
                case TrickType.SwingLeap:
                    ReactionRpc(CrowdReaction.Ooh);
                    AnnounceRpc($"{sender.DisplayName}: {ShowTexts.Trick(trick).ToLowerInvariant()}!");
                    break;
                default:
                    if (gain > 1f)
                    {
                        ReactionRpc(CrowdReaction.Applause);
                    }

                    break;
            }
        }

        /// <summary>A built structure toppled with someone on it (SB-9). Called on the server by the stage bridge.</summary>
        internal void HandleStageCollapse()
        {
            if (!IsServer || m_Phase.Value != ShowPhase.Act || !PassGlobalRateLimit(400, 1.0))
            {
                return;
            }

            ApplyFail(FailType.StageCollapsed, "Scenen væltede med en optræder på!");
        }

        bool PassGlobalRateLimit(int key, double seconds)
        {
            var id = (ulong.MaxValue, key);
            if (m_RateLimits.TryGetValue(id, out var last) && Now - last < seconds)
            {
                return false;
            }

            m_RateLimits[id] = Now;
            return true;
        }

        internal void HandleTrick(ShowParticipant sender, TrickType trick)
        {
            if (sender.Role != PerformerRole.Performer || m_Phase.Value != ShowPhase.Act || StageTricks.IsStageTrick(trick) ||
                trick == TrickType.HoldSteady || trick == TrickType.GrabBeard || trick == TrickType.LadderPlaced ||
                trick == TrickType.SmokeRing || !PassRateLimit(sender, 100 + (int)trick, 0.4))
            {
                return;
            }

            // Never trust the client for score: tricks that need height are checked against the server's copy of
            // the player's position (owner-authoritative, so it lags a little; hence the tolerance).
            if ((trick == TrickType.Pose || trick == TrickType.JumpFromLadder) &&
                sender.transform.position.y < TrickDetector.LadderHeight - k_HeightTolerance)
            {
                return;
            }

            var gain = ApplyTrick(trick, TimingFor(trick), BlendTrickFactor(sender, trick));
            ApplyStageCombos(sender, trick);
            switch (trick)
            {
                case TrickType.Flip:
                case TrickType.JumpFromLadder:
                    ReactionRpc(CrowdReaction.Ooh);
                    break;
                case TrickType.Landing:
                    ReactionRpc(m_Model.Hype >= 67f ? CrowdReaction.Cheer : CrowdReaction.Applause);
                    break;
                default:
                    if (gain > 1f)
                    {
                        ReactionRpc(CrowdReaction.Applause);
                    }

                    break;
            }

            if (trick == TrickType.Flip)
            {
                AnnounceRpc($"{sender.DisplayName}: flip!");
            }
        }

        internal void HandleFail(ShowParticipant sender, FailType fail)
        {
            if (sender.Role != PerformerRole.Performer || m_Phase.Value != ShowPhase.Act ||
                fail == FailType.LadderFell || fail == FailType.LadderNotPlaced || fail == FailType.HitByProp ||
                !PassRateLimit(sender, 200 + (int)fail, 1.0))
            {
                return;
            }

            if (fail == FailType.Coughed)
            {
                ReactionRpc(CrowdReaction.Cough);
            }

            SicknessDirector.ReportShowMishap(sender.OwnerClientId, fail);

            ApplyFail(fail, $"{sender.DisplayName} {ShowTexts.FailVerb(fail)}");
        }

        internal void HandleSmokeRing(ShowParticipant sender, Vector3 origin, Vector3 direction)
        {
            if (sender.Role != PerformerRole.Performer || !sender.HasCigarettes || !InShow ||
                !PassRateLimit(sender, 300, 1.5))
            {
                return;
            }

            direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            var mouth = sender.transform.position + Vector3.up * 1.6f;
            if (Vector3.Distance(origin, mouth) > 1.5f)
            {
                origin = mouth;
            }

            SmokeRingRpc(origin, direction, sender.PackAdditive, sender.PackQuality);

            // Every smoke ring is a cigarette from the performer's pack: it counts for the sickness rules (SY-1) and
            // starts the pack's blend on stage, in the prep room or in the act (M4-5).
            var blend = sender.Pack;
            OnPackSmoked(sender, blend);

            if (m_Phase.Value != ShowPhase.Act || RingCoughed(sender, blend))
            {
                return;
            }

            var stefanHead = m_StefanPosition.Value + Vector3.up * 1.6f;
            var toStefan = stefanHead - origin;
            var hit = m_StefanPose.Value != StefanPose.Hidden && toStefan.magnitude < 9f && Vector3.Angle(direction, toStefan) < 20f;

            ApplyTrick(TrickType.SmokeRing, TimingFor(TrickType.SmokeRing), hit ? s_Tuning.SmokeRingHitMultiplier : 1f);
            m_Model.ApplySmokeInHall(blend.RingBonusHype);
            ApplyCigaretteTricks(sender, origin, direction);
            ReactionRpc(hit ? CrowdReaction.Cheer : CrowdReaction.Ooh);
            AnnounceRpc(hit ? $"{sender.DisplayName} puster en røgring, og Stefan stikker skægget igennem!" : $"{sender.DisplayName} puster en røgring.");

            var beat = ServerBeat;
            if (beat != null && beat.Type == BeatType.SmokeRing && !m_BeatGoalReached)
            {
                m_BeatGoalReached = true;
                m_BeatEndsEarlyAt = Now + 2.0;
            }
        }

        /// <summary>Server only (#51): a pickpocket was noticed in the audience. The crowd gasps and a running act loses a little hype.</summary>
        public void NotifyPickpocketNoticed(float hypePenalty)
        {
            if (!IsServer || m_Model == null || !InShow)
            {
                return;
            }

            m_Model.ApplyDisturbance(hypePenalty);
            ReactionRpc(CrowdReaction.Gasp);
        }

        internal void HandleJudgeCard(ShowParticipant sender, int value)
        {
            if (ShowRules.JudgeMayAct(m_Phase.Value, sender.Role))
            {
                sender.SetCardServer(Mathf.Clamp(value, 1, 10));
            }
        }

        internal void HandleJudgeReaction(ShowParticipant sender, bool positive)
        {
            if (!ShowRules.JudgeMayReact(m_Phase.Value, sender.Role) || !PassRateLimit(sender, 400, k_JudgeReactionCooldown))
            {
                return;
            }

            m_Model.ApplyJudgeReaction(positive);
            ReactionRpc(positive ? CrowdReaction.Applause : CrowdReaction.Boo);
        }

        internal void HandleDrink(ShowParticipant sender)
        {
            if (!ShowRules.JudgeMayAct(m_Phase.Value, sender.Role) || sender.Beers >= k_MaxBeers || !PassRateLimit(sender, 500, 1.0))
            {
                return;
            }

            sender.DrinkServer();
            ReactionRpc(CrowdReaction.Gulp);
        }

        internal void HandleThrow(ShowParticipant sender, Vector3 origin, Vector3 velocity)
        {
            if (!ShowRules.JudgeMayAct(m_Phase.Value, sender.Role))
            {
                return;
            }

            if (!sender.TryTakeThrowableServer(out var kind) )
            {
                return;
            }

            if (!PassRateLimit(sender, 600, k_ThrowCooldown - 0.2))
            {
                sender.ReturnThrowableServer(kind);
                return;
            }

            if (Vector3.Distance(origin, sender.transform.position) > 3f)
            {
                origin = sender.transform.position + Vector3.up * 1.6f;
            }

            velocity = Vector3.ClampMagnitude(velocity, 25f);
            ThrowRpc(kind, origin, velocity, sender.OwnerClientId);
        }

        /// <summary>Called by the server's copy of a thrown prop when it hits a player.</summary>
        internal void HandlePropHit(ulong targetClientId, ThrowableKind kind, ulong throwerClientId)
        {
            var target = FindParticipant(targetClientId);
            var thrower = FindParticipant(throwerClientId);
            if (target == null)
            {
                return;
            }

            target.HitRpc(kind);
            SicknessDirector.ReportShowMishap(target.OwnerClientId, FailType.HitByProp);
            ReactionRpc(kind == ThrowableKind.Tomato ? CrowdReaction.Splat : CrowdReaction.Clonk);

            var what = kind == ThrowableKind.Tomato ? "en tomat" : "en tom ølflaske";
            var who = thrower != null ? thrower.DisplayName : "Nogen";

            if (IsOnTop(target))
            {
                m_SwayVelocity += (Random.value < 0.5f ? -1f : 1f) * (kind == ThrowableKind.Bottle ? 30f : 12f);
            }

            if (target.Role == PerformerRole.Performer && m_Phase.Value == ShowPhase.Act)
            {
                ApplyFail(FailType.HitByProp, $"{who} ramte {target.DisplayName} med {what}!");
            }
            else
            {
                ReactionRpc(CrowdReaction.Laugh);
                AnnounceRpc($"{who} ramte {target.DisplayName} med {what}!");
            }
        }

        // ---------------------------------------------------------------- Helpers (server)

        float ApplyTrick(TrickType trick, float timing, float extra = 1f) => m_Model.ApplyTrick(trick, timing, extra);

        void ApplyFail(FailType fail, string message)
        {
            m_Model.ApplyFail(fail);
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

        static ShowParticipant FindParticipant(ulong clientId)
        {
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.OwnerClientId == clientId)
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
