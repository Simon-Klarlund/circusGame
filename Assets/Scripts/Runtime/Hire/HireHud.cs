using CircusGame.Economy;
using CircusGame.Player;
using CircusGame.Police;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Hire
{
    /// <summary>
    /// The local side of the hire scene (LOT-1, LOT-3): the objective line, Stefan's sign text and speech line, and the
    /// "E: Hire her" prompt. A tap of E near her sends the hire request (the host checks). After that, the landlord's rent
    /// objective, his line and the "E: Pay the rent" prompt (LOT-4). Local only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HireHud : MonoBehaviour
    {

        InputAction m_Interact;
        bool m_OwnsInteract;
        GUIStyle m_LineStyle;
        HireNetwork m_Network;
        bool m_CanHire;
        bool m_CanPay;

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
            Unhook();
            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }
        }

        void Unhook()
        {
            if (m_Network != null)
            {
                m_Network.PhaseChanged -= OnPhaseChanged;
                m_Network.RentPaid -= OnRentPaid;
                m_Network = null;
            }
        }

        void OnPhaseChanged(HirePhase phase)
        {
            if (phase == HirePhase.Handout)
            {
                MissionHud.Complete(HireTexts.Hired);
            }
        }

        void OnRentPaid()
        {
            MissionHud.Complete(HireTexts.RentPaid);
        }

        void Update()
        {
            var network = HireNetwork.Current;
            if (network != m_Network)
            {
                Unhook();
                m_Network = network;
                if (m_Network != null)
                {
                    m_Network.PhaseChanged += OnPhaseChanged;
                    m_Network.RentPaid += OnRentPaid;
                }
            }

            var local = FirstPersonPlayer.Local;
            var free = network != null && local != null && !local.MovementLocked && Cursor.lockState == CursorLockMode.Locked
                && !PoliceJail.IsJailed(local.OwnerClientId);
            m_CanHire = free && network.LocalPlayerCanHire();
            m_CanPay = free && network.LocalPlayerCanPayRent();
            if (m_CanHire && m_Interact.WasPressedThisFrame())
            {
                network.RequestHire();
            }
            else if (m_CanPay && m_Interact.WasPressedThisFrame())
            {
                if (CanAffordRent())
                {
                    network.RequestPayRent();
                }
                else
                {
                    UiTheme.PlayError();
                }
            }
        }

        void OnGUI()
        {
            var network = HireNetwork.Current;
            if (network == null || !network.IsOnline)
            {
                return;
            }

            var hire = network.Hire;
            var rentDue = network.Rent.CanPay(hire);
            if (!hire.IsActive && !rentDue)
            {
                return;
            }

            // The drive and cutscene have their own objective.
            var trip = CircusGame.Travel.RoadTripNetwork.Current;
            if (trip != null && trip.Trip != null && trip.Trip.IsRunning)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_LineStyle ??= new GUIStyle(UiTheme.Body) { alignment = TextAnchor.MiddleCenter, wordWrap = true };

            var objective = hire.Phase == HirePhase.Done && rentDue ? HireTexts.RentObjective : HireTexts.Objective(hire.Phase);
            MissionHud.Objective("hire", objective);

            // #493: every step of the scene points at where to go.
            if (hire.Phase == HirePhase.Pending)
            {
                MissionHud.Waypoint("hire", HireSpots.ParkZone);
            }
            else if (hire.Phase == HirePhase.Walking || hire.Phase == HirePhase.Waiting)
            {
                MissionHud.Waypoint("hire", HireSpots.Waiting);
            }
            else if (rentDue && hire.Phase == HirePhase.Done)
            {
                MissionHud.Waypoint("hire", HireSpots.Landlord);
            }

            DrawStefan(network);
            if (rentDue)
            {
                DrawLine(HireSpots.Landlord + Vector3.up * 3.6f, HireTexts.LandlordLine);
            }

            if (m_CanHire)
            {
                InteractPrompt.Draw(HireTexts.HirePrompt, HireTexts.HireTitle, -1f, 10);
            }
            else if (m_CanPay)
            {
                InteractPrompt.Draw(CanAffordRent() ? HireTexts.PayPrompt : HireTexts.RentShort, HireTexts.LandlordTitle, -1f, 10);
            }
        }

        /// <summary>False when the synced wallet holds less clean money than the rent (#490); an unknown balance counts as enough.</summary>
        static bool CanAffordRent()
        {
            var wallet = SharedWalletNetwork.Current;
            return wallet == null || !wallet.HasBalance || wallet.Balance.Clean >= HireTuning.RentLei;
        }

        void DrawLine(Vector3 world, string line)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var toPoint = world - camera.transform.position;
            if (toPoint.magnitude > 9f || Vector3.Dot(camera.transform.forward, toPoint) <= 0f)
            {
                return;
            }

            var screen = camera.WorldToScreenPoint(world);
            var x = screen.x / UiTheme.ScaleFactor;
            // Up close the head is above the screen: keep the bubble below the objective line and on screen (#493).
            var y = Mathf.Clamp((Screen.height - screen.y) / UiTheme.ScaleFactor, 100f, UiTheme.Height - 170f);
            var left = Mathf.Clamp(x - 180f, 10f, UiTheme.Width - 370f);
            UiTheme.Backed(new Rect(left, MissionHud.BelowBanner(y - 4f, 54f), 360f, 54f), line, m_LineStyle);
        }

        void DrawStefan(HireNetwork network)
        {
            var camera = Camera.main;
            if (camera == null || !network.TryGetStefanSpot(out var spot, out _) || !network.Hire.StefanVisible)
            {
                return;
            }

            var world = spot + Vector3.up * 2.5f;
            var toPoint = world - camera.transform.position;
            if (toPoint.magnitude > 18f || Vector3.Dot(camera.transform.forward, toPoint) <= 0f)
            {
                return;
            }

            // The sign in her hand already says what she wants, so no HUD copy of it (#365).
            var line = HireTexts.StefanLine(network.Hire.Phase);
            if (!string.IsNullOrEmpty(line))
            {
                DrawLine(world, line);
            }
        }
    }
}
