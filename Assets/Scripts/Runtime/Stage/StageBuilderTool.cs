using CircusGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Stage
{
    /// <summary>
    /// The local player's building tool. B turns it on; a ghost of the chosen part follows the crosshair and snaps
    /// to the grid, green where it can go and red where it can't. Requests go to <see cref="StageBuildNetwork"/>,
    /// which has the final say. The keys are made in code for now; move them into the input actions asset once
    /// the controls settle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageBuilderTool : MonoBehaviour
    {
        const float k_Reach = 14f;
        const float k_StatusSeconds = 2.5f;

        static readonly RaycastHit[] s_Hits = new RaycastHit[16];

        StageBuildNetwork m_Network;
        StagePalette m_Palette;
        Material m_ValidMaterial;
        Material m_InvalidMaterial;

        InputAction m_Toggle;
        InputAction m_Place;
        InputAction m_Remove;
        InputAction m_Pick;
        InputAction m_Scroll;
        InputAction m_Rotate;
        InputAction m_RotateFine;
        InputAction m_Longer;
        InputAction m_Shorter;
        InputAction m_Paint;
        InputAction m_Grid;
        InputAction m_Clear;
        InputAction[] m_Digits;

        GameObject m_Ghost;
        bool m_GhostDirty = true;
        bool m_GhostValid;

        /// <summary>True while build mode is on.</summary>
        public bool IsActive { get; private set; }

        /// <summary>True while any build tool on this machine is in build mode (the hotbar leaves 1-9 alone then).</summary>
        public static bool AnyActive { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyActive = false;

        /// <summary>True when the local player is close enough to the stage to build (always in the test scene).</summary>
        public bool NearStage { get; private set; }

        /// <summary>
        /// How far outside the stage's edge the player may stand and still build, in metres. Infinite by default
        /// (the test scene is all stage); the show ring sets a limit so B only builds near the ring.
        /// </summary>
        public float BuildReach { get; set; } = float.PositiveInfinity;

        public StagePartKind SelectedKind { get; private set; } = StagePartKind.Platform;

        public int Rotation { get; private set; }

        public int Length { get; private set; } = 1;

        public int ColorIndex { get; private set; }

        public int GridIndex { get; private set; }

        public int GridStepUnits => StageGrid.GridSteps[GridIndex];

        /// <summary>True when the crosshair points somewhere a part could go.</summary>
        public bool HasTarget { get; private set; }

        /// <summary>Why the part can't go where the crosshair points (None when it can).</summary>
        public PlacementError TargetError { get; private set; }

        public StagePart Candidate { get; private set; }

        /// <summary>Last message for the HUD (English), shown for a few seconds.</summary>
        public string Status { get; private set; } = string.Empty;

        float m_StatusUntil;

        public bool HasStatus => Status.Length > 0 && Time.time < m_StatusUntil;

        public void Initialize(StageBuildNetwork network, StagePalette palette, StageBuildWorld world)
        {
            m_Network = network;
            m_Palette = palette;
            m_ValidMaterial = palette.Get(StagePalette.ValidGhost);
            m_InvalidMaterial = palette.Get(StagePalette.InvalidGhost);
            m_Network.Rejected += OnRejected;
            if (world != null)
            {
                world.Announced += ShowStatus;
            }
        }

        void Awake()
        {
            m_Toggle = Button("StageToggle", "<Keyboard>/b");
            m_Place = Button("StagePlace", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            m_Remove = Button("StageRemove", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            m_Pick = Button("StagePick", "<Keyboard>/f", "<Mouse>/middleButton");
            m_Rotate = Button("StageRotate", "<Keyboard>/r", "<Gamepad>/rightShoulder");
            m_RotateFine = Button("StageRotateFine", "<Keyboard>/t");
            m_Longer = Button("StageLonger", "<Keyboard>/e");
            m_Shorter = Button("StageShorter", "<Keyboard>/q");
            m_Paint = Button("StagePaint", "<Keyboard>/c");
            m_Grid = Button("StageGrid", "<Keyboard>/g");
            m_Clear = Button("StageClear", "<Keyboard>/f9");
            m_Scroll = new InputAction("StageScroll", InputActionType.Value, "<Mouse>/scroll/y");

            m_Digits = new InputAction[StagePartCatalog.Count];
            for (var i = 0; i < m_Digits.Length; i++)
            {
                m_Digits[i] = Button($"StagePart{i + 1}", $"<Keyboard>/{(i + 1) % 10}");
            }
        }

        void OnEnable()
        {
            foreach (var action in AllActions())
            {
                action?.Enable();
            }
        }

        void OnDisable()
        {
            foreach (var action in AllActions())
            {
                action?.Disable();
            }

            AnyActive = false;
            HideGhost();
        }

        void OnDestroy()
        {
            foreach (var action in AllActions())
            {
                action?.Dispose();
            }

            if (m_Network != null)
            {
                m_Network.Rejected -= OnRejected;
            }

            if (m_Ghost != null)
            {
                Destroy(m_Ghost);
            }
        }

        void Update()
        {
            var player = FirstPersonPlayer.Local;
            if (m_Network == null || !m_Network.IsRunning || player == null)
            {
                IsActive = false;
                AnyActive = IsActive;
                HideGhost();
                return;
            }

            // Far from the stage (the stage in the show ring, SB-10) or while it is locked, B does nothing, so the
            // key stays free for other things there (judges boo with B during a show).
            NearStage = IsNearStage(player.transform.position);
            if (m_Network.IsLocked || !NearStage)
            {
                IsActive = false;
                AnyActive = IsActive;
                HideGhost();
                return;
            }

            if (m_Toggle.WasPressedThisFrame())
            {
                IsActive = !IsActive;
                AnyActive = IsActive;
            }

            // Only build while the mouse steers the camera (not while a menu has the cursor).
            if (!IsActive || Cursor.lockState != CursorLockMode.Locked)
            {
                HideGhost();
                return;
            }

            ReadSettings();

            var camera = Camera.main;
            if (camera == null)
            {
                HideGhost();
                return;
            }

            var ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var hasHit = TryRaycast(ray, out var hit, out var tag);
            UpdateCandidate(hasHit, hit, tag);
            UpdateGhost();

            if (m_Place.WasPressedThisFrame() && HasTarget)
            {
                if (TargetError == PlacementError.None)
                {
                    m_Network.RequestPlace(Candidate);
                }
                else
                {
                    ShowStatus(StageTexts.ForError(TargetError));
                }
            }

            if (m_Remove.WasPressedThisFrame() && hasHit && tag != null)
            {
                m_Network.RequestRemove(tag.PartId);
            }

            if (m_Pick.WasPressedThisFrame() && hasHit && tag != null && m_Network.Layout.TryGet(tag.PartId, out var picked))
            {
                // Copy the part under the crosshair: kind, turn, length and colour.
                SelectedKind = picked.Kind;
                Rotation = picked.Rotation;
                Length = picked.Length;
                ColorIndex = picked.Color;
                m_GhostDirty = true;
            }

            if (m_Clear.WasPressedThisFrame())
            {
                if (m_Network.IsServer)
                {
                    m_Network.ServerClearAll();
                    ShowStatus("Stage cleared.");
                }
                else
                {
                    ShowStatus("Only the host can clear the stage.");
                }
            }
        }

        bool IsNearStage(Vector3 position)
        {
            if (float.IsPositiveInfinity(BuildReach))
            {
                return true;
            }

            var local = StageGrid.ToLocal(position);
            var half = m_Network.Layout.Limits.HalfWidthMeters + BuildReach;
            return Mathf.Abs(local.x) <= half && Mathf.Abs(local.z) <= half;
        }

        void ReadSettings()
        {
            for (var i = 0; i < m_Digits.Length; i++)
            {
                if (m_Digits[i].WasPressedThisFrame())
                {
                    Select((StagePartKind)i);
                }
            }

            var scroll = m_Scroll.ReadValue<float>();
            if (Mathf.Abs(scroll) > 0.01f)
            {
                var next = ((int)SelectedKind + (scroll < 0f ? 1 : -1) + StagePartCatalog.Count) % StagePartCatalog.Count;
                Select((StagePartKind)next);
            }

            if (m_Rotate.WasPressedThisFrame())
            {
                Rotation = StageGrid.NormalizeRotation(Rotation + 6);
            }

            if (m_RotateFine.WasPressedThisFrame())
            {
                Rotation = StageGrid.NormalizeRotation(Rotation + 1);
            }

            var definition = StagePartCatalog.Get(SelectedKind);
            if (m_Longer.WasPressedThisFrame() && Length < definition.MaxLength)
            {
                Length++;
                m_GhostDirty = true;
            }

            if (m_Shorter.WasPressedThisFrame() && Length > 1)
            {
                Length--;
                m_GhostDirty = true;
            }

            if (m_Paint.WasPressedThisFrame())
            {
                ColorIndex = (ColorIndex + 1) % StagePalette.Colors.Length;
            }

            if (m_Grid.WasPressedThisFrame())
            {
                GridIndex = (GridIndex + 1) % StageGrid.GridSteps.Length;
            }
        }

        void Select(StagePartKind kind)
        {
            if (kind == SelectedKind)
            {
                return;
            }

            SelectedKind = kind;
            Length = Mathf.Clamp(Length, 1, StagePartCatalog.Get(kind).MaxLength);
            m_GhostDirty = true;
        }

        void UpdateCandidate(bool hasHit, RaycastHit hit, StagePartTag tag)
        {
            HasTarget = hasHit;
            if (!hasHit)
            {
                return;
            }

            // The grid works in stage metres; the stage can sit anywhere in the world (SB-10).
            var hitPoint = StageGrid.ToLocal(hit.point);

            var definition = StagePartCatalog.Get(SelectedKind);
            var size = definition.SizeFor(Length);
            var step = GridStepUnits;
            StagePart host = default;
            var hasHost = tag != null && m_Network.Layout.TryGet(tag.PartId, out host);

            Vector3Int cell;
            if (definition.Mount == StageMount.Hang)
            {
                // Hang it under whatever part the crosshair is on, top or bottom, at the crosshair's spot.
                var bottomY = hasHost ? host.Cell.y - size.y : Mathf.RoundToInt(hitPoint.y * StageGrid.UnitsPerMeter) - size.y;
                cell = new Vector3Int(StageGrid.SnapUnits(hitPoint.x, step), bottomY, StageGrid.SnapUnits(hitPoint.z, step));
            }
            else if (hit.normal.y > 0.7f || !hasHost)
            {
                var point = hitPoint;
                if (hit.normal.y <= 0.7f)
                {
                    point += new Vector3(hit.normal.x, 0f, hit.normal.z).normalized * HalfDepthAlong(size, hit.normal);
                }

                cell = StageGrid.SnapBottom(point, step);
            }
            else
            {
                // Aiming at the side of a part: put the new one next to it, level with its bottom.
                var point = hitPoint + new Vector3(hit.normal.x, 0f, hit.normal.z).normalized * (HalfDepthAlong(size, hit.normal) + 0.01f);
                cell = new Vector3Int(StageGrid.SnapUnits(point.x, step), host.Cell.y, StageGrid.SnapUnits(point.z, step));
            }

            Candidate = new StagePart(0, SelectedKind, cell, Rotation, Length, ColorIndex);
            TargetError = m_Network.Validate(Candidate);
        }

        float HalfDepthAlong(Vector3Int size, Vector3 normal)
        {
            var footprint = StageGrid.RotatedFootprint(size.x, size.z, Rotation);
            return (Mathf.Abs(normal.x) * footprint.x + Mathf.Abs(normal.z) * footprint.y) * 0.5f * StageGrid.MetersPerUnit;
        }

        void UpdateGhost()
        {
            if (!HasTarget)
            {
                HideGhost();
                return;
            }

            var valid = TargetError == PlacementError.None;
            if (m_Ghost == null || m_GhostDirty)
            {
                if (m_Ghost != null)
                {
                    Destroy(m_Ghost);
                }

                m_Ghost = StagePartVisuals.Build(Candidate, m_Palette, valid ? m_ValidMaterial : m_InvalidMaterial, false);
                m_Ghost.name = "Stage ghost";
                m_GhostValid = valid;
                m_GhostDirty = false;
            }
            else if (valid != m_GhostValid)
            {
                StagePartVisuals.SetMaterial(m_Ghost, valid ? m_ValidMaterial : m_InvalidMaterial);
                m_GhostValid = valid;
            }

            m_Ghost.SetActive(true);
            m_Ghost.transform.SetPositionAndRotation(Candidate.BottomCenterWorld, Candidate.WorldRotation);
        }

        void HideGhost()
        {
            HasTarget = false;
            if (m_Ghost != null)
            {
                m_Ghost.SetActive(false);
            }
        }

        /// <summary>Nearest hit that isn't a player or loose debris.</summary>
        static bool TryRaycast(Ray ray, out RaycastHit best, out StagePartTag tag)
        {
            best = default;
            tag = null;
            var count = Physics.RaycastNonAlloc(ray, s_Hits, k_Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var bestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = s_Hits[i];
                if (hit.distance >= bestDistance || hit.collider.GetComponentInParent<FirstPersonPlayer>() != null ||
                    hit.collider.GetComponentInParent<StageDebris>() != null)
                {
                    continue;
                }

                best = hit;
                bestDistance = hit.distance;
                tag = hit.collider.GetComponentInParent<StagePartTag>();
            }

            return bestDistance < float.MaxValue;
        }

        void OnRejected(PlacementError error) => ShowStatus(StageTexts.ForError(error));

        void ShowStatus(string message)
        {
            Status = message ?? string.Empty;
            m_StatusUntil = Time.time + k_StatusSeconds;
        }

        System.Collections.Generic.IEnumerable<InputAction> AllActions()
        {
            yield return m_Toggle;
            yield return m_Place;
            yield return m_Remove;
            yield return m_Pick;
            yield return m_Scroll;
            yield return m_Rotate;
            yield return m_RotateFine;
            yield return m_Longer;
            yield return m_Shorter;
            yield return m_Paint;
            yield return m_Grid;
            yield return m_Clear;
            if (m_Digits != null)
            {
                foreach (var digit in m_Digits)
                {
                    yield return digit;
                }
            }
        }

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var binding in bindings)
            {
                action.AddBinding(binding);
            }

            return action;
        }
    }
}
