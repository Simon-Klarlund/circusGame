using CircusGame.Bootstrap;
using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Progress
{
    /// <summary>
    /// Adds the Braila progress (<see cref="BrailaProgressNetwork"/>, the <see cref="DemoEndScreen"/> and the <see cref="FinaleEndScreen"/>) to any scene
    /// that has a <see cref="GameBootstrap"/>, right after the scene loads. Like the phone shop, it installs itself
    /// instead of being added in <see cref="GameBootstrap"/>.
    /// </summary>
    public static class BrailaProgressInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (BrailaProgressNetwork.Current != null)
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
                Debug.LogWarning("The Braila progress found no NetworkManager, so there is no debt or leaving this session.");
                return;
            }

            var host = new GameObject("Braila Progress");
            host.AddComponent<BrailaProgressNetwork>().Initialize(networkManager);
            host.AddComponent<DemoEndScreen>();
            host.AddComponent<FinaleEndScreen>();
            host.AddComponent<MorningBoard>();
        }
    }
}
