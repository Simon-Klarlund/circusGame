using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.PreShow
{
    /// <summary>
    /// Adds the pre-show (<see cref="PreShowNetwork"/>, its view, interactor and HUD) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like the other installers.
    /// </summary>
    public static class PreShowInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (PreShowNetwork.Current != null)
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
                return;
            }

            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            var material = renderer != null ? renderer.sharedMaterial : null;

            var host = new GameObject("Pre-show");
            host.AddComponent<PreShowNetwork>().Initialize(networkManager);
            host.AddComponent<PreShowView>().Initialize(material);
            host.AddComponent<PreShowQueueView>();
            host.AddComponent<PreShowInteractor>();
            host.AddComponent<PreShowHud>();
        }
    }
}
