using System;
using System.Collections.Generic;
using CircusGame.Networking;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace CircusGame.Player
{
    /// <summary>
    /// A networked first-person player. The owner reads input, moves with a <see cref="CharacterController"/> and
    /// drives the camera; <see cref="OwnerNetworkTransform"/> sends the body's position and yaw to everyone else.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class FirstPersonPlayer : NetworkBehaviour
    {
        const float k_FallLimitY = -25f;
        const float k_TeleportFadeDistance = 8f;

        // How long a climb zone ignores the player after a jump or launch off it.
        const float k_ClimbLetGoSeconds = 0.35f;

        static readonly List<FirstPersonPlayer> s_Players = new List<FirstPersonPlayer>();

        [Header("Krop")]
        [SerializeField] float m_Height = 1.8f;
        [SerializeField] float m_Radius = 0.35f;
        [SerializeField] float m_EyeHeight = 1.6f;
        [SerializeField] Material m_BodyMaterial;

        [Header("Movement")]
        [SerializeField] float m_WalkSpeed = 4f;
        [SerializeField] float m_SprintSpeed = 6.5f;
        [SerializeField] float m_JumpHeight = 1.1f;
        [SerializeField] float m_Gravity = -20f;

        [Header("Kamera")]
        [SerializeField] float m_MouseDegreesPerPixel = 0.1f;
        [SerializeField] float m_StickDegreesPerSecond = 180f;
        [SerializeField] float m_PitchLimit = 85f;
        [SerializeField] float m_FieldOfView = 75f;

        [Header("Klatring")]
        [SerializeField] float m_ClimbSpeed = 2.4f;

        readonly NetworkVariable<int> m_Slot = new NetworkVariable<int>(-1);

        CharacterController m_Controller;
        NetworkTransform m_NetworkTransform;
        Transform m_CameraPivot;
        PlayerAppearance m_Appearance;
        FirstPersonInput m_Input;
        float m_Pitch;
        float m_VerticalVelocity;
        Vector3 m_SpawnPosition;
        Quaternion m_SpawnRotation;

        Camera m_Camera;
        bool m_OwnsCamera;
        Transform m_CameraHomeParent;
        Vector3 m_CameraHomePosition;
        Quaternion m_CameraHomeRotation;
        float m_CameraHomeFieldOfView;
        float m_CameraHomeNearClip;

        bool m_WasGrounded = true;
        float m_ClimbBlockedUntil;
        bool m_JumpedOffClimb;
        float m_AirStartY;
        float m_AirMaxY;
        bool m_JumpedThisAir;
        Vector3 m_ExternalVelocity;
        Transform m_Seat;
        bool m_Seated;
        string m_DisplayName;
        int m_DisplayNameSlot = int.MinValue;
        int m_DisplayNameVersion = -1;
        float m_SeatYaw;

        /// <summary>All spawned players on this machine, local and remote.</summary>
        public static IReadOnlyList<FirstPersonPlayer> Players => s_Players;

        /// <summary>The FirstPersonPlayer owned by <paramref name="clientId"/> on this machine, or null.</summary>
        public static FirstPersonPlayer ForClient(ulong clientId)
        {
            // Indexed loop: foreach over the list through this accessor would box an enumerator every call.
            for (var i = 0; i < s_Players.Count; i++)
            {
                var player = s_Players[i];
                if (player != null && player.OwnerClientId == clientId)
                {
                    return player;
                }
            }

            return null;
        }

        /// <summary>The player controlled on this machine, or null when not in a game.</summary>
        public static FirstPersonPlayer Local { get; private set; }

        /// <summary>0-based player slot assigned by the host. -1 until it has arrived.</summary>
        public int Slot => m_Slot.Value;

        public string DisplayName
        {
            get
            {
                // Cached per slot and name version: this is read from OnGUI every frame. A picked name (ST-6) wins.
                var slot = Slot;
                var version = PlayerNameNetwork.Version;
                if (m_DisplayName == null || m_DisplayNameSlot != slot || m_DisplayNameVersion != version)
                {
                    m_DisplayNameSlot = slot;
                    m_DisplayNameVersion = version;
                    m_DisplayName = PlayerNameNetwork.TryGetName(OwnerClientId, out var picked) ? picked
                        : slot >= 0 ? $"Player {slot + 1}" : "Player";
                }

                return m_DisplayName;
            }
        }

        /// <summary>True while pinned to a seat, for example in the truck. Walking and jumping are off.</summary>
        public bool IsSeated => m_Seated;

        /// <summary>
        /// Asked every frame on the owner with the player's feet position: true when the player is in front of
        /// something climbable (the show ladder). Holding forward then climbs up, back climbs down.
        /// </summary>
        public static Func<Vector3, bool> ClimbZoneQuery;

        /// <summary>
        /// A second climb zone source next to <see cref="ClimbZoneQuery"/> (which Stefan's ladder owns): ladders,
        /// ropes and swings built in the stage builder. Takes the feet position.
        /// </summary>
        public static Func<Vector3, bool> ExtraClimbZoneQuery;

        /// <summary>True while the jump button is held (owner only), for pumping a trampoline bounce.</summary>
        public bool JumpHeld => m_Input != null && !MovementLocked && m_Input.JumpHeld;

        /// <summary>True while the player hangs in a climb zone (owner only).</summary>
        public bool IsClimbing { get; private set; }

        /// <summary>Owner only: true while standing on something.</summary>
        public bool IsGrounded => m_Controller != null && m_Controller.isGrounded;

        /// <summary>Owner only: camera pitch in degrees, negative when looking up.</summary>
        public float Pitch => m_Pitch;

        /// <summary>Owner only: look input this frame in degrees (also when yaw is locked).</summary>
        public Vector2 LastLookDegrees { get; private set; }

        /// <summary>Owner only: degrees turned around the vertical axis since leaving the ground.</summary>
        public float AirYawDegrees { get; private set; }

        /// <summary>Owner only: true when the current time in the air started with a jump.</summary>
        public bool JumpedThisAir => m_JumpedThisAir;

        /// <summary>Owner only: while true, WASD and jumping do nothing (holding the ladder, being hoisted).</summary>
        public bool MovementLocked { get; set; }

        /// <summary>Owner only: while true, mouse X does not turn the body (it steadies the ladder instead).</summary>
        public bool YawLocked { get; set; }

        /// <summary>Owner only: extra camera roll in degrees (drunk judges sway).</summary>
        public float CameraRoll { get; set; }

        /// <summary>Owner only: multiplies walking, running and climbing speed (a chili blend on stage, M4-5). 1 is normal.</summary>
        public float MoveSpeedMultiplier { get; set; } = 1f;

        /// <summary>
        /// Owner only: extra camera roll in degrees from a prank (#73), added on top of <see cref="CameraRoll"/>. Kept
        /// apart because the show writes <see cref="CameraRoll"/> every frame.
        /// </summary>
        public float PrankRoll { get; set; }

        /// <summary>
        /// Owner only: a short camera jolt in degrees (hammering tent pegs POL-30, truck bumps POL-21), added on top of the
        /// other rolls. Set it to kick; it fades back to 0 by itself, so several systems can share it.
        /// </summary>
        public float ShakeRoll { get; set; }

        float m_GlanceUntil;
        Vector3 m_GlancePoint;

        /// <summary>
        /// Owner only: turns the view smoothly towards <paramref name="point"/> for <paramref name="seconds"/>, ignoring
        /// the mouse meanwhile, then hands the look back (the big top standing, POL-31). Does nothing while seated.
        /// </summary>
        public void GlanceAt(Vector3 point, float seconds)
        {
            m_GlancePoint = point;
            m_GlanceUntil = Time.time + seconds;
        }

        /// <summary>Owner only: multiplies speed on top of <see cref="MoveSpeedMultiplier"/> while pranked (#73). 1 is normal.</summary>
        public float PrankSpeedMultiplier { get; set; } = 1f;

        /// <summary>Owner only: multiplies the jump height (the wizard-dust jump off the ladder, M4-5). 1 is normal.</summary>
        public float JumpHeightMultiplier { get; set; } = 1f;

        /// <summary>Owner only: the camera this player looks through, or null.</summary>
        public Camera ViewCamera => m_Camera;

        /// <summary>Owner only: raised when the player jumps off the ground.</summary>
        public event Action Jumped;

        /// <summary>Owner only: raised on landing with the height fallen from the highest point in the air.</summary>
        public event Action<float> Landed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Players.Clear();
            Local = null;
            ExtraClimbZoneQuery = null;
        }

        void Awake()
        {
            if (!TryGetComponent(out m_Controller))
            {
                m_Controller = gameObject.AddComponent<CharacterController>();
            }

            m_Controller.height = m_Height;
            m_Controller.radius = m_Radius;
            m_Controller.center = new Vector3(0f, m_Height * 0.5f, 0f);
            m_Controller.stepOffset = 0.35f;
            m_Controller.slopeLimit = 50f;
            m_Controller.skinWidth = 0.05f;
            m_Controller.minMoveDistance = 0f;

            m_NetworkTransform = GetComponent<NetworkTransform>();

            m_CameraPivot = new GameObject("CameraPivot").transform;
            m_CameraPivot.SetParent(transform, false);
            m_CameraPivot.localPosition = new Vector3(0f, m_EyeHeight, 0f);
        }

        public override void OnNetworkSpawn()
        {
            s_Players.Add(this);

            if (IsServer && SessionService.Current != null && SessionService.Current.TryGetSlot(OwnerClientId, out var slot))
            {
                m_Slot.Value = slot;
            }

            m_Appearance = new PlayerAppearance(transform, m_BodyMaterial, m_Height, m_Radius, m_EyeHeight);
            m_Appearance.SetColor(PlayerAppearance.ColorForSlot(m_Slot.Value));
            m_Appearance.SetFirstPerson(IsOwner);
            m_Slot.OnValueChanged += OnSlotChanged;

            gameObject.name = $"Player (client {OwnerClientId}{(IsOwner ? ", lokal" : string.Empty)})";

            if (IsOwner)
            {
                Local = this;
                m_SpawnPosition = transform.position;
                m_SpawnRotation = transform.rotation;
                m_Pitch = 0f;
                m_VerticalVelocity = 0f;

                m_Input = new FirstPersonInput();
                m_Input.Enable();
                AttachCamera();
                SetCursorLocked(true);
            }
        }

        public override void OnNetworkDespawn()
        {
            s_Players.Remove(this);
            m_Slot.OnValueChanged -= OnSlotChanged;

            if (IsOwner)
            {
                ReleaseLocalPlayer();
            }

            m_Appearance?.Dispose();
            m_Appearance = null;
        }

        public override void OnDestroy()
        {
            // Normally done in OnNetworkDespawn; this is a safety net so the cursor and camera are never left behind.
            s_Players.Remove(this);
            if (Local == this)
            {
                ReleaseLocalPlayer();
            }

            m_Appearance?.Dispose();
            m_Appearance = null;
            base.OnDestroy();
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner || m_Input == null)
            {
                return;
            }

            var deltaTime = Time.deltaTime;

            // A panel (phone, wardrobe, rolling table) owns the mouse and handles Esc itself.
            if (m_Input.ToggleCursorPressed && !CircusGame.UI.UiMenus.OwnsCursor)
            {
                SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
            }

            if (Cursor.lockState == CursorLockMode.Locked && !CircusGame.UI.UiMenus.WardrobeOpen)
            {
                var sensitivity = CircusGame.UI.GameSettings.Sensitivity;
                Look(m_Input.ReadLookDegrees(m_MouseDegreesPerPixel * sensitivity, m_StickDegreesPerSecond * sensitivity, deltaTime));
            }
            else
            {
                LastLookDegrees = Vector2.zero;
            }

            if (IsSeated)
            {
                return;
            }

            Move(deltaTime);

            if (transform.position.y < k_FallLimitY)
            {
                CircusGame.UI.LoadingScreen.Flash(0.25f);
                Teleport(m_SpawnPosition, m_SpawnRotation);
            }
        }

        void LateUpdate()
        {
            if (IsSpawned && IsOwner && m_CameraPivot != null)
            {
                ShakeRoll = Mathf.MoveTowards(ShakeRoll, 0f, Time.deltaTime * 12f);
                m_CameraPivot.localRotation = Quaternion.Euler(m_Pitch, 0f, CameraRoll + PrankRoll + ShakeRoll);
            }

            if (!m_Seated)
            {
                return;
            }

            if (m_Seat == null)
            {
                // The vehicle vanished under us (for example it was despawned); don't stay frozen in mid-air.
                StandUp(transform.position, transform.rotation);
                return;
            }

            // Runs after the vehicle has moved this frame. The owner also keeps their own head turn; on other
            // machines the rotation comes from the network and only the position is pinned, so riders don't lag.
            if (IsOwner)
            {
                transform.SetPositionAndRotation(m_Seat.position, m_Seat.rotation * Quaternion.Euler(0f, m_SeatYaw, 0f));
            }
            else
            {
                transform.position = m_Seat.position;
            }
        }

        /// <summary>
        /// Pins this player to <paramref name="seat"/> (feet at the anchor) until <see cref="StandUp"/>. Called on every
        /// machine by the vehicle, so the collider is off everywhere and the player doesn't push the vehicle around.
        /// </summary>
        public void Sit(Transform seat)
        {
            if (seat == null)
            {
                return;
            }

            m_Seat = seat;
            m_Seated = true;
            m_SeatYaw = 0f;
            m_VerticalVelocity = 0f;
            m_Controller.enabled = false;
        }

        /// <summary>
        /// Unpins the player. The owner moves to <paramref name="position"/>; other machines ignore it and wait for
        /// the owner's next network update.
        /// </summary>
        public void StandUp(Vector3 position, Quaternion rotation)
        {
            if (!m_Seated)
            {
                return;
            }

            m_Seat = null;
            m_Seated = false;
            if (IsOwner)
            {
                transform.SetPositionAndRotation(position, rotation);
                m_VerticalVelocity = 0f;
            }

            m_Controller.enabled = true;
        }

        void Look(Vector2 degrees)
        {
            if (Time.time < m_GlanceUntil && !IsSeated && !YawLocked && m_CameraPivot != null)
            {
                var to = m_GlancePoint - m_CameraPivot.position;
                var blend = 1f - Mathf.Exp(-6f * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f), blend);
                var pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                m_Pitch = Mathf.Lerp(m_Pitch, Mathf.Clamp(pitch, -m_PitchLimit, m_PitchLimit), blend);
                LastLookDegrees = Vector2.zero;
                return;
            }

            LastLookDegrees = degrees;
            if (IsSeated)
            {
                m_SeatYaw = Mathf.Repeat(m_SeatYaw + degrees.x + 180f, 360f) - 180f;
            }
            else if (!YawLocked)
            {
                transform.Rotate(0f, degrees.x, 0f, Space.Self);
                if (!m_Controller.isGrounded)
                {
                    AirYawDegrees += Mathf.Abs(degrees.x);
                }
            }

            m_Pitch = Mathf.Clamp(m_Pitch - degrees.y, -m_PitchLimit, m_PitchLimit);
        }

        void Move(float deltaTime)
        {
            // A menu that has the cursor (wardrobe, phone, Esc) must not walk the player around.
            var inputBlocked = MovementLocked || CircusGame.UI.UiMenus.WardrobeOpen || Cursor.lockState != CursorLockMode.Locked;
            var input = inputBlocked ? Vector2.zero : m_Input.Move;
            var direction = transform.right * input.x + transform.forward * input.y;
            var speed = (m_Input.Sprinting ? m_SprintSpeed : m_WalkSpeed) * MoveSpeedMultiplier * PrankSpeedMultiplier;
            var jumpSpeed = Mathf.Sqrt(2f * m_JumpHeight * Mathf.Max(0.1f, JumpHeightMultiplier) * -m_Gravity);
            var jumped = false;

            var inZone = (ClimbZoneQuery != null && ClimbZoneQuery(transform.position)) ||
                         (ExtraClimbZoneQuery != null && ExtraClimbZoneQuery(transform.position));
            // Right after a jump or a throw the zone lets go, or it would catch the player again in the next frame.
            var climbing = !inputBlocked && inZone && Time.time >= m_ClimbBlockedUntil &&
                           (input.y > 0.1f || !m_Controller.isGrounded);
            IsClimbing = climbing;

            if (climbing)
            {
                // On the ladder: forward climbs up, back climbs down, nothing hangs on.
                var climbSpeed = m_ClimbSpeed * MoveSpeedMultiplier * PrankSpeedMultiplier;
                m_VerticalVelocity = input.y > 0.1f ? climbSpeed : input.y < -0.1f ? -climbSpeed : 0f;
                direction *= 0.5f;
                if (!inputBlocked && m_Input.JumpPressed)
                {
                    // Jump backwards off the ladder.
                    m_VerticalVelocity = jumpSpeed;
                    m_ExternalVelocity = -transform.forward * 3f;
                    m_ClimbBlockedUntil = Time.time + k_ClimbLetGoSeconds;
                    // Climbing counts as grounded, so the take-off is only seen next frame; remember it was a jump.
                    m_JumpedOffClimb = true;
                    jumped = true;
                }
            }
            else
            {
                if (m_Controller.isGrounded)
                {
                    // Keep a small downward push so isGrounded stays true on slopes and steps.
                    if (m_VerticalVelocity < 0f)
                    {
                        m_VerticalVelocity = -2f;
                    }

                    if (!inputBlocked && m_Input.JumpPressed)
                    {
                        m_VerticalVelocity = jumpSpeed;
                        jumped = true;
                    }
                }

                m_VerticalVelocity += m_Gravity * deltaTime;
            }

            var velocity = direction * speed + m_ExternalVelocity + Vector3.up * m_VerticalVelocity;
            var flags = m_Controller.Move(velocity * deltaTime);

            if ((flags & CollisionFlags.Above) != 0 && m_VerticalVelocity > 0f)
            {
                m_VerticalVelocity = 0f;
            }

            // Pushes from outside (a beard throw, a drag across the floor) fade out quickly, faster on the ground.
            var drag = m_Controller.isGrounded ? 6f : 0.5f;
            m_ExternalVelocity = Vector3.MoveTowards(m_ExternalVelocity, Vector3.zero, drag * 4f * deltaTime);

            TrackAirTime(jumped, climbing);
        }

        void TrackAirTime(bool jumped, bool climbing)
        {
            var grounded = m_Controller.isGrounded || climbing;
            var y = transform.position.y;

            if (grounded && !climbing)
            {
                m_JumpedOffClimb = false;
            }

            if (m_WasGrounded && !grounded)
            {
                jumped |= m_JumpedOffClimb;
                m_JumpedOffClimb = false;
                m_AirStartY = y;
                m_AirMaxY = y;
                AirYawDegrees = 0f;
                m_JumpedThisAir = jumped;
                if (jumped)
                {
                    Jumped?.Invoke();
                }
            }
            else if (!grounded)
            {
                m_AirMaxY = Mathf.Max(m_AirMaxY, y);
            }
            else if (!m_WasGrounded && m_Controller.isGrounded)
            {
                Landed?.Invoke(Mathf.Max(0f, m_AirMaxY - y));
            }

            m_WasGrounded = grounded;
        }

        /// <summary>Owner only: moves the player instantly (prep room, hoisted onto the ladder).</summary>
        public void TeleportTo(Vector3 position, float yawDegrees)
        {
            if (!IsOwner)
            {
                return;
            }

            // A long jump (into the prep room, back out to the ring) gets a short fade from black so it doesn't
            // feel like a glitch; short hops like the ladder top stay instant.
            if ((position - transform.position).sqrMagnitude > k_TeleportFadeDistance * k_TeleportFadeDistance)
            {
                CircusGame.UI.LoadingScreen.Flash();
            }

            Teleport(position, Quaternion.Euler(0f, yawDegrees, 0f));
            m_ExternalVelocity = Vector3.zero;
            m_WasGrounded = true;
        }

        /// <summary>
        /// Owner only: a sideways shove that fades out like other pushes (a stumble from a bad batch on stage). Unlike
        /// <see cref="Launch"/> it is not a jump, so it never counts as a trick.
        /// </summary>
        public void Push(Vector3 velocity)
        {
            if (!IsOwner)
            {
                return;
            }

            m_ExternalVelocity += new Vector3(velocity.x, 0f, velocity.z);
        }

        /// <summary>Owner only: throws the player (Stefan's beard throw, being dragged).</summary>
        public void Launch(Vector3 velocity)
        {
            if (!IsOwner)
            {
                return;
            }

            m_VerticalVelocity = velocity.y;
            m_ExternalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            m_ClimbBlockedUntil = Time.time + k_ClimbLetGoSeconds;
            m_AirStartY = transform.position.y;
            m_AirMaxY = m_AirStartY;
            AirYawDegrees = 0f;
            m_JumpedThisAir = true;
            m_WasGrounded = false;
            Jumped?.Invoke();
        }

        void Teleport(Vector3 position, Quaternion rotation)
        {
            // A CharacterController overrides transform changes while enabled.
            m_Controller.enabled = false;
            if (IsSpawned && m_NetworkTransform != null && m_NetworkTransform.CanCommitToTransform)
            {
                // Tell the others it's a jump, not a walk: otherwise they see the player glide across the map
                // (into the prep room, up onto the ladder) while their copy interpolates.
                m_NetworkTransform.Teleport(position, rotation, transform.localScale);
            }
            else
            {
                transform.SetPositionAndRotation(position, rotation);
            }

            m_Controller.enabled = true;
            m_VerticalVelocity = 0f;
        }

        void OnSlotChanged(int previous, int current)
        {
            m_Appearance?.SetColor(PlayerAppearance.ColorForSlot(current));
        }

        void ReleaseLocalPlayer()
        {
            if (Local == this)
            {
                Local = null;
            }

            m_Input?.Dispose();
            m_Input = null;
            DetachCamera();
            SetCursorLocked(false);
        }

        /// <summary>Takes over the scene's main camera (the menu camera) and puts it at eye height.</summary>
        void AttachCamera()
        {
            m_Camera = Camera.main;
            m_OwnsCamera = m_Camera == null;

            if (m_OwnsCamera)
            {
                var cameraObject = new GameObject("PlayerCamera") { tag = "MainCamera" };
                m_Camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            else
            {
                var cameraTransform = m_Camera.transform;
                m_CameraHomeParent = cameraTransform.parent;
                m_CameraHomePosition = cameraTransform.position;
                m_CameraHomeRotation = cameraTransform.rotation;
                m_CameraHomeFieldOfView = m_Camera.fieldOfView;
                m_CameraHomeNearClip = m_Camera.nearClipPlane;
            }

            m_Camera.transform.SetParent(m_CameraPivot, false);
            m_Camera.transform.localPosition = Vector3.zero;
            m_Camera.transform.localRotation = Quaternion.identity;
            m_Camera.fieldOfView = m_FieldOfView;
            m_Camera.nearClipPlane = 0.05f;
        }

        void DetachCamera()
        {
            if (m_Camera == null)
            {
                return;
            }

            if (m_OwnsCamera)
            {
                Destroy(m_Camera.gameObject);
            }
            else
            {
                m_Camera.transform.SetParent(m_CameraHomeParent, false);
                m_Camera.transform.SetPositionAndRotation(m_CameraHomePosition, m_CameraHomeRotation);
                m_Camera.fieldOfView = m_CameraHomeFieldOfView;
                m_Camera.nearClipPlane = m_CameraHomeNearClip;
            }

            m_Camera = null;
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
