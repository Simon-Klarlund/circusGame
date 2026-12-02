using System;
using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Night;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// A player's part in the show, on the player prefab. The server keeps the player's role and items in
    /// NetworkVariables; on the owner it reads the show input, detects tricks and sends requests to
    /// <see cref="ShowDirector"/>, which decides everything that changes the show.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonPlayer))]
    public sealed partial class ShowParticipant : NetworkBehaviour
    {
        const float k_Reach = 2.2f;
        const float k_PlaceDistance = 1.4f;
        const float k_DrinkSeconds = 1.5f;
        const float k_InhaleMin = 0.5f;
        const float k_InhaleMax = 2.6f;
        const float k_ThrowSpeed = 13f;

        static readonly List<ShowParticipant> s_All = new List<ShowParticipant>();

        readonly NetworkVariable<PerformerRole> m_Role = new NetworkVariable<PerformerRole>(PerformerRole.None);
        readonly NetworkVariable<bool> m_HasCigarettes = new NetworkVariable<bool>(false);
        readonly NetworkVariable<Additive> m_PackAdditive = new NetworkVariable<Additive>(Additive.None);
        readonly NetworkVariable<int> m_PackQuality = new NetworkVariable<int>(StageBlendEffects.DefaultPackQuality);
        readonly NetworkVariable<bool> m_PackFromShelf = new NetworkVariable<bool>(false);
        readonly NetworkVariable<bool> m_HasSmoked = new NetworkVariable<bool>(false);
        readonly NetworkVariable<WizardEffect> m_WizardEffect = new NetworkVariable<WizardEffect>(WizardEffect.None);
        readonly NetworkVariable<int> m_Card = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Beers = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Tomatoes = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Bottles = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Throws = new NetworkVariable<int>(0);
        readonly NetworkVariable<bool> m_Holding = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        FirstPersonPlayer m_Player;

        // Server-side.
        float m_SteadyInput;
        float m_SteadyInputTime;
        NightItem m_ShelfPack;
        double m_WizardStartedAt;

        // Owner-side.
        ShowInput m_Input;
        readonly TrickDetector m_Tricks = new TrickDetector();
        ShowInteraction? m_PromptAction;
        bool m_PromptPlacesLadder;
        bool m_PromptHolds;
        float m_SteadySendTimer;
        float m_DrinkProgress;
        float m_InhaleSeconds;
        bool m_Inhaling;
        float m_LastThrowTime = -10f;
        float m_HitFlashUntil;
        float m_JoltStarted = -10f;
        float m_JoltSeconds = 1f;
        float m_JoltDegrees;

        /// <summary>All participants on this machine.</summary>
        public static IReadOnlyList<ShowParticipant> All => s_All;

        /// <summary>The ShowParticipant owned by <paramref name="clientId"/> on this machine, or null.</summary>
        public static ShowParticipant ForClient(ulong clientId)
        {
            foreach (var participant in s_All)
            {
                if (participant != null && participant.OwnerClientId == clientId)
                {
                    return participant;
                }
            }

            return null;
        }

        /// <summary>The local player's participant, or null.</summary>
        public static ShowParticipant Local { get; private set; }

        /// <summary>Raised on the owner when a thrown prop hits this player.</summary>
        public static event Action<ThrowableKind> LocalHit;

        public PerformerRole Role => m_Role.Value;
        public bool HasCigarettes => m_HasCigarettes.Value;

        /// <summary>The blend of the pack this performer holds (#40). Stefan's standard pack is plain tobacco.</summary>
        public Additive PackAdditive => m_PackAdditive.Value;

        /// <summary>The quality (0 to 100) of the pack this performer holds. Stefan's standard pack is 50.</summary>
        public int PackQuality => m_PackQuality.Value;

        /// <summary>True when the pack came from the show shelf (a pack from the night), not Stefan's table.</summary>
        public bool PackFromShelf => m_PackFromShelf.Value;

        /// <summary>True once the performer has smoked from their pack this show; its stage effect lasts until the show ends (M4-5).</summary>
        public bool HasSmoked => m_HasSmoked.Value;

        /// <summary>What the pack does on stage, whether or not it has been smoked yet.</summary>
        public StageBlendModifiers Pack => ShowDirector.Blends.For(PackAdditive, PackQuality);

        /// <summary>What the pack does on stage right now: nothing until the performer has smoked from it.</summary>
        public StageBlendModifiers ActiveBlend =>
            HasCigarettes && HasSmoked ? ShowDirector.Blends.For(PackAdditive, PackQuality, m_WizardEffect.Value) : StageBlendModifiers.None;

        /// <summary>The wizard-dust effect running on this performer now (TS-1), or None. Replicated to every machine.</summary>
        public WizardEffect ActiveWizardEffect => m_WizardEffect.Value;

        public int Card => m_Card.Value;
        public int Beers => m_Beers.Value;
        public int Tomatoes => m_Tomatoes.Value;
        public int Bottles => m_Bottles.Value;
        public int Throws => m_Throws.Value;
        public bool IsHoldingLadder => m_Holding.Value;
        public string DisplayName => m_Player != null ? m_Player.DisplayName : "Player";

        /// <summary>The first-person player this participant belongs to.</summary>
        public FirstPersonPlayer Player => m_Player;

        /// <summary>Server: the holder's latest steadying input, −1 to 1, or 0 when it is stale.</summary>
        public float SteadyInput => Time.time - m_SteadyInputTime < 0.3f ? m_SteadyInput : 0f;

        /// <summary>Owner: what pressing E does right now (English), or null.</summary>
        public string Prompt { get; private set; }

        const float k_StopConfirmSeconds = 4f;
        float m_StopConfirmUntil;

        /// <summary>Owner: the number on the judge's card that the scroll wheel has picked.</summary>
        public int PendingCard { get; private set; } = 6;

        public float DrinkProgress => m_DrinkProgress / k_DrinkSeconds;
        public float InhaleProgress => m_Inhaling ? m_InhaleSeconds / InhaleMax : 0f;
        public bool ShowHypeMeter { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_All.Clear();
            Local = null;
            LocalHit = null;
        }

        void Awake()
        {
            m_Player = GetComponent<FirstPersonPlayer>();
        }

        public override void OnNetworkSpawn()
        {
            s_All.Add(this);
            s_All.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));

            if (IsOwner)
            {
                Local = this;
                m_Input = new ShowInput();
                m_Input.Enable();
                m_Player.Jumped += OnJumped;
                m_Player.Landed += OnLanded;
            }
        }

        public override void OnNetworkDespawn()
        {
            Cleanup();
        }

        public override void OnDestroy()
        {
            Cleanup();
            base.OnDestroy();
        }

        void Cleanup()
        {
            ReturnShelfPackServer();
            s_All.Remove(this);
            if (Local == this)
            {
                Local = null;
            }

            if (m_Input != null)
            {
                m_Player.Jumped -= OnJumped;
                m_Player.Landed -= OnLanded;
                m_Player.MovementLocked = false;
                m_Player.YawLocked = false;
                m_Player.CameraRoll = 0f;
                m_Player.MoveSpeedMultiplier = 1f;
                m_Player.JumpHeightMultiplier = 1f;
                m_Input.Dispose();
                m_Input = null;
            }
        }

        // ---------------------------------------------------------------- Server-side state changes

        internal void SetRoleServer(PerformerRole role) => m_Role.Value = role;

        /// <summary>
        /// Server: the performer takes Stefan's standard pack from the table. A shelf pack they had and haven't smoked
        /// goes back on the shelf; once they have smoked, the pack can't be swapped.
        /// </summary>
        internal void GiveCigarettesServer()
        {
            if (m_HasCigarettes.Value && m_HasSmoked.Value)
            {
                return;
            }

            ReturnShelfPackServer();
            SetPackServer(Additive.None, StageBlendEffects.DefaultPackQuality, false);
        }

        /// <summary>Server: the shelf pack this performer holds for the show, or empty.</summary>
        internal NightItem ShelfPackServer => m_ShelfPack;

        /// <summary>Server: the performer takes a pack from the show shelf (M4-4). The shelf has already taken back the old one.</summary>
        internal void GiveShelfPackServer(NightItem pack)
        {
            m_ShelfPack = pack;
            SetPackServer(pack.Additive, pack.Quality, true);
        }

        /// <summary>Server: the first cigarette from the pack is smoked; from now on its blend works until the show ends.</summary>
        internal void MarkSmokedServer()
        {
            m_HasSmoked.Value = true;

            // A smoked pack is used up: it never goes back on the shelf (one pack per show, SC-1).
            m_ShelfPack = NightItem.Empty;
        }

        void SetPackServer(Additive additive, int quality, bool fromShelf)
        {
            m_PackAdditive.Value = additive;
            m_PackQuality.Value = quality;
            m_PackFromShelf.Value = fromShelf;
            m_HasCigarettes.Value = true;
        }

        /// <summary>Server: an unsmoked pack from the shelf goes back there (show over, swapped, player left).</summary>
        void ReturnShelfPackServer()
        {
            if (m_ShelfPack.IsEmpty)
            {
                return;
            }

            var pack = m_ShelfPack;
            m_ShelfPack = NightItem.Empty;
            var shelf = ShowShelfNetwork.Current;
            if (shelf != null)
            {
                shelf.ReturnServer(pack);
            }
        }

        /// <summary>Server: the rolled wizard-dust effect starts at <paramref name="now"/> (server time).</summary>
        internal void StartWizardEffectServer(WizardEffect effect, double now)
        {
            m_WizardStartedAt = now;
            m_WizardEffect.Value = effect;
        }

        /// <summary>Server: when the running wizard effect began (server time).</summary>
        internal double WizardStartedAtServer => m_WizardStartedAt;

        /// <summary>Server: the wizard effect has worn off or the show is over.</summary>
        internal void ClearWizardEffectServer() => m_WizardEffect.Value = WizardEffect.None;

        internal void SetCardServer(int value) => m_Card.Value = value;

        internal void ResetForShowServer(int tomatoes)
        {
            ReturnShelfPackServer();
            m_HasCigarettes.Value = false;
            m_PackAdditive.Value = Additive.None;
            m_PackQuality.Value = StageBlendEffects.DefaultPackQuality;
            m_PackFromShelf.Value = false;
            m_HasSmoked.Value = false;
            m_WizardEffect.Value = WizardEffect.None;
            m_Card.Value = 0;
            m_Beers.Value = 0;
            m_Bottles.Value = 0;
            m_Throws.Value = 0;
            m_Tomatoes.Value = tomatoes;
        }

        internal void DrinkServer()
        {
            m_Beers.Value++;
            m_Bottles.Value++;
        }

        internal bool TryTakeThrowableServer(out ThrowableKind kind)
        {
            if (m_Tomatoes.Value > 0)
            {
                m_Tomatoes.Value--;
                m_Throws.Value++;
                kind = ThrowableKind.Tomato;
                return true;
            }

            if (m_Bottles.Value > 0)
            {
                m_Bottles.Value--;
                m_Throws.Value++;
                kind = ThrowableKind.Bottle;
                return true;
            }

            kind = ThrowableKind.Tomato;
            return false;
        }

        internal void ReturnThrowableServer(ThrowableKind kind)
        {
            m_Throws.Value--;
            if (kind == ThrowableKind.Tomato)
            {
                m_Tomatoes.Value++;
            }
            else
            {
                m_Bottles.Value++;
            }
        }

        // ---------------------------------------------------------------- RPCs from the owner to the server

        bool FromOwner(RpcParams rpcParams) => rpcParams.Receive.SenderClientId == OwnerClientId && ShowDirector.Instance != null;

        // The server never trusts the numbers or enum values a client sends: NaN or infinity would poison the ladder, the
        // smoke rings and the thrown props, and a made-up trick or fail would give hype the owner never earned.
        static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        /// <summary>The tricks the owner's own client detects and reports. Stage tricks and combos have their own checks; the rest are server-made.</summary>
        internal static bool IsClientTrick(TrickType trick) =>
            trick == TrickType.Pose || trick == TrickType.JumpFromLadder || trick == TrickType.Flip ||
            trick == TrickType.Landing || trick == TrickType.Bow;

        /// <summary>The fails the owner's own client detects and reports.</summary>
        internal static bool IsClientFail(FailType fail) =>
            fail == FailType.FellDown || fail == FailType.LandedBadly || fail == FailType.Coughed || fail == FailType.BowedWrong;

        [Rpc(SendTo.Server)]
        void InteractRpc(ShowInteraction interaction, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams)) ShowDirector.Instance.HandleInteraction(this, interaction);
        }

        [Rpc(SendTo.Server)]
        void PlaceLadderRpc(Vector3 position, float yaw, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams) && IsFinite(position) && IsFinite(yaw)) ShowDirector.Instance.HandlePlaceLadder(this, position, yaw);
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        void SteadyRpc(float input, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !IsFinite(input)) return;
            m_SteadyInput = Mathf.Clamp(input, -1f, 1f);
            m_SteadyInputTime = Time.time;
        }

        [Rpc(SendTo.Server)]
        void TrickRpc(TrickType trick, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams) && IsClientTrick(trick)) ShowDirector.Instance.HandleTrick(this, trick);
        }

        /// <summary>Owner only: tells the server about a trick on a built stage part (SB-7). The server checks it.</summary>
        internal void ReportStageTrick(TrickType trick, int partId)
        {
            if (IsOwner && IsSpawned)
            {
                StageTrickRpc(trick, partId);
            }
        }

        [Rpc(SendTo.Server)]
        void StageTrickRpc(TrickType trick, int partId, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams)) ShowDirector.Instance.HandleStageTrick(this, trick, partId);
        }

        [Rpc(SendTo.Server)]
        void FailRpc(FailType fail, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams) && IsClientFail(fail)) ShowDirector.Instance.HandleFail(this, fail);
        }

        [Rpc(SendTo.Server)]
        void SmokeRingRpc(Vector3 origin, Vector3 direction, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams) && IsFinite(origin) && IsFinite(direction)) ShowDirector.Instance.HandleSmokeRing(this, origin, direction);
        }

        [Rpc(SendTo.Server)]
        void JudgeCardRpc(int value, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams)) ShowDirector.Instance.HandleJudgeCard(this, value);
        }

        [Rpc(SendTo.Server)]
        void JudgeReactionRpc(bool positive, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams)) ShowDirector.Instance.HandleJudgeReaction(this, positive);
        }

        [Rpc(SendTo.Server)]
        void DrinkRpc(RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams)) ShowDirector.Instance.HandleDrink(this);
        }

        [Rpc(SendTo.Server)]
        void ThrowRequestRpc(Vector3 origin, Vector3 velocity, RpcParams rpcParams = default)
        {
            if (FromOwner(rpcParams) && IsFinite(origin) && IsFinite(velocity)) ShowDirector.Instance.HandleThrow(this, origin, velocity);
        }

        // ---------------------------------------------------------------- RPCs from the server to the owner

        /// <summary>Moves this player (the owner moves its own body).</summary>
        [Rpc(SendTo.Owner)]
        internal void TeleportRpc(Vector3 position, float yaw)
        {
            m_Player.TeleportTo(position, yaw);
        }

        [Rpc(SendTo.Owner)]
        internal void LaunchRpc(Vector3 velocity)
        {
            m_Player.Launch(velocity);
        }

        /// <summary>
        /// The pack's blend shakes the owner (M4-5): a shove and a short roll of the view, for a bad batch toppling you,
        /// a stumble or a chili cough.
        /// </summary>
        [Rpc(SendTo.Owner)]
        internal void BlendJoltRpc(Vector3 push, float rollDegrees, float seconds)
        {
            m_Player.Push(push);
            m_JoltStarted = Time.time;
            m_JoltDegrees = rollDegrees;
            m_JoltSeconds = Mathf.Max(0.1f, seconds);
        }

        [Rpc(SendTo.Owner)]
        internal void HitRpc(ThrowableKind kind)
        {
            m_HitFlashUntil = Time.time + 0.4f;
            LocalHit?.Invoke(kind);
        }

        // ---------------------------------------------------------------- Owner input

        void Update()
        {
            if (!IsSpawned || !IsOwner || m_Input == null)
            {
                return;
            }

            var director = ShowDirector.Instance;
            if (m_Input.ToggleHypeMeterPressed)
            {
                ShowHypeMeter = !ShowHypeMeter;
            }

            if (director == null || Cursor.lockState != CursorLockMode.Locked)
            {
                SetHolding(false);
                Prompt = null;
                return;
            }

            var isHost = OwnerClientId == NetworkManager.ServerClientId;
            if (isHost && m_Input.StopShowPressed && director.InShow)
            {
                // Two presses within a few seconds stop the show (#402), so a stray key doesn't end it for everyone.
                if (Time.unscaledTime <= m_StopConfirmUntil)
                {
                    m_StopConfirmUntil = 0f;
                    InteractRpc(ShowInteraction.StopShow);
                }
                else
                {
                    m_StopConfirmUntil = Time.unscaledTime + k_StopConfirmSeconds;
                    ShowDirector.AnnounceLocal("Stop the show for everyone? Press Backspace again.");
                }
            }

            UpdatePrompt(director, isHost);
            UpdateHolding(director);

            if (m_Input.InteractPressed && !m_PromptHolds)
            {
                if (m_PromptPlacesLadder)
                {
                    var forward = m_Player.transform.forward;
                    forward.y = 0f;
                    var position = m_Player.transform.position + forward.normalized * k_PlaceDistance;
                    position.y = 0f;
                    PlaceLadderRpc(position, m_Player.transform.eulerAngles.y);
                }
                else if (m_PromptAction.HasValue)
                {
                    InteractRpc(m_PromptAction.Value);
                }
            }

            if (Role == PerformerRole.Performer && director.Phase == ShowPhase.Act)
            {
                UpdatePerformer(director);
            }

            // Playtest 2: smoking only worked during the act, so the pack seemed dead in the prep room. Smoke rings
            // outside the act are just for show (the director only scores them in the act).
            if (Role == PerformerRole.Performer && director.InShow && director.Phase != ShowPhase.Results)
            {
                UpdateSmoking();
            }
            else
            {
                m_Inhaling = false;
            }

            if (Role == PerformerRole.Judge && director.InShow && director.Phase != ShowPhase.Results)
            {
                UpdateJudge();
            }
            else
            {
                m_DrinkProgress = 0f;
            }

            // Drunk judges sway a little; hits give a short jolt.
            var roll = Beers > 0 ? Mathf.Sin(Time.time * 1.3f) * Beers * 1.2f + Mathf.Sin(Time.time * 3.1f) * Beers * 0.3f : 0f;
            if (Time.time < m_HitFlashUntil)
            {
                roll += Mathf.Sin(Time.time * 60f) * 6f;
            }

            roll += UpdateBlendFeel(director);
            m_Player.CameraRoll = roll;
        }

        // ---------------------------------------------------------------- Trick detection (owner)

        void OnJumped()
        {
            m_Tricks.OnTakeOff();
            var director = ShowDirector.Instance;
            if (director == null || director.Phase != ShowPhase.Act || Role != PerformerRole.Performer)
            {
                return;
            }

            // Jumped is raised after the first step up, so allow for that.
            if (m_Tricks.IsJumpFromLadder(m_Player.transform.position.y - 0.2f))
            {
                TrickRpc(TrickType.JumpFromLadder);
            }
        }

        void OnLanded(float fallHeight)
        {
            var director = ShowDirector.Instance;
            if (director == null || director.Phase != ShowPhase.Act || Role != PerformerRole.Performer)
            {
                return;
            }

            // Landing on a built trampoline is the start of a bounce, not a landing to judge (SB-8).
            if (CircusGame.Stage.StagePlayground.IsOnTrampoline(m_Player.transform.position))
            {
                return;
            }

            if (!m_Tricks.TryEvaluateLanding(fallHeight, m_Player.Pitch, m_Player.JumpedThisAir,
                    director.LadderMode == LadderMode.Fallen, out var isFail, out var trick, out var fail))
            {
                return;
            }

            if (isFail)
            {
                FailRpc(fail);
            }
            else
            {
                TrickRpc(trick);
            }
        }
    }
}
