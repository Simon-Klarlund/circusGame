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
        InputAction m_Swing;
        bool m_OwnsInteract;
        bool m_Working;

        /// <summary>The prompt to draw, or null.</summary>
        public string Prompt { get; private set; }

        /// <summary>Raised on a click at the tent; true when it looked on the beat locally. Only for instant feel: the host decides what counts (#260).</summary>
        public event System.Action<bool> Swung;

        /// <summary>True while the prompt is the tent raise, so the HUD draws the progress bar.</summary>
        public bool PromptIsRaise { get; private set; }

        /// <summary>True while the prompt is spreading the folded tent out (#451), so the HUD draws its progress bar.</summary>
        public bool PromptIsSpread { get; private set; }

        /// <summary>True while the local player stands at an open corner peg (#451); <see cref="PegCorner"/> says which.</summary>
        public bool PromptIsPeg { get; private set; }

        public int PegCorner { get; private set; }

        /// <summary>True when the beat ring should show: raising the tent or hammering a corner peg.</summary>
        public bool ShowsBeat => PromptIsRaise || PromptIsPeg;

        /// <summary>True while the local player holds E to raise or spread the tent.</summary>
        public bool IsWorking => m_Working;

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
            m_Swing = asset != null ? asset.FindAction("Player/Attack") : null;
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
            PromptIsSpread = false;
            PromptIsPeg = false;

            var network = LotSetupNetwork.Current;
            var local = FirstPersonPlayer.Local;
            var setup = network != null ? network.Setup : null;
            if (TryHangPoster(network, local))
            {
                return;
            }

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
                var home = LotSetup.PlaceFor(item);
                if (LotSpots.IsAt(home, position, tuning))
                {
                    Act(item == LotItem.Tent ? LotSetupTexts.PlaceTentPrompt : LotSetupTexts.UnpackPrompt(item), pressed,
                        () => network.RequestPutDown(home));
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

            var step = setup.Step;
            if (step == LotStep.SpreadTent && LotSpots.IsNearTentSpot(position, tuning))
            {
                Prompt = LotSetupTexts.SpreadPrompt;
                PromptIsSpread = true;
                HoldToWork(network);
                return;
            }

            if (step == LotStep.DrivePegs)
            {
                StopWorking(network);
                var corner = LotSpots.NearestOpenPeg(position, setup);
                if (corner >= 0)
                {
                    PegCorner = corner;
                    PromptIsPeg = true;
                    Prompt = LotSetupTexts.PegPrompt(setup.PegHits(corner), tuning.PegHitsNeeded);
                    SwingHammer(network);
                    return;
                }
            }

            if (step == LotStep.RaiseTent && LotSpots.IsNearTentSpot(position, tuning))
            {
                Prompt = LotSetupTexts.RaisePrompt;
                PromptIsRaise = true;
                HoldToWork(network);
                SwingHammer(network);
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
                else if (!setup.TentUp)
                {
                    Prompt = LotSetupTexts.GearNeedsTent;
                }
            }
        }

        void HoldToWork(LotSetupNetwork network)
        {
            var held = m_Interact.IsPressed();
            if (held != m_Working)
            {
                m_Working = held;
                network.RequestWork(held);
            }
        }

        void SwingHammer(LotSetupNetwork network)
        {
            if (m_Swing != null && m_Swing.WasPressedThisFrame())
            {
                var phase = PegHammering.BeatPhase(network.BeatClock);
                network.RequestHammer(phase);
                Swung?.Invoke(PegHammering.OnBeat(phase));
            }
        }

        /// <summary>The poster prompt at a free poster spot (LOT-8); works before and after the lot is set up.</summary>
        bool TryHangPoster(LotSetupNetwork network, FirstPersonPlayer local)
        {
            if (network == null || network.Posters.Left <= 0 || local == null || local.IsSeated || local.MovementLocked
                || Cursor.lockState != CursorLockMode.Locked || PoliceJail.IsJailed(local.OwnerClientId))
            {
                return false;
            }

            var tuning = network.Setup.Tuning;
            for (var spot = 0; spot < TownPosters.SpotCount; spot++)
            {
                if (network.Posters.CanHang(spot) && LotSpots.IsNearPosterSpot(local.transform.position, spot, tuning))
                {
                    var chosen = spot;
                    Act(LotSetupTexts.HangPosterPrompt, m_Interact.WasPressedThisFrame(), () => network.RequestHangPoster(chosen));
                    return true;
                }
            }

            return false;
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
