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
        InputAction[] m_SlotKeys;
        InputAction m_Scroll;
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

            // Hotbar slots (BAG-1): 1 to 6 pick a slot, the scroll wheel and the gamepad shoulders step through them.
            m_SlotKeys = new InputAction[PlayerBag.SlotCount];
            for (var i = 0; i < PlayerBag.SlotCount; i++)
            {
                m_SlotKeys[i] = new InputAction($"BagSlot{i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");
                m_SlotKeys[i].Enable();
            }

            m_Scroll = new InputAction("BagScroll", InputActionType.Value, "<Mouse>/scroll/y");
            m_Scroll.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftShoulder").With("Positive", "<Gamepad>/rightShoulder");
            m_Scroll.Enable();
        }

        void OnDestroy()
        {
            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }

            m_Drop?.Dispose();
            m_Drop = null;
            if (m_SlotKeys != null)
            {
                foreach (var key in m_SlotKeys)
                {
                    key.Dispose();
                }

                m_SlotKeys = null;
            }

            m_Scroll?.Dispose();
            m_Scroll = null;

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
            HandleSlotSelection();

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

            // If the hand can't do anything here, another slot may (pick up into a free slot, sell the pack in slot 4).
            var action = factory.PlanAnySlot(network.LocalClientId, LookedAt, out var slot);
            if (action == FactoryAction.None)
            {
                return;
            }

            var bag = factory.BagOf(network.LocalClientId);
            var sendSlot = bag != null && slot != bag.Selected ? slot : -1;

            // Rolling is a minigame on this machine; only its result goes to the host.
            if (action == FactoryAction.StartRolling && minigame != null)
            {
                if (sendSlot >= 0)
                {
                    factory.SelectSlot(network.LocalClientId, sendSlot);
                }

                minigame.Begin(factory.RollingBlend.Quality);
            }

            // The host notes a rolling start, so it accepts exactly one roll from this start (QA #5).
            network.RequestInteract(LookedAt, sendSlot);
        }

        void HandleSlotSelection()
        {
            var network = BackRoomNetwork.Current;
            if (network == null || network.Factory == null || FirstPersonPlayer.Local == null
                || Cursor.lockState != CursorLockMode.Locked || CircusGame.UI.UiMenus.OwnsCursor || CircusGame.Stage.StageBuilderTool.AnyActive)
            {
                return;
            }

            var bag = network.Factory.BagOf(network.LocalClientId);
            var selected = bag != null ? bag.Selected : 0;
            for (var i = 0; i < m_SlotKeys.Length; i++)
            {
                if (m_SlotKeys[i].WasPressedThisFrame() && i != selected)
                {
                    network.RequestSelectSlot(i);
                    return;
                }
            }

            // Judges pick their score with the wheel during a show.
            var show = CircusGame.Show.ShowDirector.Instance;
            if (show != null && show.InShow)
            {
                return;
            }

            // The wheel turns a decor piece while one is being placed (#502).
            if (CircusGame.Decor.DecorBuilder.IsPlacing)
            {
                return;
            }

            var scroll = m_Scroll.ReadValue<float>();
            var step = scroll > 0.01f ? -1 : scroll < -0.01f ? 1 : 0;
            if (step != 0 && m_Scroll.WasPerformedThisFrame())
            {
                network.RequestSelectSlot((selected + step + PlayerBag.SlotCount) % PlayerBag.SlotCount);
            }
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
