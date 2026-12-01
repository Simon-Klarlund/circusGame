using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Show
{
    /// <summary>
    /// Input System actions for the show (interact, pose/bow, smoke, judge controls). They are made in code, like the
    /// fallback in FirstPersonInput, so milestone 2 does not depend on edits to the project-wide actions asset.
    /// Move them into <c>Assets/InputSystem_Actions.inputactions</c> when rebinding is needed.
    /// </summary>
    sealed class ShowInput : IDisposable
    {
        readonly InputAction m_Interact;
        readonly InputAction m_Pose;
        readonly InputAction m_Use;
        readonly InputAction m_Throw;
        readonly InputAction m_Drink;
        readonly InputAction m_Clap;
        readonly InputAction m_Boo;
        readonly InputAction m_CardScroll;
        readonly InputAction m_CardUp;
        readonly InputAction m_CardDown;
        readonly InputAction m_StopShow;
        readonly InputAction m_ToggleHypeMeter;
        readonly InputAction[] m_All;

        public ShowInput()
        {
            m_Interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonWest");
            m_Pose = Button("Pose", "<Keyboard>/q", "<Gamepad>/buttonNorth");
            m_Use = Button("UseItem", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            m_Throw = Button("Throw", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            m_Drink = Button("Drink", "<Keyboard>/r", "<Gamepad>/buttonEast");
            m_Clap = Button("Clap", "<Keyboard>/c", "<Gamepad>/dpad/right");
            m_Boo = Button("Boo", "<Keyboard>/b", "<Gamepad>/dpad/left");
            m_CardUp = Button("CardUp", "<Gamepad>/rightShoulder", "<Keyboard>/equals");
            m_CardDown = Button("CardDown", "<Gamepad>/leftShoulder", "<Keyboard>/minus");
            // Backspace as well, for keyboards without F-keys (playtest 2).
            m_StopShow = Button("StopShow", "<Keyboard>/backspace", null);
            m_StopShow.AddBinding("<Keyboard>/f8");
            m_ToggleHypeMeter = Button("ToggleHypeMeter", "<Keyboard>/h", null);

            m_CardScroll = new InputAction("CardScroll", InputActionType.Value);
            m_CardScroll.AddBinding("<Mouse>/scroll/y");

            m_All = new[]
            {
                m_Interact, m_Pose, m_Use, m_Throw, m_Drink, m_Clap, m_Boo, m_CardUp, m_CardDown, m_StopShow,
                m_ToggleHypeMeter, m_CardScroll,
            };
        }

        public void Enable()
        {
            foreach (var action in m_All)
            {
                action.Enable();
            }
        }

        public bool InteractPressed => m_Interact.WasPressedThisFrame();
        public bool InteractHeld => m_Interact.IsPressed();
        public bool PosePressed => m_Pose.WasPressedThisFrame();
        public bool PoseHeld => m_Pose.IsPressed();
        public bool UsePressed => m_Use.WasPressedThisFrame();
        public bool UseHeld => m_Use.IsPressed();
        public bool UseReleased => m_Use.WasReleasedThisFrame();
        public bool ThrowPressed => m_Throw.WasPressedThisFrame();
        public bool DrinkHeld => m_Drink.IsPressed();
        public bool ClapPressed => m_Clap.WasPressedThisFrame();
        public bool BooPressed => m_Boo.WasPressedThisFrame();
        public bool StopShowPressed => m_StopShow.WasPressedThisFrame();
        public bool ToggleHypeMeterPressed => m_ToggleHypeMeter.WasPressedThisFrame();

        /// <summary>+1, −1 or 0 steps for the judge's score card this frame.</summary>
        public int CardSteps
        {
            get
            {
                var steps = 0;
                var scroll = m_CardScroll.ReadValue<float>();
                if (scroll > 0.01f) steps++;
                if (scroll < -0.01f) steps--;
                if (m_CardUp.WasPressedThisFrame()) steps++;
                if (m_CardDown.WasPressedThisFrame()) steps--;
                return Mathf.Clamp(steps, -1, 1);
            }
        }

        public void Dispose()
        {
            foreach (var action in m_All)
            {
                action.Dispose();
            }
        }

        static InputAction Button(string name, string keyboardOrMouse, string gamepad)
        {
            var action = new InputAction(name, InputActionType.Button);
            if (!string.IsNullOrEmpty(keyboardOrMouse))
            {
                action.AddBinding(keyboardOrMouse);
            }

            if (!string.IsNullOrEmpty(gamepad))
            {
                action.AddBinding(gamepad);
            }

            return action;
        }
    }
}
