using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace CircusGame.Networking
{
    /// <summary>
    /// Direct IP connection over Unity Transport (UDP). The host listens on all interfaces; clients connect to
    /// the host's LAN, Tailscale or public IP.
    /// </summary>
    public sealed class DirectIpConnection : IConnectionMethod
    {
        /// <summary>How long a client keeps trying before giving up: 10 attempts of 1 second.</summary>
        const int k_ConnectTimeoutMs = 1000;
        const int k_MaxConnectAttempts = 10;

        readonly DirectIpEndpoint m_Endpoint;

        public DirectIpConnection(DirectIpEndpoint endpoint)
        {
            m_Endpoint = endpoint;
        }

        public DirectIpEndpoint Endpoint => m_Endpoint;

        public string Description => m_Endpoint.ToString();

        public void PrepareHost(NetworkManager networkManager)
        {
            var transport = UseUnityTransport(networkManager);
            transport.SetConnectionData(true, NetworkDefaults.LoopbackAddress, m_Endpoint.Port, NetworkDefaults.ListenOnAllAddresses);
        }

        public void PrepareClient(NetworkManager networkManager)
        {
            var transport = UseUnityTransport(networkManager);
            transport.ConnectTimeoutMS = k_ConnectTimeoutMs;
            transport.MaxConnectAttempts = k_MaxConnectAttempts;
            transport.SetConnectionData(true, m_Endpoint.Address, m_Endpoint.Port);
        }

        static UnityTransport UseUnityTransport(NetworkManager networkManager)
        {
            if (!networkManager.TryGetComponent(out UnityTransport transport))
            {
                transport = networkManager.gameObject.AddComponent<UnityTransport>();
            }

            networkManager.NetworkConfig.NetworkTransport = transport;
            return transport;
        }
    }
}
