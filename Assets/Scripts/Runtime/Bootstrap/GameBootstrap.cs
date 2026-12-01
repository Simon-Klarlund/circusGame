using CircusGame.DayNight;
using CircusGame.Economy;
using CircusGame.Networking;
using CircusGame.Night;
using CircusGame.Show;
using CircusGame.UI;
using CircusGame.Vehicles;
using CircusGame.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace CircusGame.Bootstrap
{
    /// <summary>
    /// Entry point of the Greybox scene. Builds the grey-box level and the show ring (milestone 2), creates the
    /// <see cref="NetworkManager"/> with Unity Transport, and shows the host/join menu.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Tooltip("Prefab with NetworkObject, OwnerNetworkTransform and FirstPersonPlayer.")]
        [SerializeField] GameObject m_PlayerPrefab;

        [Tooltip("Prefab with NetworkObject, OwnerNetworkTransform and TruckController (Assets/Prefabs/Truck.prefab).")]
        [SerializeField] GameObject m_TruckPrefab;

        [Tooltip("URP Lit material that the grey-box geometry is tinted from.")]
        [SerializeField] Material m_GreyboxMaterial;

        [SerializeField] ushort m_DefaultPort = NetworkDefaults.Port;

        NetworkManager m_NetworkManager;
        SessionService m_Session;
        SessionState m_LastSessionState = SessionState.Offline;
        ConnectionMenu m_Menu;

        void Awake()
        {
            if (m_PlayerPrefab == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)} needs a player prefab (Assets/Prefabs/NetworkPlayer.prefab).", this);
                enabled = false;
                return;
            }

            GreyboxLevel.Build(m_GreyboxMaterial);
            gameObject.AddComponent<ShowWorld>().Initialize(m_GreyboxMaterial);
            PlaceOverviewCamera();

            m_NetworkManager = CreateNetworkManager(m_PlayerPrefab);
            m_Session = new SessionService(m_NetworkManager, NetworkDefaults.MaxPlayers, GreyboxLevel.SpawnCenter);
            m_Session.Changed += OnSessionChanged;

            if (m_TruckPrefab != null)
            {
                gameObject.AddComponent<TruckSpawner>().Initialize(m_NetworkManager, m_TruckPrefab, GreyboxLevel.TruckPosition, GreyboxLevel.TruckRotation);
            }
            else
            {
                Debug.LogWarning($"{nameof(GameBootstrap)} has no truck prefab, so there is no truck to drive.", this);
            }

            m_Menu = gameObject.AddComponent<ConnectionMenu>();
            m_Menu.Initialize(m_Session, m_DefaultPort);

            gameObject.AddComponent<DayNightCycle>().Initialize(m_NetworkManager);
            gameObject.AddComponent<DayNightHud>();

            gameObject.AddComponent<SharedWalletNetwork>().Initialize(m_NetworkManager);
            gameObject.AddComponent<WalletHud>();
            NightFactoryInstaller.Install(gameObject, m_NetworkManager, m_GreyboxMaterial);
        }

        void Start()
        {
            if (m_Session == null)
            {
                return;
            }

            var options = LaunchOptions.Parse(System.Environment.GetCommandLineArgs());
            var port = options.Port ?? m_DefaultPort;
            m_Menu.SetFields(options.JoinAddress, port);

            if (options.Host)
            {
                m_Session.Host(new DirectIpConnection(new DirectIpEndpoint(NetworkDefaults.LoopbackAddress, port)));
            }
            else if (options.Join)
            {
                if (DirectIpEndpoint.TryParse(options.JoinAddress, port, out var endpoint, out var error))
                {
                    m_Session.Join(new DirectIpConnection(endpoint));
                }
                else
                {
                    Debug.LogWarning($"-join: {error}");
                }
            }
        }

        void OnDestroy()
        {
            if (m_Session != null)
            {
                m_Session.Changed -= OnSessionChanged;
                m_Session.Dispose();
                m_Session = null;
            }
        }

        void OnSessionChanged()
        {
            // Only on the step back to the menu: Changed also fires for player list updates while already offline
            // or in a game, and moving the camera then would rip it off the local player.
            var state = m_Session.State;
            if (state == SessionState.Offline && m_LastSessionState != SessionState.Offline)
            {
                PlaceOverviewCamera();
            }

            m_LastSessionState = state;
        }

        /// <summary>Builds the NetworkManager and transport every bootstrap scene uses (also <c>StageBuilderBootstrap</c>).</summary>
        internal static NetworkManager CreateNetworkManager(GameObject playerPrefab)
        {
            // Build it inactive so the config is in place before NetworkManager.Awake/OnEnable run.
            var go = new GameObject("NetworkManager");
            go.SetActive(false);

            var transport = go.AddComponent<UnityTransport>();
            var networkManager = go.AddComponent<NetworkManager>();
            networkManager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                NetworkTopology = NetworkTopologyTypes.ClientServer,
                PlayerPrefab = playerPrefab,
                ConnectionApproval = true,
                TickRate = 30,
                // Everyone already runs the same single scene, and nothing in it is networked, so scene syncing is off.
                // Turn it on when the game gets several scenes or in-scene NetworkObjects.
                EnableSceneManagement = false,
            };

            go.SetActive(true);
            return networkManager;
        }

        /// <summary>Puts the menu camera back at the overview spot (also after leaving a game).</summary>
        static void PlaceOverviewCamera()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            camera.transform.SetParent(null, true);
            camera.transform.position = GreyboxLevel.OverviewCameraPosition;
            camera.transform.LookAt(GreyboxLevel.OverviewCameraTarget);
        }
    }
}
