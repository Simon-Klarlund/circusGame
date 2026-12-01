using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Adds the truck styling and cargo area (#79: <see cref="TruckStyleDirector"/> and <see cref="TruckCargoNetwork"/>) to
    /// any scene that has a <see cref="GameBootstrap"/>, right after the scene loads. Like the phone shop it installs itself
    /// instead of being added in <see cref="GameBootstrap"/>.
    /// </summary>
    public static class TruckStyleInstaller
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
            if (TruckCargoNetwork.Current != null)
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
                Debug.LogWarning("The truck styling found no NetworkManager, so there is no cargo area this session.");
                return;
            }

            var host = new GameObject("Truck Style");
            host.AddComponent<TruckCargoNetwork>().Initialize(networkManager);
            host.AddComponent<TruckStyleDirector>();
        }
    }
}
