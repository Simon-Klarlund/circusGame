using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Adds the show shelf's network sync (<see cref="ShowShelfNetwork"/>) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like the phone shop. It installs itself instead of being
    /// added in <see cref="GameBootstrap"/>, so it doesn't conflict with other work in that file. The shelf's grey-box
    /// look is added by <see cref="ShowWorld"/>, which has the material.
    /// </summary>
    public static class ShowShelfInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (ShowShelfNetwork.Current != null)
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
                Debug.LogWarning("The show shelf found no NetworkManager, so there is no show shelf this session.");
                return;
            }

            var host = new GameObject("Show Shelf");
            host.AddComponent<ShowShelfNetwork>().Initialize(networkManager);
            new GameObject("Show Plan").AddComponent<ShowPlanNetwork>().Initialize(networkManager);
        }
    }
}
