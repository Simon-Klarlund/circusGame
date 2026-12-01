using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Hire
{
    /// <summary>
    /// Adds the hire scene (<see cref="HireNetwork"/>, its view and HUD) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like the other installers.
    /// </summary>
    public static class HireInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (HireNetwork.Current != null)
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
                Debug.LogWarning("The hire scene found no NetworkManager, so phones are open from the start.");
                return;
            }

            var host = new GameObject("Stefan hire");
            host.AddComponent<HireNetwork>().Initialize(networkManager);
            host.AddComponent<HireView>();
            host.AddComponent<HireHud>();
        }
    }
}
