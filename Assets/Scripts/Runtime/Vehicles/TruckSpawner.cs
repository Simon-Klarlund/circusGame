using System;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Registers the truck prefab with Netcode and spawns one truck on the server whenever a session starts.
    /// Netcode destroys it again when the session ends.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckSpawner : MonoBehaviour
    {
        NetworkManager m_NetworkManager;
        GameObject m_Prefab;
        Vector3 m_Position;
        Quaternion m_Rotation;

        /// <summary>Call once, right after adding the component and before a session starts.</summary>
        public void Initialize(NetworkManager networkManager, GameObject truckPrefab, Vector3 position, Quaternion rotation)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_Prefab = truckPrefab != null ? truckPrefab : throw new ArgumentNullException(nameof(truckPrefab));
            m_Position = position;
            m_Rotation = rotation;

            // Every machine must know the prefab before connecting, so clients can spawn the host's truck.
            m_NetworkManager.AddNetworkPrefab(m_Prefab);
            m_NetworkManager.OnServerStarted += OnServerStarted;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnServerStarted -= OnServerStarted;
            }
        }

        void OnServerStarted()
        {
            var truck = Instantiate(m_Prefab, m_Position, m_Rotation);
            truck.name = "Truck";
            truck.GetComponent<NetworkObject>().Spawn();
        }
    }
}
