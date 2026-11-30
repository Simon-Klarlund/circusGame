using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Coupling
{
    /// <summary>
    /// Adds milestone 4's coupling (<see cref="RunDirector"/> and the <see cref="DayBoard"/>) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads. Like the phone shop, it installs itself instead of
    /// being added in <see cref="GameBootstrap"/>, so it doesn't conflict with other work in that file.
    /// </summary>
    public static class CouplingInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (RunDirector.Current != null)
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
                Debug.LogWarning("The run found no NetworkManager, so there is no day/night coupling this session.");
                return;
            }

            var host = new GameObject("Run Director");
            host.AddComponent<RunDirector>().Initialize(networkManager);
            host.AddComponent<DayBoard>();
        }
    }
}
