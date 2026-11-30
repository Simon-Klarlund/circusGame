using CircusGame.Bootstrap;
using CircusGame.Networking;
using CircusGame.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Entry point of the stage builder test scene (<c>StageBuilder.unity</c>). Works like <c>GameBootstrap</c>
    /// (network manager, session, host/join menu) but builds the stage yard and the builder instead of the
    /// grey-box yard. It is its own scene so it doesn't collide with the show and night work in <c>Greybox.unity</c>;
    /// the builder can move into the real tent later.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class StageBuilderBootstrap : MonoBehaviour
    {
        [Tooltip("Prefab with NetworkObject, OwnerNetworkTransform and FirstPersonPlayer.")]
        [SerializeField] GameObject m_PlayerPrefab;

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
                Debug.LogError($"{nameof(StageBuilderBootstrap)} needs a player prefab (Assets/Prefabs/NetworkPlayer.prefab).", this);
                enabled = false;
                return;
            }

            StageGrid.Origin = Vector3.zero;
            var palette = new StagePalette(m_GreyboxMaterial);
            StageYard.Build(palette, StageLimits.Default);
            PlaceOverviewCamera();

            m_NetworkManager = CreateNetworkManager(m_PlayerPrefab);
            m_Session = new SessionService(m_NetworkManager, NetworkDefaults.MaxPlayers, StageYard.SpawnCenter);
            m_Session.Changed += OnSessionChanged;

            m_Menu = gameObject.AddComponent<ConnectionMenu>();
            m_Menu.Initialize(m_Session, m_DefaultPort);

            var network = gameObject.AddComponent<StageBuildNetwork>();
            network.Initialize(m_NetworkManager);
            gameObject.AddComponent<StagePlayground>().Initialize(network);
            var world = gameObject.AddComponent<StageBuildWorld>();
            world.Initialize(network, palette);
            var tool = gameObject.AddComponent<StageBuilderTool>();
            tool.Initialize(network, palette, world);
            gameObject.AddComponent<StageBuilderHud>().Initialize(tool, network);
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

            // The network manager belongs to this scene; don't let it outlive it.
            if (m_NetworkManager != null)
            {
                Destroy(m_NetworkManager.gameObject);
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

        // Same setup as GameBootstrap.CreateNetworkManager. Kept as a copy for now because GameBootstrap is being
        // changed by several open PRs; fold the two together once they have landed.
        static NetworkManager CreateNetworkManager(GameObject playerPrefab)
        {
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
                EnableSceneManagement = false,
            };

            go.SetActive(true);
            return networkManager;
        }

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
            camera.transform.position = StageYard.OverviewCameraPosition;
            camera.transform.LookAt(StageYard.OverviewCameraTarget);
        }
    }
}
