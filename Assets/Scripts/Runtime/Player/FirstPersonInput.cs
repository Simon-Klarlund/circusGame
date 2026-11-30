using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Player
{
    /// <summary>
    /// Reads movement input. Uses the project-wide actions in <c>Assets/InputSystem_Actions.inputactions</c>
    /// ("Player/Move", "Player/Look", "Player/Jump", "Player/Sprint") so rebinding happens in one place, and falls
    /// back to built-in keyboard, mouse and gamepad bindings if that asset is not set up.
    /// </summary>
    sealed class FirstPersonInput : IDisposable
    {
        readonly InputAction m_Move;
        readonly InputAction m_Look;
        readonly InputAction m_Jump;
        readonly InputAction m_Sprint;
        readonly InputAction m_ToggleCursor;
        readonly bool m_OwnsGameplayActions;

        public FirstPersonInput()
        {
            var asset = InputSystem.actions;
            var move = asset != null ? asset.FindAction("Player/Move") : null;
            var look = asset != null ? asset.FindAction("Player/Look") : null;
            var jump = asset != null ? asset.FindAction("Player/Jump") : null;
            var sprint = asset != null ? asset.FindAction("Player/Sprint") : null;

            if (move != null && look != null && jump != null && sprint != null)
            {
                m_Move = move;
                m_Look = look;
                m_Jump = jump;
                m_Sprint = sprint;
            }
            else
            {
                m_OwnsGameplayActions = true;

                m_Move = new InputAction("Move", InputActionType.Value);
                m_Move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w")
                    .With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a")
                    .With("Right", "<Keyboard>/d");
                m_Move.AddBinding("<Gamepad>/leftStick");

                m_Look = new InputAction("Look", InputActionType.Value);
                m_Look.AddBinding("<Mouse>/delta");
                m_Look.AddBinding("<Gamepad>/rightStick");

                m_Jump = new InputAction("Jump", InputActionType.Button);
                m_Jump.AddBinding("<Keyboard>/space");
                m_Jump.AddBinding("<Gamepad>/buttonSouth");

                m_Sprint = new InputAction("Sprint", InputActionType.Button);
                m_Sprint.AddBinding("<Keyboard>/leftShift");
                m_Sprint.AddBinding("<Gamepad>/leftStickPress");
            }

            m_ToggleCursor = new InputAction("ToggleCursor", InputActionType.Button);
            m_ToggleCursor.AddBinding("<Keyboard>/escape");
            m_ToggleCursor.AddBinding("<Gamepad>/start");
        }

        public void Enable()
        {
            m_Move.Enable();
            m_Look.Enable();
            m_Jump.Enable();
            m_Sprint.Enable();
            m_ToggleCursor.Enable();
        }

        public Vector2 Move => Vector2.ClampMagnitude(m_Move.ReadValue<Vector2>(), 1f);

        public bool JumpPressed => m_Jump.WasPressedThisFrame();

        public bool JumpHeld => m_Jump.IsPressed();

        public bool Sprinting => m_Sprint.IsPressed();

        public bool ToggleCursorPressed => m_ToggleCursor.WasPressedThisFrame();

        /// <summary>
        /// Look input in degrees for this frame. Mouse delta is already per frame; a stick is a rate, so it is
        /// scaled by the frame time.
        /// </summary>
        public Vector2 ReadLookDegrees(float mouseDegreesPerPixel, float stickDegreesPerSecond, float deltaTime)
        {
            var raw = m_Look.ReadValue<Vector2>();
            var fromGamepad = m_Look.activeControl != null && m_Look.activeControl.device is Gamepad;
            return fromGamepad ? raw * (stickDegreesPerSecond * deltaTime) : raw * mouseDegreesPerPixel;
        }

        public void Dispose()
        {
            m_ToggleCursor.Dispose();

            // Project-wide actions are shared and stay enabled; only dispose the ones made here.
            if (m_OwnsGameplayActions)
            {
                m_Move.Dispose();
                m_Look.Dispose();
                m_Jump.Dispose();
                m_Sprint.Dispose();
            }
        }
    }
}
