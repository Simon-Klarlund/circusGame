using CircusGame.Night;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// The drivable truck. Walk up and hold E: by the cab you take the wheel, anywhere else you hop onto the bed
    /// (one driver, up to three riders). The server decides who sits where; the driver owns the truck while driving,
    /// so steering has no lag, and <see cref="OwnerNetworkTransform"/> shows it to everyone else.
    /// Riders are pinned to their seat on every machine by <see cref="FirstPersonPlayer.Sit"/>.
    /// Look at the tailgate and tap E to put a carried pack in the hidden crate (<see cref="TruckStash"/>, #77) or take
    /// one out; the server keeps the crate and mirrors it to everyone.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class TruckController : NetworkBehaviour
    {
        const int k_MaxHits = 16;
        const float k_SkinWidth = 0.05f;
        const float k_GroundProbeHeight = 2f;
        const float k_GroundProbeDistance = 4f;
        const float k_ExitCheckRadius = 0.35f;
        const float k_TailgateReach = 2.6f;
        const float k_TailgateUseDistance = 2.5f;

        [Tooltip("URP Lit material that the grey-box truck is tinted from.")]
        [SerializeField] Material m_BodyMaterial;

        [SerializeField] TruckDriveSettings m_Drive = new TruckDriveSettings();

        [Header("Gemt kasse (#77)")]
        [Tooltip("Pakker, den gemte kasse rummer fra start (M4-11).")]
        [SerializeField] int m_StashCapacity = TruckStash.DefaultCapacity;

        [Tooltip("Pakker efter opgraderingen \"Større gemt kasse\" i telefonshoppen (M4-11).")]
        [SerializeField] int m_UpgradedStashCapacity = TruckStash.DefaultUpgradedCapacity;

        // Client id per seat (TruckSeats.Empty when free), written by the server only.
        readonly NetworkList<ulong> m_SeatOccupants = new NetworkList<ulong>();

        // The hidden crate as seen by every machine: packs encoded with EncodeItem, and the current capacity.
        readonly NetworkList<int> m_StashedPacks = new NetworkList<int>();
        readonly NetworkVariable<int> m_StashCapacityValue = new NetworkVariable<int>(TruckStash.DefaultCapacity);

        // The truck's level (#76), written by the server only.
        readonly NetworkVariable<int> m_LevelValue = new NetworkVariable<int>(1);
        readonly FirstPersonPlayer[] m_SeatedPlayers = new FirstPersonPlayer[TruckLayout.SeatCount];
        readonly RaycastHit[] m_Hits = new RaycastHit[k_MaxHits];

        TruckSeats m_Seats;
        TruckStash m_Stash;
        TruckLevels m_Levels;
        TruckDriveModel m_Model;
        TruckBody m_Body;
        TruckInput m_Input;
        GUIStyle m_PromptStyle;
        string m_CrateText;
        int m_CrateTextCount = -1;
        int m_CrateTextCapacity = -1;

        /// <summary>The truck in the running session, or null.</summary>
        public static TruckController Current { get; private set; }

        /// <summary>
        /// The hidden crate. Server only (null on clients): game systems on the host, like drop-off sales (#32) and the
        /// phone shop (#83), read it and take packs from it. Clients read <see cref="StashCount"/> and
        /// <see cref="GetStashedPack"/>.
        /// </summary>
        public TruckStash Stash => m_Stash;

        /// <summary>Packs in the hidden crate, on every machine.</summary>
        public int StashCount => IsSpawned ? m_StashedPacks.Count : 0;

        /// <summary>How many packs the hidden crate holds, on every machine.</summary>
        public int StashCapacity => m_StashCapacityValue.Value;

        /// <summary>The truck's level on every machine: 1 is Stefan's rusty truck (#76).</summary>
        public int Level => m_LevelValue.Value;

        /// <summary>True on every machine once the truck is good enough to leave Braila (Q36).</summary>
        public bool CanLeaveBraila => Level >= TruckLevels.RequiredToLeaveBraila;

        /// <summary>
        /// The level rules. Server only (null on clients). The phone shop reads <see cref="TruckLevels.IsMaxLevel"/> and
        /// calls <see cref="TryLevelUp"/>; the "leave Braila" check reads <see cref="CanLeaveBraila"/>.
        /// </summary>
        public TruckLevels Levels => m_Levels;

        /// <summary>A pack in the hidden crate, oldest first, on every machine.</summary>
        public NightItem GetStashedPack(int index) => DecodeItem(m_StashedPacks[index]);

        /// <summary>Current speed in m/s on the machine that drives it (0 elsewhere).</summary>
        public float Speed => m_Model != null ? m_Model.Speed : 0f;

        /// <summary>
        /// True while the road trip (#80) holds the truck still, in the cutscene and at the arrival. Set on every machine by
        /// <c>RoadTripNetwork</c>; the driver's input is then ignored and the handbrake is on.
        /// </summary>
        public static bool DriveLocked { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            DriveLocked = false;
            Current = null;
        }

        void Awake()
        {
            m_Body = new TruckBody(transform, m_BodyMaterial);
            m_Model = new TruckDriveModel(m_Drive);
        }

        public override void OnNetworkSpawn()
        {
            Current = this;

            if (IsServer)
            {
                m_Seats = new TruckSeats(TruckLayout.SeatCount);
                m_SeatOccupants.Clear();
                for (var seat = 0; seat < TruckLayout.SeatCount; seat++)
                {
                    m_SeatOccupants.Add(TruckSeats.Empty);
                }

                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;

                m_Stash = new TruckStash(Mathf.Max(1, m_StashCapacity), m_UpgradedStashCapacity);
                m_Stash.Changed += OnStashChanged;
                OnStashChanged();

                m_Levels = new TruckLevels();
                m_LevelValue.Value = m_Levels.Level;
            }

            m_LevelValue.OnValueChanged += OnLevelChanged;
            ApplyLevel(m_LevelValue.Value);

            m_Input = new TruckInput();
            m_Input.Enable();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }

            if (m_Stash != null)
            {
                m_Stash.Changed -= OnStashChanged;
                m_Stash = null;
            }

            m_LevelValue.OnValueChanged -= OnLevelChanged;
            m_Levels = null;

            ReleaseAllRiders();
            m_Input?.Dispose();
            m_Input = null;

            if (Current == this)
            {
                Current = null;
            }
        }

        public override void OnDestroy()
        {
            ReleaseAllRiders();
            m_Input?.Dispose();
            m_Input = null;
            m_Body?.Dispose();
            m_Body = null;
            if (Current == this)
            {
                Current = null;
            }

            base.OnDestroy();
        }

        public override void OnGainedOwnership()
        {
            // A new driver starts from standstill; the previous owner's speed isn't sent over the network.
            m_Model.Reset();
        }

        public override void OnLostOwnership()
        {
            m_Model.Reset();
        }

        /// <summary>The seat <paramref name="clientId"/> sits in, or -1. Works on every machine.</summary>
        public int SeatOf(ulong clientId)
        {
            if (clientId == TruckSeats.Empty || !IsSpawned)
            {
                return -1;
            }

            for (var seat = 0; seat < m_SeatOccupants.Count; seat++)
            {
                if (m_SeatOccupants[seat] == clientId)
                {
                    return seat;
                }
            }

            return -1;
        }

        /// <summary>True if <paramref name="clientId"/> is behind the wheel.</summary>
        public bool IsDriver(ulong clientId) => SeatOf(clientId) == TruckSeats.DriverSeat;

        void Update()
        {
            if (!IsSpawned)
            {
                return;
            }

            SyncRiders();

            var local = FirstPersonPlayer.Local;
            if (local != null && m_Input != null && Cursor.lockState == CursorLockMode.Locked)
            {
                // At the tailgate a tap of E loads or unloads the crate; holding E there doesn't also climb aboard.
                var atTailgate = !local.IsSeated && IsLookingAtTailgate();
                if (atTailgate && m_Input.InteractPressed)
                {
                    UseStashRpc();
                }
                else if (!atTailgate && m_Input.InteractPerformed)
                {
                    OnLocalInteract(local);
                }
            }

            if (IsOwner)
            {
                Drive(Time.deltaTime);
            }
        }

        void OnLocalInteract(FirstPersonPlayer local)
        {
            if (SeatOf(local.OwnerClientId) >= 0)
            {
                RequestExitRpc();
            }
            else if (!local.IsSeated && TruckLayout.IsInEnterRange(transform.InverseTransformPoint(local.transform.position)))
            {
                RequestEnterRpc();
            }
        }

        [Rpc(SendTo.Server)]
        void RequestEnterRpc(RpcParams rpcParams = default)
        {
            var clientId = rpcParams.Receive.SenderClientId;
            if (m_Seats == null || m_Seats.SeatOf(clientId) >= 0)
            {
                return;
            }

            // Check against where the server sees the player, so nobody gets in from across town.
            var player = FirstPersonPlayer.ForClient(clientId);
            if (player == null || player.IsSeated)
            {
                return;
            }

            var localPosition = transform.InverseTransformPoint(player.transform.position);
            if (!TruckLayout.IsInEnterRange(localPosition))
            {
                return;
            }

            if (!m_Seats.TryTake(clientId, TruckLayout.PrefersDriver(localPosition), out var seat))
            {
                return;
            }

            m_SeatOccupants[seat] = clientId;
            if (seat == TruckSeats.DriverSeat && OwnerClientId != clientId)
            {
                NetworkObject.ChangeOwnership(clientId);
            }
        }

        /// <summary>
        /// Server only. The one-time "Større gemt kasse" upgrade (M4-11), for the phone shop to call after the player
        /// has paid. False if it was already bought.
        /// </summary>
        public bool TryUpgradeStash() => m_Stash != null && m_Stash.TryUpgrade();

        /// <summary>
        /// Server only. Takes the truck up one level (#76), for the phone shop to call after the crew has paid.
        /// False at the top level. The bigger crate keeps the "Større gemt kasse" upgrade and every pack inside.
        /// </summary>
        public bool TryLevelUp()
        {
            if (m_Levels == null || !m_Levels.TryLevelUp())
            {
                return false;
            }

            var spec = m_Levels.Current;
            m_Stash?.SetCapacities(spec.StashCapacity, spec.UpgradedStashCapacity);
            m_LevelValue.Value = m_Levels.Level;
            return true;
        }

        /// <summary>Looks only, on every machine: a bought paint job (#79) beats the level's paint. Called by <see cref="TruckStyleView"/>.</summary>
        public void SetPaintOverride(bool enabled, Color color) => m_Body?.SetPaintOverride(enabled, color);

        void OnLevelChanged(int previous, int current)
        {
            ApplyLevel(current);
        }

        /// <summary>The parts of a level every machine needs: the look, and the top speed for whoever drives.</summary>
        void ApplyLevel(int level)
        {
            var spec = (m_Levels ?? new TruckLevels()).Get(level);
            m_Model.TopSpeedScale = spec.TopSpeedScale;
            m_Body?.ShowLevel(level);
        }

        [Rpc(SendTo.Server)]
        void UseStashRpc(RpcParams rpcParams = default)
        {
            var clientId = rpcParams.Receive.SenderClientId;
            var player = FirstPersonPlayer.ForClient(clientId);
            if (m_Stash == null || player == null || player.IsSeated || m_Body?.Tailgate == null)
            {
                return;
            }

            var range = k_TailgateUseDistance;
            if (m_Body.Tailgate.bounds.SqrDistance(player.transform.position) > range * range)
            {
                return;
            }

            // What players carry lives in the back room's factory (#29), which the host owns.
            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null && backRoom.IsAuthority ? backRoom.Factory : null;
            if (factory == null)
            {
                return;
            }

            var held = factory.GetHeld(clientId);
            if (held.Kind == NightItemKind.Pack)
            {
                if (!m_Stash.IsFull && factory.TryTakeHeld(clientId, NightItemKind.Pack, out var pack))
                {
                    m_Stash.TryAdd(pack);
                }
            }
            else if (held.IsEmpty && m_Stash.TryTakeLast(out var taken))
            {
                if (!factory.TryGiveToHands(clientId, taken))
                {
                    m_Stash.TryAdd(taken);
                }
            }
        }

        void OnStashChanged()
        {
            m_StashCapacityValue.Value = m_Stash.Capacity;
            m_StashedPacks.Clear();
            foreach (var pack in m_Stash.Packs)
            {
                m_StashedPacks.Add(EncodeItem(pack));
            }
        }

        static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
            !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);

        static int EncodeItem(NightItem item) =>
            (byte)item.Kind | ((byte)item.Additive << 8) | ((byte)item.Quality << 16) | ((byte)item.Count << 24);

        static NightItem DecodeItem(int value) =>
            new NightItem((NightItemKind)(value & 0xFF), (Additive)((value >> 8) & 0xFF), (value >> 16) & 0xFF, (value >> 24) & 0xFF);

        bool IsLookingAtTailgate()
        {
            var camera = Camera.main;
            if (camera == null || m_Body?.Tailgate == null)
            {
                return false;
            }

            var view = camera.transform;
            return Physics.Raycast(view.position, view.forward, out var hit, k_TailgateReach, Physics.DefaultRaycastLayers,
                       QueryTriggerInteraction.Ignore)
                && hit.collider == m_Body.Tailgate;
        }

        [Rpc(SendTo.Server)]
        void RequestExitRpc(RpcParams rpcParams = default)
        {
            ReleaseSeat(rpcParams.Receive.SenderClientId);
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (IsSpawned)
            {
                ReleaseSeat(clientId);
            }
        }

        /// <summary>
        /// Server only, for the road trip (#80, VJ-3): puts <paramref name="clientId"/> back on the truck without a range
        /// check, in the driver's seat if it is free and otherwise on the bed. Every machine then pins the player to the seat.
        /// </summary>
        public bool TryForceSeat(ulong clientId)
        {
            if (!IsServer || !IsSpawned || m_Seats == null || m_Seats.SeatOf(clientId) >= 0)
            {
                return false;
            }

            if (!m_Seats.TryTake(clientId, true, out var seat))
            {
                return false;
            }

            m_SeatOccupants[seat] = clientId;
            if (seat == TruckSeats.DriverSeat && OwnerClientId != clientId)
            {
                NetworkObject.ChangeOwnership(clientId);
            }

            return true;
        }

        /// <summary>
        /// Server only, for the road trip (#80): moves the truck, with everyone seated on it, to a new place and heading
        /// on every machine at once. The owner commits it to the network transform so nobody sees it glide.
        /// </summary>
        public void TeleportTo(Vector3 position, float yawDegrees)
        {
            if (IsServer && IsSpawned)
            {
                TeleportRpc(position, yawDegrees);
            }
        }

        [Rpc(SendTo.Everyone)]
        void TeleportRpc(Vector3 position, float yawDegrees, RpcParams rpcParams = default)
        {
            // Only the host moves the truck this way; a modified client could otherwise send it anywhere (or to NaN).
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || !IsFinite(position) || float.IsNaN(yawDegrees))
            {
                return;
            }

            var rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            var networkTransform = GetComponent<OwnerNetworkTransform>();
            if (networkTransform != null && networkTransform.CanCommitToTransform)
            {
                networkTransform.Teleport(position, rotation, transform.localScale);
            }
            else
            {
                transform.SetPositionAndRotation(position, rotation);
            }

            m_Model.Reset();
        }

        /// <summary>Server only. Frees the client's seat and, if they drove, gives the truck back to the server.</summary>
        void ReleaseSeat(ulong clientId)
        {
            if (m_Seats == null || !m_Seats.Release(clientId, out var seat))
            {
                return;
            }

            m_SeatOccupants[seat] = TruckSeats.Empty;

            // When a driver disconnects, Netcode has already handed the truck back to the server (DontDestroyWithOwner).
            if (seat == TruckSeats.DriverSeat && OwnerClientId == clientId && !IsOwnedByServer)
            {
                NetworkObject.RemoveOwnership();
            }
        }

        /// <summary>Runs on the owner: the driver while someone drives, otherwise the server, which lets it roll to a stop.</summary>
        void Drive(float deltaTime)
        {
            var throttle = 0f;
            var steer = 0f;
            var driverId = m_SeatOccupants.Count > 0 ? m_SeatOccupants[TruckSeats.DriverSeat] : TruckSeats.Empty;
            var handbrake = driverId == TruckSeats.Empty;

            if (DriveLocked)
            {
                handbrake = true;
            }
            else if (driverId != TruckSeats.Empty && driverId == NetworkManager.LocalClientId && m_Input != null)
            {
                // A menu that has the cursor must not keep the truck driving.
                var drive = Cursor.lockState == CursorLockMode.Locked ? m_Input.Drive : Vector2.zero;
                throttle = drive.y;
                steer = drive.x;
                handbrake = m_Input.Handbrake;
            }

            var distance = m_Model.Step(throttle, steer, handbrake, deltaTime, out var yawDegrees);
            if (Mathf.Approximately(distance, 0f) && Mathf.Approximately(yawDegrees, 0f))
            {
                return;
            }

            var rotation = transform.rotation * Quaternion.Euler(0f, yawDegrees, 0f);
            var move = rotation * Vector3.forward * distance;

            if (IsBlocked(rotation, move))
            {
                // Bonk. No damage in the grey box; the truck just stops dead.
                m_Model.Stop();
                return;
            }

            var position = transform.position + move;
            if (TryFindGround(position, out var groundY))
            {
                position.y = groundY;
            }

            transform.SetPositionAndRotation(position, rotation);
        }

        bool IsBlocked(Quaternion rotation, Vector3 move)
        {
            var length = move.magnitude;
            if (length < 1e-5f)
            {
                return false;
            }

            var center = transform.position + rotation * TruckLayout.BodyCenter;
            var count = Physics.BoxCastNonAlloc(center, TruckLayout.BodyHalfExtents, move / length, m_Hits, rotation,
                length + k_SkinWidth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            for (var i = 0; i < count; i++)
            {
                var hit = m_Hits[i];

                // Distance 0 means the box already overlapped it at the start; let the truck drive out of it.
                if (hit.collider == null || IsOwnCollider(hit.collider) || hit.distance <= 0f)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        bool TryFindGround(Vector3 position, out float groundY)
        {
            groundY = position.y;
            var origin = position + Vector3.up * k_GroundProbeHeight;
            var count = Physics.RaycastNonAlloc(origin, Vector3.down, m_Hits, k_GroundProbeDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = m_Hits[i];

                // Don't climb onto our own bed or onto someone's head.
                if (hit.collider == null || IsOwnCollider(hit.collider) || hit.collider is CharacterController)
                {
                    continue;
                }

                if (!found || hit.point.y > groundY)
                {
                    groundY = hit.point.y;
                    found = true;
                }
            }

            return found;
        }

        bool IsOwnCollider(Collider collider) => collider.transform.IsChildOf(transform);

        /// <summary>Pins seated players to their seat and lets go of the ones who left. Runs every frame on every machine.</summary>
        void SyncRiders()
        {
            for (var seat = 0; seat < m_SeatedPlayers.Length; seat++)
            {
                var occupant = seat < m_SeatOccupants.Count ? m_SeatOccupants[seat] : TruckSeats.Empty;
                var seated = m_SeatedPlayers[seat];

                if (seated != null && (!seated.IsSpawned || seated.OwnerClientId != occupant))
                {
                    StandUp(seat, seated);
                    m_SeatedPlayers[seat] = null;
                }
                else if (seated == null && !ReferenceEquals(seated, null))
                {
                    // The player object was destroyed (they left the game).
                    m_SeatedPlayers[seat] = null;
                }

                if (m_SeatedPlayers[seat] == null && occupant != TruckSeats.Empty)
                {
                    var player = FirstPersonPlayer.ForClient(occupant);
                    if (player != null && player.IsSpawned)
                    {
                        player.Sit(m_Body.Seats[seat]);
                        m_SeatedPlayers[seat] = player;
                    }
                }
            }
        }

        void StandUp(int seat, FirstPersonPlayer player)
        {
            if (player.IsOwner)
            {
                var exit = FindExit(seat);
                player.StandUp(exit, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            }
            else
            {
                player.StandUp(player.transform.position, player.transform.rotation);
            }
        }

        /// <summary>Picks the first exit spot next to the truck that has room for a player.</summary>
        Vector3 FindExit(int seat)
        {
            var candidates = TruckLayout.ExitPositions(seat);
            foreach (var candidate in candidates)
            {
                var position = transform.TransformPoint(candidate);
                var bottom = position + Vector3.up * (k_ExitCheckRadius + 0.1f);
                var top = position + Vector3.up * 1.45f;
                if (!Physics.CheckCapsule(bottom, top, k_ExitCheckRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    return position;
                }
            }

            // Boxed in on every side: climb out on the roof of the cab and jump down.
            return transform.TransformPoint(new Vector3(0f, 2.6f, 3.1f));
        }

        void ReleaseAllRiders()
        {
            for (var seat = 0; seat < m_SeatedPlayers.Length; seat++)
            {
                var player = m_SeatedPlayers[seat];
                if (player != null)
                {
                    StandUp(seat, player);
                }

                m_SeatedPlayers[seat] = null;
            }
        }

        void OnGUI()
        {
            if (!IsSpawned)
            {
                return;
            }

            var prompt = LocalPrompt();
            if (prompt == null)
            {
                return;
            }

            CircusGame.UI.UiTheme.Apply();
            CircusGame.UI.UiTheme.BeginScaled();
            m_PromptStyle ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                richText = true,
            };

            // Size the card to the text, so short prompts don't sit in a wide empty bar.
            const float maxWidth = 760f;
            const float height = 42f;
            var width = Mathf.Min(maxWidth, m_PromptStyle.CalcSize(new GUIContent(prompt)).x + 40f);
            GUI.Box(new Rect((CircusGame.UI.UiTheme.Width - width) * 0.5f, CircusGame.UI.UiTheme.Height - height - 40f, width, height), prompt, m_PromptStyle);
        }

        /// <summary>The hint for the local player (Danish), or null when they are nowhere near the truck.</summary>
        string LocalPrompt()
        {
            var local = FirstPersonPlayer.Local;
            if (local == null)
            {
                return null;
            }

            var seat = SeatOf(local.OwnerClientId);
            if (seat == TruckSeats.DriverSeat)
            {
                return $"WASD: kør · Mellemrum: håndbremse · Hold E: stig ud · {CrateText()}";
            }

            if (seat > 0)
            {
                return $"Du sidder på ladet · Hold E: hop af · {CrateText()}";
            }

            if (local.IsSeated)
            {
                return null;
            }

            if (IsLookingAtTailgate())
            {
                return StashPrompt(local.OwnerClientId, CrateText());
            }

            var localPosition = transform.InverseTransformPoint(local.transform.position);
            if (!TruckLayout.IsInEnterRange(localPosition))
            {
                return null;
            }

            var driverFree = m_SeatOccupants.Count > 0 && m_SeatOccupants[TruckSeats.DriverSeat] == TruckSeats.Empty;
            var bedFree = false;
            for (var i = 1; i < m_SeatOccupants.Count; i++)
            {
                bedFree |= m_SeatOccupants[i] == TruckSeats.Empty;
            }

            if (TruckLayout.PrefersDriver(localPosition) ? driverFree : !bedFree && driverFree)
            {
                return "Hold E: kør lastbilen";
            }

            return bedFree ? "Hold E: hop op på ladet" : "Lastbilen er fuld";
        }

        /// <summary>"Gemt kasse: n/m pakker", rebuilt only when the count or capacity changes.</summary>
        string CrateText()
        {
            var count = StashCount;
            var capacity = StashCapacity;
            if (m_CrateText == null || m_CrateTextCount != count || m_CrateTextCapacity != capacity)
            {
                m_CrateTextCount = count;
                m_CrateTextCapacity = capacity;
                m_CrateText = $"Gemt kasse: {count}/{capacity} pakker";
            }

            return m_CrateText;
        }

        string StashPrompt(ulong clientId, string crate)
        {
            var backRoom = BackRoomNetwork.Current;
            var held = backRoom != null && backRoom.Factory != null ? backRoom.Factory.GetHeld(clientId) : NightItem.Empty;

            if (held.Kind == NightItemKind.Pack)
            {
                return StashCount < StashCapacity
                    ? $"E: læg pakken i den gemte kasse ({crate})"
                    : $"Den gemte kasse er fuld ({crate})";
            }

            if (!held.IsEmpty)
            {
                return $"Kun pakker kan ligge i den gemte kasse ({crate})";
            }

            return StashCount > 0 ? $"E: tag en pakke ({crate})" : $"Den gemte kasse er tom ({crate})";
        }
    }
}
