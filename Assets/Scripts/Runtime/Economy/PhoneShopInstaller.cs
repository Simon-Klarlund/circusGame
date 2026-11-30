using CircusGame.Bootstrap;
using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Economy
{
    /// <summary>
    /// Adds the phone shop (<see cref="PhoneShopNetwork"/> and every player's <see cref="PhoneMenu"/>) to any scene
    /// that has a <see cref="GameBootstrap"/>, right after the scene loads. Like the character customization, it
    /// installs itself instead of being added in <see cref="GameBootstrap"/>, so it doesn't conflict with other work
    /// in that file.
    /// </summary>
    public static class PhoneShopInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (PhoneShopNetwork.Current != null)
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
                Debug.LogWarning("The phone shop found no NetworkManager, so there is no shop this session.");
                return;
            }

            var host = new GameObject("Phone Shop");
            host.AddComponent<PhoneShopNetwork>().Initialize(networkManager);
            host.AddComponent<PhoneMenu>();
        }
    }
}
