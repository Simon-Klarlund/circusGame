using System;
using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Show
{
    /// <summary>
    /// The planning bench in the prep room (SP-1, SP-2): a table with the show's paper on it. Players don't perform any more; they plan which
    /// freak does what on the 30-second timeline (<see cref="ShowPlan"/>) and the freaks play it when the host starts the show. The server
    /// owns the plan: the lanes are the hired crew with the energy their tiredness leaves them (SP-3), and players send place and remove
    /// requests as named messages, like the show shelf. Clients check the same rules first, so the board can say at once why a card won't fit.
    /// Added by <see cref="ShowShelfInstaller"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShowPlanNetwork : MonoBehaviour
    {
        const string k_RequestMessage = "CircusGame.Show.PlanRequest";
        const string k_StateMessage = "CircusGame.Show.PlanState";
        const int k_MaxMessageBytes = 4096;
        const byte k_Place = 0;
        const byte k_Remove = 1;
        const byte k_Clear = 2;

        /// <summary>Where the bench stands: the middle of the prep room, where the performers used to pick their tools.</summary>
        public static readonly Vector3 Spot = ShowArena.PrepRoomCenter + new Vector3(0.4f, 0f, 0.6f);

        public const float Reach = 1.8f;

        NetworkManager m_NetworkManager;
        InputAction m_Interact;
        bool m_OwnsInteract;
        bool m_ServerHandlerRegistered;
        bool m_ClientHandlerRegistered;
        int m_LaneKey = -1;

        /// <summary>The bench in the running scene, or null.</summary>
        public static ShowPlanNetwork Current { get; private set; }

        /// <summary>The plan. Authoritative on the server, a copy on clients. Read it; change it only through the requests.</summary>
        public ShowPlan Plan { get; private set; } = new ShowPlan(Array.Empty<(CrewId, int)>());

        public bool IsReady => m_NetworkManager != null && m_NetworkManager.IsListening;

        /// <summary>The local player stands at the bench.</summary>
        public bool LocalInReach { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
            var asset = InputSystem.actions;
            m_Interact = asset != null ? asset.FindAction("Player/Interact") : null;
            if (m_Interact == null)
            {
                m_OwnsInteract = true;
                m_Interact = new InputAction("Interact", InputActionType.Button);
                m_Interact.AddBinding("<Keyboard>/e");
            }

            m_Interact.Enable();
            BuildBench();
            gameObject.AddComponent<ShowPlanBoard>();
        }

        public void Initialize(NetworkManager networkManager)
        {
            if (m_NetworkManager != null)
            {
                return;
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

            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>True while the show runs, so the paper can't change under the freaks.</summary>
        public static bool Locked => ShowDirector.Instance != null && ShowDirector.Instance.InShow;

        /// <summary>The local player pressed E at the bench this frame (read by the board, which opens).</summary>
        public bool OpenPressed { get; private set; }

        void Update()
        {
            var local = FirstPersonPlayer.Local;
            LocalInReach = IsReady && local != null && !local.IsSeated && InReach(local.transform.position);
            OpenPressed = LocalInReach && !UiMenus.AnyOpen && Cursor.lockState == CursorLockMode.Locked && m_Interact.WasPressedThisFrame();
            if (m_NetworkManager != null && m_NetworkManager.IsServer && m_NetworkManager.IsListening && !Locked)
            {
                RefreshLanesServer();
            }
        }

        void OnGUI()
        {
            if (!LocalInReach || UiMenus.AnyOpen)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            InteractPrompt.Draw(Locked ? "The show is running" : "E: Plan the show", "Planning bench");
        }

        static bool InReach(Vector3 position)
        {
            var offset = position - Spot;
            return Mathf.Abs(offset.y) < 2f && new Vector2(offset.x, offset.z).magnitude <= Reach;
        }

        // ---------------------------------------------------------------- Requests

        /// <summary>Asks the server to put a card on the paper.</summary>
        public void RequestPlace(CrewId freak, string moveId, int start) => Send(k_Place, freak, start, moveId);

        /// <summary>Asks the server to take away the freak's card covering that second.</summary>
        public void RequestRemove(CrewId freak, int second) => Send(k_Remove, freak, second, string.Empty);

        public void RequestClear() => Send(k_Clear, CrewId.Stefan, 0, string.Empty);

        /// <summary>Why the local player can't put that card there (English), or null. Same rules as the server.</summary>
        public string Check(CrewId freak, string moveId, int start) =>
            Locked ? "The show is running." : Plan.Check(freak, moveId, start) ?? SmokeCheck(moveId);

        string SmokeCheck(string moveId)
        {
            if (moveId != ShowMoves.Smoke.Id)
            {
                return null;
            }

            var shelf = ShowShelfNetwork.Current;
            var smokes = 0;
            foreach (var placed in Plan.Moves)
            {
                smokes += placed.Move.IsSmoke ? 1 : 0;
            }

            return shelf == null || smokes >= shelf.Shelf.Count ? "Put a pack on the show shelf for every smoke card." : null;
        }

        void Send(byte op, CrewId freak, int second, string moveId)
        {
            if (!IsReady)
            {
                return;
            }

            if (m_NetworkManager.IsServer)
            {
                HandleServer(m_NetworkManager.LocalClientId, op, freak, second, moveId);
                return;
            }

            var writer = new FastBufferWriter(48, Allocator.Temp, k_MaxMessageBytes);
            using (writer)
            {
                writer.WriteValueSafe(op);
                writer.WriteValueSafe((byte)freak);
                writer.WriteValueSafe((byte)Mathf.Clamp(second, 0, 255));
                writer.WriteValueSafe(new FixedString32Bytes(moveId));
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void HandleServer(ulong clientId, byte op, CrewId freak, int second, string moveId)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            if (Locked || player == null || !InReach(player.transform.position))
            {
                return;
            }

            var changed = op == k_Place ? Check(freak, moveId, second) == null && Plan.TryPlace(freak, moveId, second, out _)
                : op == k_Remove ? Plan.RemoveAt(freak, second)
                : op == k_Clear && Plan.Moves.Count > 0;
            if (op == k_Clear)
            {
                Plan.Clear();
            }

            if (changed)
            {
                Broadcast();
            }
        }

        void ReceiveRequest(ulong senderClientId, FastBufferReader reader)
        {
            if (!m_NetworkManager.IsServer || senderClientId == NetworkManager.ServerClientId ||
                !m_NetworkManager.ConnectedClients.ContainsKey(senderClientId))
            {
                return;
            }

            reader.ReadValueSafe(out byte op);
            reader.ReadValueSafe(out byte freak);
            reader.ReadValueSafe(out byte second);
            reader.ReadValueSafe(out FixedString32Bytes moveId);
            HandleServer(senderClientId, op, (CrewId)freak, second, moveId.ToString());
        }

        // ---------------------------------------------------------------- Lanes (server)

        /// <summary>The lanes follow the hired crew and their tiredness. Cards that no longer fit fall off the paper.</summary>
        void RefreshLanesServer()
        {
            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null && backRoom.IsAuthority ? backRoom.Factory : null;
            if (factory == null)
            {
                return;
            }

            var lanes = new List<(CrewId, int)>();
            var key = 17;
            foreach (var definition in CrewDefinition.All)
            {
                var id = definition.Id;
                if (!factory.Roster.IsHired(id))
                {
                    continue;
                }

                var energy = ShowPlanTuning.EnergyFor((int)id < factory.Crew.Count ? factory.Crew[(int)id].FatigueLevel : 0f);
                lanes.Add((id, energy));
                key = key * 31 + (int)id * 128 + energy;
            }

            if (key == m_LaneKey)
            {
                return;
            }

            m_LaneKey = key;
            var old = Plan.Moves;
            var plan = new ShowPlan(lanes);
            foreach (var placed in old)
            {
                plan.TryPlace(placed.Freak, placed.Move.Id, placed.Start, out _);
            }

            Plan = plan;
            Broadcast();
        }

        // ---------------------------------------------------------------- Session and state

        void OnServerStarted()
        {
            Plan = new ShowPlan(Array.Empty<(CrewId, int)>());
            m_LaneKey = -1;
            if (!m_ServerHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_RequestMessage, ReceiveRequest);
                m_ServerHandlerRegistered = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            Plan = new ShowPlan(Array.Empty<(CrewId, int)>());
            if (!m_ClientHandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandlerRegistered = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendState(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            UnregisterHandlers();
            Plan = new ShowPlan(Array.Empty<(CrewId, int)>());
        }

        void Broadcast()
        {
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    SendState(clientId);
                }
            }
        }

        void SendState(ulong clientId)
        {
            var writer = new FastBufferWriter(256, Allocator.Temp, k_MaxMessageBytes);
            using (writer)
            {
                writer.WriteValueSafe((byte)Plan.Freaks.Count);
                foreach (var freak in Plan.Freaks)
                {
                    writer.WriteValueSafe((byte)freak);
                    writer.WriteValueSafe((byte)Plan.EnergyOf(freak));
                }

                writer.WriteValueSafe((byte)Plan.Moves.Count);
                foreach (var placed in Plan.Moves)
                {
                    writer.WriteValueSafe((byte)placed.Freak);
                    writer.WriteValueSafe((byte)placed.Start);
                    writer.WriteValueSafe(new FixedString32Bytes(placed.Move.Id));
                }

                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte laneCount);
            var lanes = new List<(CrewId, int)>(laneCount);
            for (var i = 0; i < laneCount; i++)
            {
                reader.ReadValueSafe(out byte freak);
                reader.ReadValueSafe(out byte energy);
                lanes.Add(((CrewId)freak, energy));
            }

            var plan = new ShowPlan(lanes);
            reader.ReadValueSafe(out byte moveCount);
            for (var i = 0; i < moveCount; i++)
            {
                reader.ReadValueSafe(out byte freak);
                reader.ReadValueSafe(out byte start);
                reader.ReadValueSafe(out FixedString32Bytes id);
                plan.TryPlace((CrewId)freak, id.ToString(), start, out _);
            }

            Plan = plan;
        }

        void UnregisterHandlers()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandlerRegistered)
            {
                m_ServerHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_RequestMessage);
            }

            if (m_ClientHandlerRegistered)
            {
                m_ClientHandlerRegistered = false;
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }

        // ---------------------------------------------------------------- The freaks in the ring

        /// <summary>
        /// Where a freak on the paper stands while the show runs (every machine, from the synced phase): at the ring's edge, and in the middle
        /// while one of their cards plays. Stefan is drawn by <see cref="StefanView"/>, so she is left out. False when the freak isn't on stage.
        /// </summary>
        public static bool TryGetRingSpot(CrewId freak, out Vector3 position, out float yaw)
        {
            position = default;
            yaw = 0f;
            var director = ShowDirector.Instance;
            var plan = Current != null ? Current.Plan : null;
            if (freak == CrewId.Stefan || director == null || plan == null ||
                (director.Phase != ShowPhase.Entre && director.Phase != ShowPhase.Act && director.Phase != ShowPhase.Finale))
            {
                return false;
            }

            var index = 0;
            var found = false;
            foreach (var placed in plan.Moves)
            {
                found |= placed.Freak == freak;
            }

            if (!found)
            {
                return false;
            }

            foreach (var other in plan.Freaks)
            {
                if (other == freak)
                {
                    break;
                }

                index += other == CrewId.Stefan ? 0 : 1;
            }

            var performing = director.Phase == ShowPhase.Act && plan.TryGetAt(freak, director.ActSecond, out _);
            var angle = (200f + index * 35f) * Mathf.Deg2Rad;
            var radius = performing ? 1.6f : ShowArena.RingRadius - 0.6f;
            position = ShowArena.RingCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            var toAudience = ShowArena.AudienceCenter - position;
            yaw = Mathf.Atan2(toAudience.x, toAudience.z) * Mathf.Rad2Deg;
            return true;
        }

        // ---------------------------------------------------------------- Looks

        void BuildBench()
        {
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Planning bench";
            table.transform.SetParent(transform, false);
            table.transform.position = Spot + new Vector3(0f, 0.4f, 0f);
            table.transform.localScale = new Vector3(1.4f, 0.8f, 0.8f);
            table.GetComponent<Renderer>().material.color = new Color(0.45f, 0.30f, 0.18f);

            var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Show plan paper";
            Destroy(paper.GetComponent<Collider>());
            paper.transform.SetParent(transform, false);
            paper.transform.position = Spot + new Vector3(0f, 0.81f, 0f);
            paper.transform.localScale = new Vector3(0.9f, 0.01f, 0.6f);
            paper.GetComponent<Renderer>().material.color = new Color(0.95f, 0.91f, 0.82f);
        }
    }
}
