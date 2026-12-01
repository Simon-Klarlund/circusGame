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
        const float k_BannerSeconds = 3.5f;

        InputAction m_Interact;
        bool m_OwnsInteract;
        GUIStyle m_ObjectiveStyle;
        GUIStyle m_SignStyle;
        GUIStyle m_LineStyle;
        HireNetwork m_Network;
        string m_Banner;
        float m_BannerUntil;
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
                m_Banner = HireTexts.Hired;
                m_BannerUntil = Time.unscaledTime + k_BannerSeconds;
            }
        }

        void OnRentPaid()
        {
            m_Banner = HireTexts.RentPaid;
            m_BannerUntil = Time.unscaledTime + k_BannerSeconds;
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
                network.RequestPayRent();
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
            var showBanner = !string.IsNullOrEmpty(m_Banner) && Time.unscaledTime < m_BannerUntil;
            var rentDue = network.Rent.CanPay(hire);
            if (!hire.IsActive && !rentDue && !showBanner)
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
            m_ObjectiveStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            m_SignStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            m_LineStyle ??= new GUIStyle(UiTheme.Body) { alignment = TextAnchor.MiddleCenter, wordWrap = true };

            if (showBanner)
            {
                UiTheme.Shadowed(new Rect(0f, UiTheme.Height * 0.28f, UiTheme.Width, 40f), m_Banner, UiTheme.Title);
            }

            var objective = hire.Phase == HirePhase.Done && rentDue ? HireTexts.RentObjective : HireTexts.Objective(hire.Phase);
            if (!string.IsNullOrEmpty(objective))
            {
                UiTheme.Shadowed(new Rect(0f, 46f, UiTheme.Width, 30f), objective, m_ObjectiveStyle);
            }

            DrawStefan(network);
            if (rentDue)
            {
                DrawLine(HireSpots.Landlord + Vector3.up * 3.6f, HireTexts.LandlordLine);
            }

            if (m_CanHire)
            {
                InteractPrompt.Draw(HireTexts.HirePrompt, HireTexts.HireTitle);
            }
            else if (m_CanPay)
            {
                InteractPrompt.Draw(HireTexts.PayPrompt, HireTexts.LandlordTitle);
            }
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
            var y = (Screen.height - screen.y) / UiTheme.ScaleFactor;
            UiTheme.Shadowed(new Rect(x - 180f, y - 4f, 360f, 54f), line, m_LineStyle, 1f);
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

            var screen = camera.WorldToScreenPoint(world);
            var x = screen.x / UiTheme.ScaleFactor;
            var y = (Screen.height - screen.y) / UiTheme.ScaleFactor;
            var phase = network.Hire.Phase;
            if (!network.Hire.IsHired)
            {
                UiTheme.Shadowed(new Rect(x - 160f, y - 28f, 320f, 24f), HireTexts.SignText, m_SignStyle, 1f);
            }

            var line = HireTexts.StefanLine(phase);
            if (!string.IsNullOrEmpty(line) && toPoint.magnitude < 9f)
            {
                UiTheme.Shadowed(new Rect(x - 180f, y - 4f, 360f, 54f), line, m_LineStyle, 1f);
            }
        }
    }
}
