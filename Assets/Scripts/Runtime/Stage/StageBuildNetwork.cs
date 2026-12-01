using System;
using System.Collections.Generic;
using CircusGame.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Shares the stage layout between players. The server owns the layout: clients ask to place or remove parts,
    /// the server checks the rules (<see cref="StageLayout"/>) and tells everyone what changed. The server also
    /// runs <see cref="StageStability"/> with the players' positions and topples structures that tip too far.
    /// Like the day/night cycle this uses named messages, so it needs no NetworkObject in the scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageBuildNetwork : MonoBehaviour
    {
        const string k_PlaceMessage = "CircusGame.Stage.Place";
        const string k_RemoveMessage = "CircusGame.Stage.Remove";
        const string k_SnapshotMessage = "CircusGame.Stage.Snapshot";
        const string k_AddedMessage = "CircusGame.Stage.Added";
        const string k_RemovedMessage = "CircusGame.Stage.Removed";
        const string k_RejectedMessage = "CircusGame.Stage.Rejected";

        const int k_PartBytes = sizeof(int) * 4 + 4;
        const float k_AnalyzeInterval = 0.2f;

        // The builder tool's ray reach (StageBuilderTool.k_Reach) plus a little slack for lag and the eye-height offset.
        const float k_ServerReach = 14f + 2f;
        const float k_EyeHeight = 1.7f;

        [Tooltip("How long a structure may lean too far before it falls (seconds). A guess.")]
        [SerializeField] float m_ToppleGraceSeconds = 0.6f;

        StageLayout m_Layout = new StageLayout(StageLimits.Default);
        readonly List<Vector3> m_PlayerFeet = new List<Vector3>();
        readonly Dictionary<int, float> m_LeaningSince = new Dictionary<int, float>();
        readonly List<int> m_KeysSeen = new List<int>();
        readonly List<int> m_StaleKeys = new List<int>();
        List<StageStructure> m_Structures = new List<StageStructure>();
        NetworkManager m_NetworkManager;
        float m_NextAnalyze;
        bool m_ServerHandlersRegistered;
        bool m_ClientHandlersRegistered;

        /// <summary>The builder network in the running scene.</summary>
        public static StageBuildNetwork Current { get; private set; }

        public StageLayout Layout => m_Layout;

        /// <summary>The latest stability report, refreshed a few times a second on every machine.</summary>
        public IReadOnlyList<StageStructure> Structures => m_Structures;

        public bool IsRunning => m_NetworkManager != null && m_NetworkManager.IsListening;

        public bool IsServer => IsRunning && m_NetworkManager.IsServer;

        /// <summary>Raised on every machine when a part is placed.</summary>
        public event Action<StagePart> PartAdded;

        /// <summary>Raised on every machine just before parts are dropped from <see cref="Layout"/>.</summary>
        public event Action<IReadOnlyList<int>, RemovalReason, Vector2> PartsRemoving;

        /// <summary>Raised when the whole layout was replaced (joined a game, left it, or the host cleared the stage).</summary>
        public event Action LayoutReset;

        /// <summary>Raised on the machine whose request was refused.</summary>
        public event Action<PlacementError> Rejected;

        /// <summary>Server only: raised when a structure topples, before its parts leave the layout.</summary>
        public event Action<StageStructure> ServerStructureToppled;

        /// <summary>
        /// When this returns true, building, removing and clearing are refused (for example while a show runs,
        /// SB-10). Checked on the server for every request and on clients for the preview. Null = never locked.
        /// </summary>
        public Func<bool> LockedQuery { get; set; }

        /// <summary>An extra placement rule for this stage, such as a reserved spot (SB-10). Null = none.</summary>
        public Func<StagePart, PlacementError> ExtraRule { get; set; }

        public bool IsLocked => LockedQuery != null && LockedQuery();

        /// <summary>The full placement check: the layout's rules, the lock and the extra rule.</summary>
        public PlacementError Validate(StagePart candidate)
        {
            if (IsLocked)
            {
                return PlacementError.Locked;
            }

            var error = m_Layout.Validate(candidate);
            if (error == PlacementError.None && ExtraRule != null)
            {
                error = ExtraRule(candidate);
            }

            return error;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        public void Initialize(NetworkManager networkManager, StageLimits limits = null)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            if (limits != null)
            {
                m_Layout = new StageLayout(limits);
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnClientConnectedCallback += OnClientConnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandlers();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            if (!IsRunning || Time.time < m_NextAnalyze)
            {
                return;
            }

            m_NextAnalyze = Time.time + k_AnalyzeInterval;
            m_PlayerFeet.Clear();
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null)
                {
                    m_PlayerFeet.Add(StageGrid.ToLocal(player.transform.position));
                }
            }

            m_Structures = StageStability.Analyze(m_Layout, m_PlayerFeet);
            if (m_NetworkManager.IsServer)
            {
                ServerTopple();
            }
        }

        /// <summary>Asks to place a part. The server decides; the result comes back as <see cref="PartAdded"/> or <see cref="Rejected"/>.</summary>
        public void RequestPlace(StagePart candidate)
        {
            if (!IsRunning)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                ServerPlace(m_NetworkManager.LocalClientId, candidate);
                return;
            }

            var writer = new FastBufferWriter(k_PartBytes, Allocator.Temp);
            using (writer)
            {
                WritePart(ref writer, candidate);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_PlaceMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Asks to take a part down. Whatever it held up falls with it.</summary>
        public void RequestRemove(int partId)
        {
            if (!IsRunning)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                ServerRemove(partId);
                return;
            }

            var writer = new FastBufferWriter(sizeof(int), Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(partId);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RemoveMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Host only: empties the stage for everyone.</summary>
        public void ServerClearAll()
        {
            if (!IsServer || IsLocked)
            {
                return;
            }

            m_Layout.Clear();
            ClearStability();
            LayoutReset?.Invoke();
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                SendSnapshotTo(clientId);
            }
        }

        void ClearStability()
        {
            m_LeaningSince.Clear();
            m_Structures = new List<StageStructure>();
        }

        void ServerPlace(ulong senderClientId, StagePart candidate)
        {
            // Same checks as the builder's preview: the lock, the layout's rules and the extra rule.
            var error = Validate(candidate.WithId(0));
            var placed = default(StagePart);
            if (error == PlacementError.None)
            {
                error = m_Layout.TryPlace(candidate, out placed);
            }

            if (error != PlacementError.None)
            {
                if (senderClientId == m_NetworkManager.LocalClientId)
                {
                    Rejected?.Invoke(error);
                }
                else
                {
                    SendRejected(senderClientId, error);
                }

                return;
            }

            PartAdded?.Invoke(placed);
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId)
                {
                    continue;
                }

                var writer = new FastBufferWriter(k_PartBytes, Allocator.Temp);
                using (writer)
                {
                    WritePart(ref writer, placed);
                    m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_AddedMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        void ServerRemove(int partId)
        {
            if (IsLocked || !m_Layout.TryGet(partId, out _))
            {
                return;
            }

            // Tell everyone before the parts leave the layout, so views still know what they were.
            var removed = m_Layout.PreviewRemoval(partId);
            if (removed.Count > 1)
            {
                // The first one was taken down on purpose; the rest fall because nothing holds them up any more.
                ServerBroadcastRemoval(new List<int> { removed[0] }, RemovalReason.Removed, Vector2.zero);
                ServerBroadcastRemoval(removed.GetRange(1, removed.Count - 1), RemovalReason.Fell, Vector2.zero);
            }
            else
            {
                ServerBroadcastRemoval(removed, RemovalReason.Removed, Vector2.zero);
            }
        }

        void ServerTopple()
        {
            m_KeysSeen.Clear();
            var brokeEarly = false;
            foreach (var structure in m_Structures)
            {
                if (!structure.WillTopple)
                {
                    continue;
                }

                m_KeysSeen.Add(structure.Key);
                if (!m_LeaningSince.TryGetValue(structure.Key, out var since))
                {
                    m_LeaningSince[structure.Key] = Time.time;
                    continue;
                }

                if (Time.time - since < m_ToppleGraceSeconds)
                {
                    continue;
                }

                m_LeaningSince.Remove(structure.Key);
                ServerStructureToppled?.Invoke(structure);
                ServerBroadcastRemoval(structure.PartIds, RemovalReason.Toppled, structure.LeanDirection);

                // Anything another structure was resting on the toppled one now falls too.
                var unsupported = m_Layout.FindUnsupported();
                if (unsupported.Count > 0)
                {
                    ServerBroadcastRemoval(unsupported, RemovalReason.Fell, Vector2.zero);
                }

                // The report is stale now; the next analysis picks up the rest.
                m_NextAnalyze = 0f;
                brokeEarly = true;
                break;
            }

            // Structures after the first topple were never added to m_KeysSeen, so don't forget them yet.
            if (brokeEarly)
            {
                return;
            }

            // Forget structures that stopped leaning (someone climbed down in time).
            m_StaleKeys.Clear();
            foreach (var key in m_LeaningSince.Keys)
            {
                if (!m_KeysSeen.Contains(key))
                {
                    m_StaleKeys.Add(key);
                }
            }

            foreach (var key in m_StaleKeys)
            {
                m_LeaningSince.Remove(key);
            }
        }

        void ServerBroadcastRemoval(IReadOnlyList<int> ids, RemovalReason reason, Vector2 direction)
        {
            if (ids.Count == 0)
            {
                return;
            }

            ApplyRemoval(ids, reason, direction);
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId)
                {
                    continue;
                }

                var writer = new FastBufferWriter(16 + ids.Count * sizeof(int), Allocator.Temp);
                using (writer)
                {
                    writer.WriteValueSafe((byte)reason);
                    writer.WriteValueSafe(direction.x);
                    writer.WriteValueSafe(direction.y);
                    writer.WriteValueSafe(ids.Count);
                    foreach (var id in ids)
                    {
                        writer.WriteValueSafe(id);
                    }

                    var delivery = writer.Length > 1000 ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.ReliableSequenced;
                    m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RemovedMessage, clientId, writer, delivery);
                }
            }
        }

        void ApplyRemoval(IReadOnlyList<int> ids, RemovalReason reason, Vector2 direction)
        {
            PartsRemoving?.Invoke(ids, reason, direction);
            foreach (var id in ids)
            {
                m_Layout.Remove(id);
            }
        }

        void SendRejected(ulong clientId, PlacementError error)
        {
            var writer = new FastBufferWriter(1, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe((byte)error);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RejectedMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void SendSnapshotTo(ulong clientId)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                return;
            }

            var writer = new FastBufferWriter(sizeof(int) + m_Layout.Count * k_PartBytes, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Layout.Count);
                foreach (var part in m_Layout.Parts)
                {
                    WritePart(ref writer, part);
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_SnapshotMessage, clientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        void OnServerStarted()
        {
            ResetLayout();
            if (!m_ServerHandlersRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_PlaceMessage, ReceivePlace);
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_RemoveMessage, ReceiveRemove);
                m_ServerHandlersRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            ResetLayout();
            if (!m_ClientHandlersRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                var messaging = m_NetworkManager.CustomMessagingManager;
                messaging.RegisterNamedMessageHandler(k_SnapshotMessage, ReceiveSnapshot);
                messaging.RegisterNamedMessageHandler(k_AddedMessage, ReceiveAdded);
                messaging.RegisterNamedMessageHandler(k_RemovedMessage, ReceiveRemoved);
                messaging.RegisterNamedMessageHandler(k_RejectedMessage, ReceiveRejected);
                m_ClientHandlersRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer)
            {
                SendSnapshotTo(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            ResetLayout();
        }

        void ResetLayout()
        {
            m_Layout.Clear();
            ClearStability();
            LayoutReset?.Invoke();
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlersRegistered)
            {
                m_ServerHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_PlaceMessage);
                messaging?.UnregisterNamedMessageHandler(k_RemoveMessage);
            }

            if (m_ClientHandlersRegistered)
            {
                m_ClientHandlersRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_SnapshotMessage);
                messaging?.UnregisterNamedMessageHandler(k_AddedMessage);
                messaging?.UnregisterNamedMessageHandler(k_RemovedMessage);
                messaging?.UnregisterNamedMessageHandler(k_RejectedMessage);
            }
        }

        void ReceivePlace(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer)
            {
                return;
            }

            var part = ReadPart(ref reader);

            // part.Box looks the kind up in the catalog, so a crafted byte outside it must be refused before the reach check.
            if (!StagePartCatalog.IsKnown(part.Kind))
            {
                SendRejected(senderClientId, PlacementError.UnknownPart);
                return;
            }

            if (!IsWithinReach(senderClientId, part.Box))
            {
                return;
            }

            ServerPlace(senderClientId, part);
        }

        void ReceiveRemove(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out int partId);
            if (!m_Layout.TryGet(partId, out var target) || !IsWithinReach(senderClientId, target.Box))
            {
                return;
            }

            ServerRemove(partId);
        }

        /// <summary>Server: true when the sender's player is close enough to <paramref name="box"/> to have built or removed it.</summary>
        bool IsWithinReach(ulong senderClientId, GridBox box)
        {
            var sender = FirstPersonPlayer.ForClient(senderClientId);
            if (sender == null)
            {
                return false;
            }

            var bounds = new Bounds();
            bounds.SetMinMax(
                new Vector3(box.Min.x, box.Min.y, box.Min.z) * GridBox.MetersPerHalfUnit,
                new Vector3(box.Max.x, box.Max.y, box.Max.z) * GridBox.MetersPerHalfUnit);
            var eye = sender.transform.position + Vector3.up * k_EyeHeight;
            return bounds.SqrDistance(eye) <= k_ServerReach * k_ServerReach;
        }

        void ReceiveSnapshot(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            m_Layout.Clear();
            ClearStability();
            reader.ReadValueSafe(out int count);
            for (var i = 0; i < count; i++)
            {
                m_Layout.Put(ReadPart(ref reader));
            }

            LayoutReset?.Invoke();
        }

        void ReceiveAdded(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            var part = ReadPart(ref reader);
            m_Layout.Put(part);
            PartAdded?.Invoke(part);
        }

        void ReceiveRemoved(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out byte reason);
            reader.ReadValueSafe(out float x);
            reader.ReadValueSafe(out float z);
            reader.ReadValueSafe(out int count);
            var ids = new List<int>(count);
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out int id);
                ids.Add(id);
            }

            ApplyRemoval(ids, (RemovalReason)reason, new Vector2(x, z));
        }

        void ReceiveRejected(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out byte error);
            Rejected?.Invoke((PlacementError)error);
        }

        static void WritePart(ref FastBufferWriter writer, StagePart part)
        {
            writer.WriteValueSafe(part.Id);
            writer.WriteValueSafe((byte)part.Kind);
            writer.WriteValueSafe(part.Cell.x);
            writer.WriteValueSafe(part.Cell.y);
            writer.WriteValueSafe(part.Cell.z);
            writer.WriteValueSafe(part.Rotation);
            writer.WriteValueSafe(part.Length);
            writer.WriteValueSafe(part.Color);
        }

        static StagePart ReadPart(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out int x);
            reader.ReadValueSafe(out int y);
            reader.ReadValueSafe(out int z);
            reader.ReadValueSafe(out byte rotation);
            reader.ReadValueSafe(out byte length);
            reader.ReadValueSafe(out byte color);
            return new StagePart(id, (StagePartKind)kind, new Vector3Int(x, y, z), rotation, length, color);
        }
    }
}
