using CircusGame.Bootstrap;
using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        static bool s_Subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Subscribed = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnFirstScene()
        {
            if (!s_Subscribed)
            {
                s_Subscribed = true;
                // Later scene switches (e.g. StageSceneSwitcher) need the install again.
                SceneManager.sceneLoaded += (_, _) => Install();
            }

            Install();
        }

        // Idempotent: skips when the component already exists.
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
