using CircusGame.Hire;
using CircusGame.Player;
using CircusGame.Police;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Decor
{
    /// <summary>
    /// The local player's side of building the lot (#502). Key 0 opens the build menu (buy materials, pick a piece, or choose to move or
    /// take down pieces); a picked piece follows the aim as a ghost that snaps to the ground and shows green where it may stand and red where
    /// it may not (the same <see cref="DecorRules"/> check the host runs), scroll or , / . turn it, a click places it and the right mouse
    /// button stops. In move mode a click picks a standing piece up to put it down elsewhere and Delete takes it down. Only reads input and
    /// sends requests to <see cref="DecorNetwork"/>; the host decides everything.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DecorBuilder : MonoBehaviour
    {
        enum Mode
        {
            Idle,
            Placing,
            Editing,
            Moving,
        }

        const float k_MessageSeconds = 3f;
        const float k_HoverMargin = 0.6f;

        static DecorBuilder s_Current;

        InputAction m_Toggle;
        InputAction m_Close;
        InputAction m_Place;
        InputAction m_Cancel;
        InputAction m_TurnLeft;
        InputAction m_TurnRight;
        InputAction m_Scroll;
        InputAction m_Delete;
        DecorNetwork m_Network;
        bool m_MenuOpen;
        bool m_UnlockedCursor;
        Mode m_Mode;
        DecorKind m_Kind;
        int m_MovingId;
        int m_HoverId;
        byte m_Yaw;
        DecorCategory m_Tab;
        DecorResult m_Check;
        float m_AimX;
        float m_AimZ;
        string m_Message;
        float m_MessageUntil;
        GameObject m_Ghost;
        MeshRenderer m_GhostBody;
        MeshRenderer m_GhostGlow;
        DecorKind m_GhostKind;

        /// <summary>True while a piece is being placed or moved, so the scroll wheel turns it and does not change the bag slot.</summary>
        public static bool IsPlacing => s_Current != null && (s_Current.m_Mode == Mode.Placing || s_Current.m_Mode == Mode.Moving);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Current = null;

        void Awake()
        {
            s_Current = this;
            m_Toggle = new InputAction("DecorMenu", InputActionType.Button, "<Keyboard>/0");
            m_Close = new InputAction("DecorMenuClose", InputActionType.Button, "<Keyboard>/escape");
            m_Place = new InputAction("DecorPlace", InputActionType.Button, "<Mouse>/leftButton");
            m_Cancel = new InputAction("DecorCancel", InputActionType.Button, "<Mouse>/rightButton");
            m_TurnLeft = new InputAction("DecorTurnLeft", InputActionType.Button, "<Keyboard>/comma");
            m_TurnRight = new InputAction("DecorTurnRight", InputActionType.Button, "<Keyboard>/period");
            m_Scroll = new InputAction("DecorTurn", InputActionType.Value, "<Mouse>/scroll/y");
            m_Delete = new InputAction("DecorDelete", InputActionType.Button, "<Keyboard>/delete");
        }

        void OnEnable()
        {
            foreach (var action in new[] { m_Toggle, m_Close, m_Place, m_Cancel, m_TurnLeft, m_TurnRight, m_Scroll, m_Delete })
            {
                action.Enable();
            }
        }

        void OnDisable()
        {
            foreach (var action in new[] { m_Toggle, m_Close, m_Place, m_Cancel, m_TurnLeft, m_TurnRight, m_Scroll, m_Delete })
            {
                action.Disable();
            }

            SetMenu(false);
            StopMode();
        }

        void OnDestroy()
        {
            foreach (var action in new[] { m_Toggle, m_Close, m_Place, m_Cancel, m_TurnLeft, m_TurnRight, m_Scroll, m_Delete })
            {
                action.Dispose();
            }

            if (m_Network != null)
            {
                m_Network.Answered -= OnAnswered;
            }

            if (m_Ghost != null)
            {
                Destroy(m_Ghost);
            }

            if (s_Current == this)
            {
                s_Current = null;
            }
        }

        // ---------------------------------------------------------------- Update

        void Update()
        {
            HookNetwork();
            var local = FirstPersonPlayer.Local;
            var show = CircusGame.Show.ShowDirector.Instance;
            var canBuild = local != null && m_Network != null && m_Network.IsReady && !local.IsSeated && !local.MovementLocked
                && HireNetwork.LotOpen && !PoliceJail.IsJailed(local.OwnerClientId) && (show == null || !show.InShow);
            if (!canBuild)
            {
                SetMenu(false);
                StopMode();
                return;
            }

            if (m_MenuOpen)
            {
                if (m_Toggle.WasPressedThisFrame() || m_Close.WasPressedThisFrame())
                {
                    SetMenu(false);
                }

                return;
            }

            if (m_Toggle.WasPressedThisFrame())
            {
                if (m_Mode != Mode.Idle)
                {
                    StopMode();
                    SetMenu(true);
                }
                else if (!UiMenus.AnyOpen && UiMenus.CanOpenPanel)
                {
                    SetMenu(true);
                }

                return;
            }

            if (m_Mode == Mode.Idle)
            {
                return;
            }

            if (UiMenus.AnyOpen || Cursor.lockState != CursorLockMode.Locked)
            {
                HideGhost();
                return;
            }

            if (m_Cancel.WasPressedThisFrame())
            {
                StopMode();
                return;
            }

            UpdateAim(local);
            if (m_Mode == Mode.Editing)
            {
                UpdateEditing();
            }
            else
            {
                UpdatePlacing();
            }
        }

        void HookNetwork()
        {
            var network = DecorNetwork.Current;
            if (network == m_Network)
            {
                return;
            }

            if (m_Network != null)
            {
                m_Network.Answered -= OnAnswered;
            }

            m_Network = network;
            if (m_Network != null)
            {
                m_Network.Answered += OnAnswered;
            }
        }

        void OnAnswered(DecorNetwork.Op op, DecorResult result)
        {
            if (result == DecorResult.Ok)
            {
                if (op == DecorNetwork.Op.Buy)
                {
                    UiTheme.PlayConfirm();
                }
                else if (op == DecorNetwork.Op.Remove)
                {
                    UiTheme.PlayDrop();
                }
                else
                {
                    UiTheme.PlayPickup();
                }

                return;
            }

            Say(DecorTexts.Result(result));
            UiTheme.PlayError();
        }

        void Say(string message)
        {
            m_Message = message;
            m_MessageUntil = Time.unscaledTime + k_MessageSeconds;
        }

        void UpdateAim(FirstPersonPlayer local)
        {
            var camera = local.ViewCamera;
            var origin = local.transform.position;
            var point = origin;
            if (camera != null)
            {
                var ray = new Ray(camera.transform.position, camera.transform.forward);
                if (ray.direction.y < -0.02f)
                {
                    point = ray.GetPoint(-ray.origin.y / ray.direction.y);
                }
                else
                {
                    // Looking at the sky: put the piece at the far end of the reach, straight ahead.
                    var ahead = new Vector3(ray.direction.x, 0f, ray.direction.z);
                    point = origin + (ahead.sqrMagnitude > 1e-4f ? ahead.normalized : Vector3.forward) * DecorTuning.AimReach;
                }
            }

            var flat = new Vector3(point.x - origin.x, 0f, point.z - origin.z);
            if (flat.magnitude > DecorTuning.AimReach)
            {
                flat = flat.normalized * DecorTuning.AimReach;
            }

            m_AimX = DecorRules.Snap(origin.x + flat.x);
            m_AimZ = DecorRules.Snap(origin.z + flat.z);
        }

        void UpdatePlacing()
        {
            var scroll = m_Scroll.ReadValue<float>();
            var turn = (m_TurnRight.WasPressedThisFrame() ? 1 : 0) - (m_TurnLeft.WasPressedThisFrame() ? 1 : 0);
            if (scroll > 0.01f && m_Scroll.WasPerformedThisFrame())
            {
                turn++;
            }
            else if (scroll < -0.01f && m_Scroll.WasPerformedThisFrame())
            {
                turn--;
            }

            if (turn != 0)
            {
                m_Yaw = DecorRules.WrapYaw(m_Yaw + turn);
            }

            var ledger = m_Network.Ledger;
            var definition = DecorCatalog.Get(m_Kind);
            var ignore = m_Mode == Mode.Moving ? m_MovingId : 0;
            m_Check = DecorRules.CheckSpot(m_Kind, m_AimX, m_AimZ, m_Yaw, ledger.Pieces, ignore, DecorZones.Fixed);
            if (m_Check == DecorResult.Ok && m_Mode == Mode.Placing)
            {
                if (ledger.Pieces.Count >= DecorTuning.MaxPieces)
                {
                    m_Check = DecorResult.TooMany;
                }
                else if (definition.MaxCount > 0 && ledger.Count(m_Kind) >= definition.MaxCount)
                {
                    m_Check = DecorResult.TooManyOfKind;
                }
                else if (!ledger.Stock.Covers(definition.Cost))
                {
                    m_Check = DecorResult.NeedMaterials;
                }
            }

            ShowGhost(m_Kind, m_AimX, m_AimZ, m_Yaw, m_Check == DecorResult.Ok, 1f);
            if (!m_Place.WasPressedThisFrame())
            {
                return;
            }

            if (m_Check != DecorResult.Ok)
            {
                Say(DecorTexts.Result(m_Check));
                UiTheme.PlayError();
                return;
            }

            if (m_Mode == Mode.Placing)
            {
                m_Network.RequestPlace(m_Kind, m_AimX, m_AimZ, m_Yaw);
            }
            else
            {
                m_Network.RequestMove(m_MovingId, m_AimX, m_AimZ, m_Yaw);
                m_Mode = Mode.Editing;
                HideGhost();
            }
        }

        void UpdateEditing()
        {
            m_HoverId = 0;
            var best = float.MaxValue;
            foreach (var piece in m_Network.Ledger.Pieces)
            {
                if (!piece.Footprint.Contains(m_AimX, m_AimZ, k_HoverMargin))
                {
                    continue;
                }

                var dx = piece.X - m_AimX;
                var dz = piece.Z - m_AimZ;
                if (dx * dx + dz * dz < best)
                {
                    best = dx * dx + dz * dz;
                    m_HoverId = piece.Id;
                }
            }

            if (m_HoverId == 0 || !m_Network.Ledger.TryGet(m_HoverId, out var hovered))
            {
                HideGhost();
                return;
            }

            // A slightly bigger green copy over the standing piece marks it.
            ShowGhost(hovered.Kind, hovered.X, hovered.Z, hovered.YawStep, true, 1.04f);
            if (m_Place.WasPressedThisFrame())
            {
                m_Kind = hovered.Kind;
                m_Yaw = hovered.YawStep;
                m_MovingId = hovered.Id;
                m_Mode = Mode.Moving;
                UiTheme.PlayPickup();
            }
            else if (m_Delete.WasPressedThisFrame())
            {
                m_Network.RequestRemove(hovered.Id);
            }
        }

        void StopMode()
        {
            m_Mode = Mode.Idle;
            m_HoverId = 0;
            HideGhost();
        }

        void SetMenu(bool open)
        {
            if (open == m_MenuOpen)
            {
                return;
            }

            m_MenuOpen = open;
            UiMenus.DecorOpen = open;
            if (open)
            {
                UiTheme.PlayOpen();
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    UiMenus.FreeCursor();
                    m_UnlockedCursor = true;
                }
            }
            else
            {
                UiTheme.PlayClose();
                if (m_UnlockedCursor)
                {
                    m_UnlockedCursor = false;
                    UiMenus.RelockCursor();
                }
            }
        }

        // ---------------------------------------------------------------- Ghost

        void ShowGhost(DecorKind kind, float x, float z, byte yawStep, bool valid, float scale)
        {
            if (m_Ghost == null || m_GhostKind != kind)
            {
                BuildGhost(kind);
            }

            m_Ghost.SetActive(true);
            m_Ghost.transform.SetPositionAndRotation(new Vector3(x, 0.01f, z), Quaternion.Euler(0f, yawStep * (360f / DecorTuning.YawSteps), 0f));
            m_Ghost.transform.localScale = Vector3.one * scale;
            var material = DecorModels.Ghost(valid);
            if (material != null)
            {
                m_GhostBody.sharedMaterial = material;
                if (m_GhostGlow != null)
                {
                    m_GhostGlow.sharedMaterial = material;
                }
            }
        }

        void HideGhost()
        {
            if (m_Ghost != null)
            {
                m_Ghost.SetActive(false);
            }
        }

        void BuildGhost(DecorKind kind)
        {
            if (m_Ghost != null)
            {
                Destroy(m_Ghost);
            }

            m_GhostKind = kind;
            m_Ghost = new GameObject("Decor ghost");
            m_GhostBody = AddPart(m_Ghost.transform, DecorModels.BodyMesh(kind));
            var glow = DecorModels.GlowMesh(kind);
            m_GhostGlow = glow != null ? AddPart(m_Ghost.transform, glow) : null;
        }

        static MeshRenderer AddPart(Transform parent, Mesh mesh)
        {
            var part = new GameObject("Part");
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // ---------------------------------------------------------------- GUI

        void OnGUI()
        {
            if (m_Network == null || !m_Network.IsReady || (!m_MenuOpen && m_Mode == Mode.Idle))
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            if (m_MenuOpen)
            {
                DrawMenu();
            }
            else
            {
                DrawStrip();
            }
        }

        void DrawStrip()
        {
            var ledger = m_Network.Ledger;
            var bottom = UiTheme.Height - HotbarHud.ReservedHeight - 10f;
            var rows = 0f;
            string status;
            string hints;
            if (m_Mode == Mode.Editing)
            {
                status = m_HoverId != 0 ? "Aiming at a piece" : "Aim at a piece you built";
                hints = DecorTexts.RemoveHint + " · Right click: stop";
            }
            else
            {
                var definition = DecorCatalog.Get(m_Kind);
                status = $"{definition.Name}: {DecorTexts.CostLine(definition.Cost)}";
                hints = DecorTexts.KeyHints;
            }

            rows += UiTheme.KeyHints(UiTheme.Width * 0.5f, bottom, UiTheme.Width - 80f, hints);
            var line = $"{status}   ·   in stock: {DecorTexts.CostLine(ledger.Stock)}";
            if (Time.unscaledTime < m_MessageUntil)
            {
                line += "   ·   " + m_Message;
            }
            else if (m_Mode != Mode.Editing && m_Check != DecorResult.Ok)
            {
                line += "   ·   " + DecorTexts.Result(m_Check);
            }

            var rect = new Rect(40f, bottom - rows - 30f, UiTheme.Width - 80f, 24f);
            UiTheme.Backed(rect, line, UiTheme.Center);
        }

        void DrawMenu()
        {
            const float width = 640f;
            const float height = 470f;
            var ledger = m_Network.Ledger;
            GUI.depth = -5;

            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f * previous.a);
            GUI.DrawTexture(new Rect(0f, 0f, UiTheme.Width, UiTheme.Height), Texture2D.whiteTexture);
            GUI.color = previous;

            var area = new Rect((UiTheme.Width - width) * 0.5f, (UiTheme.Height - height) * 0.5f, width, height);
            UiTheme.Panel(area);
            GUI.Label(new Rect(area.x + 20f, area.y + 10f, area.width - 40f, 30f), DecorTexts.MenuTitle.ToUpperInvariant(), UiTheme.Title);

            // Materials: the stock and one button per material.
            var top = area.y + 50f;
            GUI.Label(new Rect(area.x + 20f, top, area.width - 40f, 22f),
                $"In stock: {DecorTexts.CostLine(ledger.Stock)}   ·   lot decor score {ledger.Score:0}/{DecorTuning.MaxScore:0}", UiTheme.Body);
            var buttonWidth = (area.width - 40f - 20f) / 3f;
            for (var i = 0; i < 3; i++)
            {
                var material = (DecorMaterial)i;
                if (UiTheme.Button(new Rect(area.x + 20f + i * (buttonWidth + 10f), top + 26f, buttonWidth, 28f), DecorTexts.BuyLine(material)))
                {
                    m_Network.RequestBuy(material);
                }
            }

            // Tabs.
            top += 68f;
            var tabWidth = (area.width - 40f - 20f) / 3f;
            for (var i = 0; i < 3; i++)
            {
                var category = (DecorCategory)i;
                var label = (m_Tab == category ? "> " : string.Empty) + DecorTexts.CategoryName(category);
                if (UiTheme.Button(new Rect(area.x + 20f + i * (tabWidth + 10f), top, tabWidth, 28f), label))
                {
                    m_Tab = category;
                }
            }

            // The pieces of the tab.
            top += 38f;
            foreach (var definition in DecorCatalog.All)
            {
                if (definition.Category != m_Tab)
                {
                    continue;
                }

                var lacking = !ledger.Stock.Covers(definition.Cost) ? "  (need materials)" : string.Empty;
                var standing = ledger.Count(definition.Kind);
                GUI.Label(new Rect(area.x + 24f, top, area.width - 190f, 20f), $"{definition.Name}  ·  {DecorTexts.CostLine(definition.Cost)}{lacking}", UiTheme.Heading);
                GUI.Label(new Rect(area.x + 24f, top + 20f, area.width - 190f, 18f), $"{definition.Description} ({standing} built)", UiTheme.Small);
                if (UiTheme.Button(new Rect(area.xMax - 150f, top + 4f, 130f, 30f), "Build"))
                {
                    m_Kind = definition.Kind;
                    m_Mode = Mode.Placing;
                    m_Check = DecorResult.Ok;
                    SetMenu(false);
                    return;
                }

                top += 44f;
            }

            if (UiTheme.Button(new Rect(area.x + 20f, area.yMax - 76f, area.width - 40f, 30f), "Move or take down a piece"))
            {
                m_Mode = Mode.Editing;
                SetMenu(false);
                return;
            }

            UiTheme.KeyHints(area.center.x, area.yMax - 8f, area.width - 40f, "0 or Esc: Close · Take down gives back half the materials");
        }
    }
}
