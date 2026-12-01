using CircusGame.Player;
using CircusGame.Police;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Lot
{
    /// <summary>
    /// The local player's side of setting up the lot (CH-6): works out the small prompt ("E: Take the tent",
    /// "Hold E: Raise the tent") from where the player stands, and sends a request to the host on a tap of E, or the
    /// raise on/off while E is held at the tent spot. Only reads input; every change happens on the host.
    /// A tap is used at the truck bed because holding E there climbs aboard.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LotSetupInteractor : MonoBehaviour
    {
        InputAction m_Interact;
        bool m_OwnsInteract;
        bool m_Working;

        /// <summary>The prompt to draw, or null.</summary>
        public string Prompt { get; private set; }

        /// <summary>True while the prompt is the tent raise, so the HUD draws the progress bar.</summary>
        public bool PromptIsRaise { get; private set; }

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
            PromptIsRaise = false;

            var network = LotSetupNetwork.Current;
            var local = FirstPersonPlayer.Local;
            var setup = network != null ? network.Setup : null;
            var canAct = setup != null && setup.IsActive && CircusGame.Hire.HireNetwork.LotOpen && local != null && !local.IsSeated && !local.MovementLocked
                && Cursor.lockState == CursorLockMode.Locked && !PoliceJail.IsJailed(local.OwnerClientId);
            if (!canAct)
            {
                StopWorking(network);
                return;
            }

            var position = local.transform.position;
            var tuning = setup.Tuning;
            var pressed = m_Interact.WasPressedThisFrame();
            var carried = setup.CarriedBy(network.LocalClientId);

            if (carried.HasValue)
            {
                StopWorking(network);
                var item = carried.Value;
                if (item == LotItem.Tent && LotSpots.IsNearTentSpot(position, tuning))
                {
                    Act(LotSetupTexts.PlaceTentPrompt, pressed, () => network.RequestPutDown(LotPlace.TentSpot));
                }
                else if (item != LotItem.Tent && LotSpots.IsInPrepRoom(position))
                {
                    Act(LotSetupTexts.UnpackPrompt(item), pressed, () => network.RequestPutDown(LotPlace.PrepRoom));
                }
                else if (LotSpots.IsNearTruckBed(position, tuning))
                {
                    Act(LotSetupTexts.PutBackPrompt(item), pressed, () => network.RequestPutDown(LotPlace.TruckBed));
                }
                else
                {
                    Prompt = LotSetupTexts.CarryHint(item);
                }

                return;
            }

            if (setup.Step == LotStep.RaiseTent && LotSpots.IsNearTentSpot(position, tuning))
            {
                Prompt = LotSetupTexts.RaisePrompt;
                PromptIsRaise = true;
                var held = m_Interact.IsPressed();
                if (held != m_Working)
                {
                    m_Working = held;
                    network.RequestWork(held);
                }

                return;
            }

            StopWorking(network);

            if (LotSpots.IsNearTruckBed(position, tuning))
            {
                var next = setup.NextOnTruck();
                if (next.HasValue)
                {
                    var item = next.Value;
                    Act(LotSetupTexts.TakePrompt(item), pressed, () => network.RequestPickUp(item));
                }
                else if (setup.Step == LotStep.RaiseTent)
                {
                    Prompt = LotSetupTexts.GearNeedsTent;
                }
            }
        }

        void Act(string prompt, bool pressed, System.Action action)
        {
            Prompt = prompt;
            if (pressed)
            {
                action();
            }
        }

        void StopWorking(LotSetupNetwork network)
        {
            if (!m_Working)
            {
                return;
            }

            m_Working = false;
            network?.RequestWork(false);
        }
    }
}
