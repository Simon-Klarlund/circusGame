using CircusGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Night
{
    /// <summary>
    /// Lets the local player use the back room's stations: looks for a <see cref="FactoryTargetMarker"/> straight ahead
    /// and sends a request to the host when the interact key ("Player/Interact", E or the gamepad's north button) is
    /// pressed. Also works out the prompt the HUD shows. Only reads input; every change happens on the host.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FactoryInteractor : MonoBehaviour
    {
        const float k_Reach = 2.6f;

        InputAction m_Interact;
        InputAction m_Drop;
        bool m_OwnsInteract;

        /// <summary>The interactor in the running scene, for the HUD.</summary>
        public static FactoryInteractor Current { get; private set; }

        /// <summary>The station the local player looks at, or <see cref="FactoryTarget.None"/>.</summary>
        public FactoryTarget LookedAt { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;

            var asset = InputSystem.actions;
            m_Interact = asset != null ? asset.FindAction("Player/Interact") : null;
            if (m_Interact == null)
            {
                m_OwnsInteract = true;
                m_Interact = new InputAction("Interact", InputActionType.Button);
                m_Interact.AddBinding("<Keyboard>/e");
                m_Interact.AddBinding("<Gamepad>/buttonNorth");
            }

            m_Interact.Enable();

            // Created in code like the wardrobe key, so the shared .inputactions asset stays untouched.
            m_Drop = new InputAction("DropHeld", InputActionType.Button);
            m_Drop.AddBinding("<Keyboard>/g");
            m_Drop.AddBinding("<Gamepad>/dpad/down");
            m_Drop.Enable();
        }

        void OnDestroy()
        {
            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }

            m_Drop?.Dispose();
            m_Drop = null;

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            var minigame = RollingMinigame.Current;
            if (minigame != null && (minigame.IsActive || minigame.EndedThisFrame))
            {
                LookedAt = FactoryTarget.None;
                return;
            }

            LookedAt = FindTarget();

            if (m_Drop.WasPressedThisFrame() && FirstPersonPlayer.Local != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var dropNetwork = BackRoomNetwork.Current;
                if (dropNetwork != null && dropNetwork.Factory != null &&
                    !dropNetwork.Factory.GetHeld(dropNetwork.LocalClientId).IsEmpty)
                {
                    dropNetwork.RequestInteract(FactoryTarget.Hands);
                }
            }

            if (LookedAt == FactoryTarget.None || !m_Interact.WasPressedThisFrame())
            {
                return;
            }

            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null)
            {
                return;
            }

            // Rolling is a minigame on this machine; only its result goes to the host.
            if (factory.Plan(network.LocalClientId, LookedAt) == FactoryAction.StartRolling)
            {
                if (minigame != null)
                {
                    minigame.Begin(factory.RollingBlend.Quality);
                }

                // The host notes the start, so it accepts exactly one roll from this start (QA #5).
                network.RequestInteract(LookedAt);
                return;
            }

            network.RequestInteract(LookedAt);
        }

        static FactoryTarget FindTarget()
        {
            if (FirstPersonPlayer.Local == null || Cursor.lockState != CursorLockMode.Locked)
            {
                return FactoryTarget.None;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                return FactoryTarget.None;
            }

            var view = camera.transform;
            if (!Physics.Raycast(view.position, view.forward, out var hit, k_Reach, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                return FactoryTarget.None;
            }

            var marker = hit.collider.GetComponentInParent<FactoryTargetMarker>();
            return marker != null ? marker.Target : FactoryTarget.None;
        }
    }
}
