using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Coupling
{
    /// <summary>
    /// Adds the phone's marketing (<see cref="MarketingNetwork"/>) to any scene that has a <see cref="GameBootstrap"/>,
    /// right after the scene loads, like <c>PhoneShopInstaller</c>. The phone pages read it through <see cref="MarketingNetwork.Current"/>.
    /// </summary>
    public static class MarketingInstaller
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
                SceneManager.sceneLoaded += (_, _) => Install();
            }

            Install();
        }

        // Idempotent: skips when the component already exists.
        static void Install()
        {
            if (MarketingNetwork.Current != null)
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
                Debug.LogWarning("The marketing found no NetworkManager, so there are no promotions this session.");
                return;
            }

            var host = new GameObject("Marketing");
            host.AddComponent<MarketingNetwork>().Initialize(networkManager);
        }
    }
}
