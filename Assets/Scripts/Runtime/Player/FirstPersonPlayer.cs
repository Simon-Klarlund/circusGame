using System.Collections.Generic;
using CircusGame.Networking;
using Unity.Netcode;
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

        static readonly List<FirstPersonPlayer> s_Players = new List<FirstPersonPlayer>();

        [Header("Krop")]
        [SerializeField] float m_Height = 1.8f;
        [SerializeField] float m_Radius = 0.35f;
        [SerializeField] float m_EyeHeight = 1.6f;
        [SerializeField] Material m_BodyMaterial;

        [Header("Bevægelse")]
        [SerializeField] float m_WalkSpeed = 4f;
        [SerializeField] float m_SprintSpeed = 6.5f;
        [SerializeField] float m_JumpHeight = 1.1f;
        [SerializeField] float m_Gravity = -20f;

        [Header("Kamera")]
        [SerializeField] float m_MouseDegreesPerPixel = 0.1f;
        [SerializeField] float m_StickDegreesPerSecond = 180f;
        [SerializeField] float m_PitchLimit = 85f;
        [SerializeField] float m_FieldOfView = 75f;

        readonly NetworkVariable<int> m_Slot = new NetworkVariable<int>(-1);

        CharacterController m_Controller;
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

        Transform m_Seat;
        bool m_Seated;
        float m_SeatYaw;

        /// <summary>All spawned players on this machine, local and remote.</summary>
        public static IReadOnlyList<FirstPersonPlayer> Players => s_Players;

        /// <summary>The player controlled on this machine, or null when not in a game.</summary>
        public static FirstPersonPlayer Local { get; private set; }

        /// <summary>0-based player slot assigned by the host. -1 until it has arrived.</summary>
        public int Slot => m_Slot.Value;

        public string DisplayName => Slot >= 0 ? $"Spiller {Slot + 1}" : "Spiller";

        /// <summary>True while pinned to a seat, for example in the truck. Walking and jumping are off.</summary>
        public bool IsSeated => m_Seated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Players.Clear();
            Local = null;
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

            if (m_Input.ToggleCursorPressed)
            {
                SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Look(m_Input.ReadLookDegrees(m_MouseDegreesPerPixel, m_StickDegreesPerSecond, deltaTime));
            }

            if (IsSeated)
            {
                return;
            }

            Move(deltaTime);

            if (transform.position.y < k_FallLimitY)
            {
                Teleport(m_SpawnPosition, m_SpawnRotation);
            }
        }

        void LateUpdate()
        {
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
            if (IsSeated)
            {
                m_SeatYaw = Mathf.Repeat(m_SeatYaw + degrees.x + 180f, 360f) - 180f;
            }
            else
            {
                transform.Rotate(0f, degrees.x, 0f, Space.Self);
            }

            m_Pitch = Mathf.Clamp(m_Pitch - degrees.y, -m_PitchLimit, m_PitchLimit);
            m_CameraPivot.localRotation = Quaternion.Euler(m_Pitch, 0f, 0f);
        }

        void Move(float deltaTime)
        {
            var input = m_Input.Move;
            var direction = transform.right * input.x + transform.forward * input.y;
            var speed = m_Input.Sprinting ? m_SprintSpeed : m_WalkSpeed;

            if (m_Controller.isGrounded)
            {
                // Keep a small downward push so isGrounded stays true on slopes and steps.
                if (m_VerticalVelocity < 0f)
                {
                    m_VerticalVelocity = -2f;
                }

                if (m_Input.JumpPressed)
                {
                    m_VerticalVelocity = Mathf.Sqrt(2f * m_JumpHeight * -m_Gravity);
                }
            }

            m_VerticalVelocity += m_Gravity * deltaTime;

            var velocity = direction * speed + Vector3.up * m_VerticalVelocity;
            var flags = m_Controller.Move(velocity * deltaTime);

            if ((flags & CollisionFlags.Above) != 0 && m_VerticalVelocity > 0f)
            {
                m_VerticalVelocity = 0f;
            }
        }

        void Teleport(Vector3 position, Quaternion rotation)
        {
            // A CharacterController overrides transform changes while enabled.
            m_Controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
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
