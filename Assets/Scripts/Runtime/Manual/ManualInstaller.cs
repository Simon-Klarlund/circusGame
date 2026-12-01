using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Manual
{
    /// <summary>
    /// Adds Viorel's manual (<see cref="ManualNetwork"/> and <see cref="ManualScreen"/>) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like the other installers.
    /// </summary>
    public static class ManualInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (ManualNetwork.Current != null)
            {
                return;
            }

            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null || !bootstrap.isActiveAndEnabled)
            {
                return;
            }

            var networkManager = NetworkManager.Singleton != null ? NetworkManager.Singleton : Object.FindAnyObjectByType<NetworkManager>();
            if (networkManager == null)
            {
                Debug.LogWarning("Viorel's manual found no NetworkManager, so there is no glovebox book this session.");
                return;
            }

            var host = new GameObject("Viorel's manual");
            host.AddComponent<ManualNetwork>().Initialize(networkManager);
            host.AddComponent<ManualScreen>();
        }
    }
}
