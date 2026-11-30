using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Truck controls from the project-wide actions in <c>Assets/InputSystem_Actions.inputactions</c>:
    /// "Player/Move" steers and drives, "Player/Jump" is the handbrake and "Player/Interact" (E) gets in and out.
    /// Falls back to built-in bindings if that asset is not set up, like the player's own input.
    /// </summary>
    sealed class TruckInput : IDisposable
    {
        readonly InputAction m_Move;
        readonly InputAction m_Handbrake;
        readonly InputAction m_Interact;
        readonly bool m_OwnsActions;

        public TruckInput()
        {
            var asset = InputSystem.actions;
            var move = asset != null ? asset.FindAction("Player/Move") : null;
            var handbrake = asset != null ? asset.FindAction("Player/Jump") : null;
            var interact = asset != null ? asset.FindAction("Player/Interact") : null;

            if (move != null && handbrake != null && interact != null)
            {
                m_Move = move;
                m_Handbrake = handbrake;
                m_Interact = interact;
                return;
            }

            m_OwnsActions = true;

            m_Move = new InputAction("Drive", InputActionType.Value);
            m_Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            m_Move.AddBinding("<Gamepad>/leftStick");

            m_Handbrake = new InputAction("Handbrake", InputActionType.Button);
            m_Handbrake.AddBinding("<Keyboard>/space");
            m_Handbrake.AddBinding("<Gamepad>/buttonSouth");

            m_Interact = new InputAction("Interact", InputActionType.Button);
            m_Interact.AddBinding("<Keyboard>/e");
            m_Interact.AddBinding("<Gamepad>/buttonNorth");
        }

        public void Enable()
        {
            m_Move.Enable();
            m_Handbrake.Enable();
            m_Interact.Enable();
        }

        /// <summary>x steers (-1 left, 1 right), y is the throttle (-1 reverse, 1 forward).</summary>
        public Vector2 Drive => Vector2.ClampMagnitude(m_Move.ReadValue<Vector2>(), 1f);

        public bool Handbrake => m_Handbrake.IsPressed();

        /// <summary>
        /// True on the frame the interact action fires. The project action uses a Hold interaction, so that is after
        /// E has been held briefly, which also stops a stray tap from throwing you out of the truck.
        /// </summary>
        public bool InteractPerformed => m_Interact.WasPerformedThisFrame();

        /// <summary>True on the frame E goes down, before any hold. Used for quick actions like the hidden crate.</summary>
        public bool InteractPressed => m_Interact.WasPressedThisFrame();

        public void Dispose()
        {
            // Project-wide actions are shared and stay enabled; only dispose the ones made here.
            if (m_OwnsActions)
            {
                m_Move.Dispose();
                m_Handbrake.Dispose();
                m_Interact.Dispose();
            }
        }
    }
}
