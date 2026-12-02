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
        bool m_StealSent;
        float m_PressPhase;

        /// <summary>The shout the barker has picked (0 to 2).</summary>
        public int ShoutIndex { get; private set; }

        /// <summary>True while the local player works the barker's or the helper's place, so the HUD draws the timing bar.</summary>
        public bool ShowShoutBar { get; private set; }

        /// <summary>Lei of change the ticket seller has counted out for the front customer (SH-2d).</summary>
        public int ChangeGiven { get; private set; }

        /// <summary>True while the local seller has a customer waiting, so the HUD draws the change card.</summary>
        public bool ShowChange { get; private set; }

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
            ShowShoutBar = false;
            ShowChange = false;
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
                HandleQueue(network, local.transform.position, own);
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

        /// <summary>Hold E behind a person in the ticket line to lift their wallet (SH-3). Not while working a job.</summary>
        void HandleQueue(PreShowNetwork network, Vector3 position, PreShowRole own)
        {
            var slot = own == PreShowRole.None ? PreShowSpots.QueueSlotAt(position, network.Crowd.Queue, network.Crowd.Tuning) : -1;
            if (slot < 0)
            {
                m_HeldFor = 0f;
                m_StealSent = false;
                return;
            }

            Prompt = CircusGame.Pickpocket.PickpocketTexts.Prompt;
            if (!m_Interact.IsPressed())
            {
                m_HeldFor = 0f;
                m_StealSent = false;
                return;
            }

            m_HeldFor += Time.unscaledDeltaTime;
            LeaveProgress = Mathf.Clamp01(m_HeldFor / CircusGame.Pickpocket.PickpocketTuning.HoldSeconds);
            if (m_HeldFor >= CircusGame.Pickpocket.PickpocketTuning.HoldSeconds && !m_StealSent)
            {
                // One try per press: E has to come up again before the next one.
                m_StealSent = true;
                network.RequestSteal(slot);
            }
        }

        void HandleOwnStation(PreShowNetwork network)
        {
            var role = network.Roles.RoleOf(network.LocalClientId);
            var timed = role == PreShowRole.Barker || role == PreShowRole.Helper;
            var keys = Keyboard.current;
            var step = keys == null ? 0 : (keys.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (keys.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            if (timed)
            {
                ShowShoutBar = true;
                ShoutIndex = (ShoutIndex + step + BarkerShout.ShoutCount) % BarkerShout.ShoutCount;

                // The phase counts at the moment E goes down, not when it comes back up.
                if (m_Interact.WasPressedThisFrame())
                {
                    m_PressPhase = BarkerShout.Phase(network.BeatClock);
                }
            }
            else if (role == PreShowRole.TicketSeller)
            {
                var note = network.Crowd.FrontNote;
                ShowChange = note > 0;
                ChangeGiven = Mathf.Clamp(ChangeGiven + step, 0, ChangeMaking.Due(note, network.Crowd.Tuning));
            }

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
                switch (role)
                {
                    case PreShowRole.Barker:
                        network.RequestShout(ShoutIndex, m_PressPhase);
                        break;
                    case PreShowRole.Helper:
                        network.RequestCare(ShoutIndex, m_PressPhase);
                        break;
                    case PreShowRole.TicketSeller:
                        network.RequestChange(ChangeGiven);
                        ChangeGiven = 0;
                        break;
                    default:
                        network.RequestWork();
                        break;
                }
            }

            m_HeldFor = 0f;
            m_LeaveSent = false;
        }
    }
}
