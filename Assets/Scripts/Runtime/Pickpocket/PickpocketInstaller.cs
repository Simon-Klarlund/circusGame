using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Pickpocket
{
    /// <summary>
    /// Adds the audience pickpocketing (<see cref="PickpocketNetwork"/>, <see cref="PickpocketHud"/>) to any scene that
    /// has a <see cref="GameBootstrap"/>, right after the scene loads. Like the other installers it adds itself instead
    /// of editing <see cref="GameBootstrap"/>.
    /// </summary>
    public static class PickpocketInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (PickpocketNetwork.Current != null)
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
                Debug.LogWarning("Pickpocketing found no NetworkManager, so it is off this session.");
                return;
            }

            var host = new GameObject("Pickpocket");
            host.AddComponent<PickpocketNetwork>().Initialize(networkManager);
            host.AddComponent<PickpocketHud>();
        }
    }
}
