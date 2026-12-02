using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Adds <see cref="TruckCabNetwork"/> to any scene with a <see cref="GameBootstrap"/> after it loads (AR-4), like the
    /// other installers.
    /// </summary>
    public static class TruckCabInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (TruckCabNetwork.Current != null)
            {
                return;
            }

            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            var networkManager = NetworkManager.Singleton != null ? NetworkManager.Singleton : Object.FindAnyObjectByType<NetworkManager>();
            if (bootstrap == null || !bootstrap.isActiveAndEnabled || networkManager == null)
            {
                return;
            }

            var host = new GameObject("Truck cab");
            host.AddComponent<TruckCabNetwork>().Initialize(networkManager);
            host.AddComponent<TruckRideNetwork>().Initialize(networkManager);
        }
    }
}
