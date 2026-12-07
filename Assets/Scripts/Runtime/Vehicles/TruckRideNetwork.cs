using System;
using CircusGame.Art;
using CircusGame.Audio;
using CircusGame.Player;
using System.Collections.Generic;
using CircusGame.Show;
using CircusGame.Travel;
using CircusGame.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Fun on the drive (AR-4, AR-4c): anyone seated in the truck cracks a beer with B, throws the empty can with a click
    /// and smokes with C. Clients only ask; the host checks the seat and <see cref="TruckRideRules"/> and sends the event
    /// to everyone, and every machine plays it (sounds, smoke, the can's flight). A can that hits the local player jolts
    /// their view. Nothing costs anything and nothing is scored. Added by <see cref="TruckCabInstaller"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckRideNetwork : MonoBehaviour
    {
        const string k_RequestMessage = "CircusGame.Vehicles.RideRequest";
        const string k_EventMessage = "CircusGame.Vehicles.RideEvent";
        const byte k_Drink = 1;
        const byte k_Throw = 2;
        const byte k_Smoke = 3;
        const float k_ThrowSpeed = 14f;
        const float k_SmokeSeconds = 6f;
        const float k_HeadHeight = 1.6f;

        static readonly Color k_CanColor = new Color(0.75f, 0.78f, 0.80f);

        readonly TruckRideRules m_Rules = new TruckRideRules();
        NetworkManager m_NetworkManager;
        InputAction m_Beer;
        InputAction m_Smoke;
        InputAction m_Throw;
        bool m_ServerHandler;
        bool m_ClientHandler;
        bool m_LocalHasCan;

        /// <summary>The B / C / click keys for the local seated player, for the seat's chip row.</summary>
        public static string RideHint { get; private set; } = TruckRideTexts.EmptyHandsHint;
        float m_HitNoticeUntil;
        GUIStyle m_HintStyle;
        readonly List<GameObject> m_Cans = new List<GameObject>();

        public void Initialize(NetworkManager networkManager)
        {
            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;

            m_Beer = new InputAction("RideBeer", InputActionType.Button, "<Keyboard>/b");
            m_Smoke = new InputAction("RideSmoke", InputActionType.Button, "<Keyboard>/c");
            m_Throw = new InputAction("RideThrow", InputActionType.Button, "<Mouse>/leftButton");
            m_Beer.Enable();
            m_Smoke.Enable();
            m_Throw.Enable();
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                Unregister();
            }

            m_Beer?.Dispose();
            m_Smoke?.Dispose();
            m_Throw?.Dispose();
        }

        static int SeatOf(ulong clientId)
        {
            var truck = TruckController.Current;
            return truck != null ? truck.SeatOf(clientId) : -1;
        }

        static bool LocalSeated(out FirstPersonPlayer local)
        {
            local = FirstPersonPlayer.Local;
            return local != null && local.IsSeated && (SeatOf(local.OwnerClientId) >= 0 || CircusGame.Show.CrewTable.IsAtSeat(local.transform.position));
        }

        void Update()
        {
            CheckCarHits();
            RideHint = m_LocalHasCan ? TruckRideTexts.CanHint : TruckRideTexts.EmptyHandsHint;
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || Cursor.lockState != CursorLockMode.Locked
                || UiMenus.AnyOpen || !LocalSeated(out var local))
            {
                return;
            }

            if (m_Smoke.WasPressedThisFrame())
            {
                Request(k_Smoke, Vector3.zero, Vector3.zero);
            }
            else if (!m_LocalHasCan && m_Beer.WasPressedThisFrame())
            {
                Request(k_Drink, Vector3.zero, Vector3.zero);
            }
            else if (m_LocalHasCan && m_Throw.WasPressedThisFrame() && local.ViewCamera != null)
            {
                var view = local.ViewCamera.transform;
                var truck = TruckController.Current;
                var carried = truck != null ? truck.transform.forward * truck.Speed : Vector3.zero;
                Request(k_Throw, view.position + view.forward * 0.6f, view.forward * k_ThrowSpeed + Vector3.up * 2f + carried);
            }
        }

        /// <summary>
        /// AR-4d: a can that reaches a traffic car honks and wobbles it, on this machine only. The traffic runs on each
        /// machine's own clock, so the host could not say where a car is for anyone else. It costs and scores nothing.
        /// </summary>
        void CheckCarHits()
        {
            for (var i = m_Cans.Count - 1; i >= 0; i--)
            {
                var can = m_Cans[i];
                if (can == null)
                {
                    m_Cans.RemoveAt(i);
                    continue;
                }

                var car = TrafficVehicle.HitBy(can.transform.position);
                if (car == null)
                {
                    continue;
                }

                car.Wobble();
                SpatialSound.PlayAt(TruckSounds.Horn, car.transform.position, 0.7f, 2f, 40f, 1.15f);
                Destroy(can);
                m_Cans.RemoveAt(i);
            }
        }

        void OnGUI()
        {
            if (!LocalSeated(out _) || UiMenus.AnyOpen)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_HintStyle ??= new GUIStyle(UiTheme.Hint) { alignment = TextAnchor.MiddleCenter };
            // The B/C keys are part of the seat's one chip row (TruckController.LocalPrompt reads RideHint), not a line here.
            if (Time.unscaledTime < m_HitNoticeUntil)
            {
                var y = UiTheme.Height - HotbarHud.ReservedHeight - 34f - 56f;
                UiTheme.Shadowed(new Rect(0f, y, UiTheme.Width, 24f), TruckRideTexts.HitByCan, m_HintStyle, 1f);
            }
        }

        void Request(byte kind, Vector3 origin, Vector3 velocity)
        {
            if (m_NetworkManager.IsServer)
            {
                ServerApply(m_NetworkManager.LocalClientId, kind, origin, velocity);
                return;
            }

            var writer = new FastBufferWriter(32, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(kind);
                writer.WriteValueSafe(origin);
                writer.WriteValueSafe(velocity);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ServerApply(ulong clientId, byte kind, Vector3 origin, Vector3 velocity)
        {
            var player = FirstPersonPlayer.ForClient(clientId);
            if (player == null || (SeatOf(clientId) < 0 && !CircusGame.Show.CrewTable.IsAtSeat(player.transform.position)))
            {
                return;
            }

            var now = Time.timeAsDouble;
            switch (kind)
            {
                case k_Drink when m_Rules.TryDrink(clientId, now):
                case k_Smoke when m_Rules.TrySmoke(clientId, now):
                    break;
                case k_Throw:
                    // The client aims, but the can must start by its seat and fly no faster than a strong arm on a fast truck.
                    if (Vector3.Distance(origin, player.transform.position + Vector3.up * k_HeadHeight) > TruckRideRules.MaxThrowReach
                        || !m_Rules.TryThrow(clientId))
                    {
                        return;
                    }

                    velocity = Vector3.ClampMagnitude(velocity, TruckRideRules.MaxThrowSpeed);
                    break;
                default:
                    return;
            }

            var writer = new FastBufferWriter(40, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(kind);
                writer.WriteValueSafe(clientId);
                writer.WriteValueSafe(origin);
                writer.WriteValueSafe(velocity);
                foreach (var id in m_NetworkManager.ConnectedClientsIds)
                {
                    if (id != NetworkManager.ServerClientId)
                    {
                        m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_EventMessage, id, writer, NetworkDelivery.ReliableSequenced);
                    }
                }
            }

            Play(kind, clientId, origin, velocity);
        }

        void ReceiveEvent(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out ulong clientId);
            reader.ReadValueSafe(out Vector3 origin);
            reader.ReadValueSafe(out Vector3 velocity);
            Play(kind, clientId, origin, velocity);
        }

        /// <summary>Runs on every machine for every request the host accepted.</summary>
        void Play(byte kind, ulong clientId, Vector3 origin, Vector3 velocity)
        {
            var isLocal = m_NetworkManager != null && clientId == m_NetworkManager.LocalClientId;
            var player = FirstPersonPlayer.ForClient(clientId);
            var head = player != null ? player.transform.position + Vector3.up * k_HeadHeight : origin;
            switch (kind)
            {
                case k_Drink:
                    m_LocalHasCan |= isLocal;
                    // A high, short door click reads as the can's tab.
                    SpatialSound.PlayAt(TruckSounds.DoorOpen, head, 0.5f, 1f, 12f, 2.6f);
                    break;
                case k_Smoke:
                    SpatialSound.PlayAt(SmokingSounds.Lighter, head, 0.7f, 1f, 12f);
                    Smoke(player);
                    break;
                case k_Throw:
                    if (isLocal)
                    {
                        m_LocalHasCan = false;
                    }

                    var can = ThrownProp.Spawn(null, origin, velocity, ThrowableKind.Bottle, clientId, OnCanHit);
                    can.name = "Thrown beer can";
                    m_Cans.Add(can.gameObject);
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", k_CanColor);
                    can.GetComponent<Renderer>().SetPropertyBlock(block);
                    break;
            }
        }

        void OnCanHit(ulong hitClientId)
        {
            var local = FirstPersonPlayer.Local;
            if (local == null || hitClientId != local.OwnerClientId)
            {
                return;
            }

            local.ShakeRoll = UnityEngine.Random.value < 0.5f ? -3f : 3f;
            SpatialSound.PlayAt(FactorySounds.WorkbenchThud, local.transform.position + Vector3.up * k_HeadHeight, 0.8f, 1f, 10f, 1.8f);
            m_HitNoticeUntil = Time.unscaledTime + 2.5f;
        }

        static void Smoke(FirstPersonPlayer player)
        {
            var art = ArtLibrary.Load();
            if (player == null || art == null)
            {
                return;
            }

            var smoke = ParticleFx.Loop("Ride smoke", player.transform, new Vector3(0f, k_HeadHeight, 0.3f), 6f, new ParticleFx.Settings
            {
                Texture = art.SmokeParticle,
                ColorA = new Color(0.92f, 0.92f, 0.95f, 0.5f),
                ColorB = new Color(0.80f, 0.82f, 0.86f, 0.35f),
                Lifetime = new Vector2(1.2f, 2f),
                Speed = new Vector2(0.2f, 0.5f),
                Size = new Vector2(0.15f, 0.3f),
                Gravity = -0.03f,
                Radius = 0.05f,
                EndSize = 3f,
            });
            if (smoke != null)
            {
                Destroy(smoke.gameObject, k_SmokeSeconds);
            }
        }

        void OnServerStarted()
        {
            m_Rules.Reset();
            m_LocalHasCan = false;
            if (!m_ServerHandler && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_RequestMessage, (sender, reader) =>
                {
                    reader.ReadValueSafe(out byte kind);
                    reader.ReadValueSafe(out Vector3 origin);
                    reader.ReadValueSafe(out Vector3 velocity);
                    ServerApply(sender, kind, origin, velocity);
                });
                m_ServerHandler = true;
            }
        }

        void OnClientStarted()
        {
            if (m_NetworkManager.IsServer)
            {
                return;
            }

            m_LocalHasCan = false;
            if (!m_ClientHandler && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_EventMessage, ReceiveEvent);
                m_ClientHandler = true;
            }
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer)
            {
                m_Rules.Forget(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            Unregister();
            m_Rules.Reset();
            m_LocalHasCan = false;
        }

        void Unregister()
        {
            var messaging = m_NetworkManager != null ? m_NetworkManager.CustomMessagingManager : null;
            if (m_ServerHandler)
            {
                m_ServerHandler = false;
                messaging?.UnregisterNamedMessageHandler(k_RequestMessage);
            }

            if (m_ClientHandler)
            {
                m_ClientHandler = false;
                messaging?.UnregisterNamedMessageHandler(k_EventMessage);
            }
        }
    }
}
