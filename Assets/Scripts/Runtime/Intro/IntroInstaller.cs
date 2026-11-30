using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Intro
{
    /// <summary>
    /// Adds the first-day intro (<see cref="IntroNetwork"/> and <see cref="IntroHud"/>) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like <c>PhoneShopInstaller</c>, so it needs no
    /// edit in <see cref="GameBootstrap"/> or the scene.
    /// </summary>
    public static class IntroInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (IntroNetwork.Current != null)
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
                Debug.LogWarning("The intro found no NetworkManager, so there is no intro this session.");
                return;
            }

            var host = new GameObject("Intro");
            host.AddComponent<IntroNetwork>().Initialize(networkManager);
            host.AddComponent<IntroHud>();
        }
    }
}
