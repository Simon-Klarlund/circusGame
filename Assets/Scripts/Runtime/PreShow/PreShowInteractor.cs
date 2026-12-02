using CircusGame.Player;
using CircusGame.Police;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.PreShow
{
    /// <summary>
    /// The local player's side of the jobs before the show (SH-2): a tap of E at a free job's place takes it, a tap at
    /// your own place does the job's task once, and holding E there puts the job down. Only reads input; the host decides.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PreShowInteractor : MonoBehaviour
    {
        const float k_LeaveHoldSeconds = 0.7f;

        InputAction m_Interact;
        bool m_OwnsInteract;
        float m_HeldFor;
        bool m_LeaveSent;

        /// <summary>The prompt to draw, or null.</summary>
        public string Prompt { get; private set; }

        /// <summary>0 to 1 while E is held to leave a job, otherwise below 0.</summary>
        public float LeaveProgress { get; private set; } = -1f;

        void Awake()
        {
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
        }

        void OnDestroy()
        {
            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }
        }

        void Update()
        {
            Prompt = null;
            LeaveProgress = -1f;
            var network = PreShowNetwork.Current;
            var local = FirstPersonPlayer.Local;
            if (network == null || !network.IsOnline || !network.IsActive || local == null || local.IsSeated || local.MovementLocked
                || Cursor.lockState != CursorLockMode.Locked || PoliceJail.IsJailed(local.OwnerClientId))
            {
                m_HeldFor = 0f;
                return;
            }

            var reach = network.Crowd.Tuning.StationReach;
            var here = PreShowSpots.At(local.transform.position, reach);
            var own = network.Roles.RoleOf(network.LocalClientId);
            if (here == PreShowRole.None)
            {
                m_HeldFor = 0f;
                return;
            }

            if (own == here)
            {
                Prompt = PreShowTexts.WorkPrompt(here);
                HandleOwnStation(network);
                return;
            }

            m_HeldFor = 0f;
            if (network.Roles.IsTaken(here))
            {
                Prompt = PreShowTexts.TakenPrompt(here);
            }
            else if (own != PreShowRole.None)
            {
                Prompt = PreShowTexts.LeavePrompt(own).Replace("E: ", "Leave your job first: ");
            }
            else
            {
                Prompt = PreShowTexts.TakePrompt(here);
                if (m_Interact.WasPressedThisFrame())
                {
                    network.RequestTake(here);
                }
            }
        }

        void HandleOwnStation(PreShowNetwork network)
        {
            if (m_Interact.IsPressed())
            {
                m_HeldFor += Time.unscaledDeltaTime;
                if (m_HeldFor > 0.2f)
                {
                    LeaveProgress = Mathf.Clamp01(m_HeldFor / k_LeaveHoldSeconds);
                }

                if (m_HeldFor >= k_LeaveHoldSeconds && !m_LeaveSent)
                {
                    m_LeaveSent = true;
                    network.RequestLeave();
                }

                return;
            }

            // A short press does the task when E comes back up, so a hold never also counts as a tap.
            if (m_Interact.WasReleasedThisFrame() && m_HeldFor > 0f && m_HeldFor < 0.3f && !m_LeaveSent)
            {
                network.RequestWork();
            }

            m_HeldFor = 0f;
            m_LeaveSent = false;
        }
    }
}
