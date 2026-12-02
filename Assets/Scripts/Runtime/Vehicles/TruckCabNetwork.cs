using System;
using CircusGame.Player;
using CircusGame.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// The truck's seats on the drive (AR-4, HUD-1): the passenger turns the radio (R) and rolls the windows (T), and every
    /// seated player sees only the controls for their own seat. The host owns the <see cref="TruckCab"/> and sends it as
    /// one byte; clients only send "radio" or "windows", and the host checks they sit in the passenger seat.
    /// <see cref="TruckCabView"/>, which it puts on the truck, plays and draws it. Added by <see cref="TruckCabInstaller"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckCabNetwork : MonoBehaviour
    {
        const string k_StateMessage = "CircusGame.Vehicles.CabState";
        const string k_RequestMessage = "CircusGame.Vehicles.CabRequest";
        const byte k_Radio = 1;
        const byte k_Windows = 2;
        const float k_NoticeSeconds = 2.5f;

        readonly TruckCab m_Cab = new TruckCab();
        NetworkManager m_NetworkManager;
        InputAction m_Radio;
        InputAction m_Windows;
        bool m_ServerHandler;
        bool m_ClientHandler;
        string m_Notice;
        float m_NoticeUntil;
        GUIStyle m_HintStyle;

        public static TruckCabNetwork Current { get; private set; }

        public TruckCab Cab => m_Cab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public void Initialize(NetworkManager networkManager)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            Current = this;
            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnClientConnectedCallback += OnClientConnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;

            m_Radio = new InputAction("CabRadio", InputActionType.Button, "<Keyboard>/r");
            m_Windows = new InputAction("CabWindows", InputActionType.Button, "<Keyboard>/t");
            m_Radio.Enable();
            m_Windows.Enable();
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
                Unregister();
            }

            m_Radio?.Dispose();
            m_Windows?.Dispose();
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>The local player's seat in the truck, or -1.</summary>
        static int LocalSeat()
        {
            var local = FirstPersonPlayer.Local;
            var truck = TruckController.Current;
            return local != null && local.IsSeated && truck != null ? truck.SeatOf(local.OwnerClientId) : -1;
        }

        void Update()
        {
            var truck = TruckController.Current;
            if (truck != null && truck.IsSpawned && !truck.TryGetComponent<TruckCabView>(out _))
            {
                truck.gameObject.AddComponent<TruckCabView>();
            }

            if (m_NetworkManager == null || !m_NetworkManager.IsListening || Cursor.lockState != CursorLockMode.Locked
                || !TruckCab.CanControl(LocalSeat()))
            {
                return;
            }

            if (m_Radio.WasPressedThisFrame())
            {
                Request(k_Radio);
            }
            else if (m_Windows.WasPressedThisFrame())
            {
                Request(k_Windows);
            }
        }

        void OnGUI()
        {
            var seat = LocalSeat();
            if (seat < 0 || UiMenus.AnyOpen)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_HintStyle ??= new GUIStyle(UiTheme.Hint) { alignment = TextAnchor.MiddleCenter };
            var y = UiTheme.Height - HotbarHud.ReservedHeight - 34f;
            var hint = seat == TruckSeats.DriverSeat ? TruckCabTexts.DriverHint : TruckCab.CanControl(seat) ? TruckCabTexts.PassengerHint : null;
            if (hint != null)
            {
                UiTheme.Shadowed(new Rect(0f, y, UiTheme.Width, 24f), hint, m_HintStyle, 1f);
            }

            if (!string.IsNullOrEmpty(m_Notice) && Time.unscaledTime < m_NoticeUntil)
            {
                UiTheme.Shadowed(new Rect(0f, y - 28f, UiTheme.Width, 24f), m_Notice, m_HintStyle, 1f);
            }
        }

        void Request(byte request)
        {
            if (m_NetworkManager.IsServer)
            {
                ServerApply(m_NetworkManager.LocalClientId, request);
                return;
            }

            var writer = new FastBufferWriter(1, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(request);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_RequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ServerApply(ulong clientId, byte request)
        {
            var truck = TruckController.Current;
            if (truck == null || !TruckCab.CanControl(truck.SeatOf(clientId)))
            {
                return;
            }

            if (request == k_Radio)
            {
                m_Cab.NextChannel();
            }
            else if (request == k_Windows)
            {
                m_Cab.ToggleWindows();
            }
            else
            {
                return;
            }

            Changed(request);
            foreach (var id in m_NetworkManager.ConnectedClientsIds)
            {
                if (id != NetworkManager.ServerClientId)
                {
                    SendTo(id);
                }
            }
        }

        void Changed(byte request)
        {
            m_Notice = request == k_Radio ? TruckCabTexts.ChannelName(m_Cab.Channel) : TruckCabTexts.Windows(m_Cab.WindowsUp);
            m_NoticeUntil = Time.unscaledTime + k_NoticeSeconds;
        }

        void SendTo(ulong clientId)
        {
            var writer = new FastBufferWriter(1, Allocator.Temp);
            using (writer)
            {
                writer.WriteValueSafe(m_Cab.Packed);
                m_NetworkManager.CustomMessagingManager.SendNamedMessage(k_StateMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        void ReceiveState(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            reader.ReadValueSafe(out byte packed);
            var channel = m_Cab.Channel;
            m_Cab.Unpack(packed);
            Changed(m_Cab.Channel != channel ? k_Radio : k_Windows);
        }

        void OnServerStarted()
        {
            m_Cab.Reset();
            if (!m_ServerHandler && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_RequestMessage, (sender, reader) =>
                {
                    reader.ReadValueSafe(out byte request);
                    ServerApply(sender, request);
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

            m_Cab.Reset();
            if (!m_ClientHandler && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_StateMessage, ReceiveState);
                m_ClientHandler = true;
            }
        }

        void OnClientConnected(ulong clientId)
        {
            if (m_NetworkManager.IsServer && clientId != NetworkManager.ServerClientId)
            {
                SendTo(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            Unregister();
            m_Cab.Reset();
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
                messaging?.UnregisterNamedMessageHandler(k_StateMessage);
            }
        }
    }
}
