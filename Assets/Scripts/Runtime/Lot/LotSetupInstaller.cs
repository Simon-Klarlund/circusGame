using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// Adds the lot setup (<see cref="LotSetupNetwork"/>, its view, interactor and HUD) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like the other installers, so it needs no edit in
    /// <see cref="GameBootstrap"/> or the scene.
    /// </summary>
    public static class LotSetupInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (LotSetupNetwork.Current != null)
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
                Debug.LogWarning("The lot setup found no NetworkManager, so the circus always starts fully set up.");
                return;
            }

            // The bootstrap keeps the grey-box material private; borrow it from the yard it built (null is fine).
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            var material = renderer != null ? renderer.sharedMaterial : null;

            var host = new GameObject("Lot setup");
            host.AddComponent<LotSetupNetwork>().Initialize(networkManager);
            host.AddComponent<LotSetupView>().Initialize(material);
            host.AddComponent<LotSetupInteractor>();
            host.AddComponent<LotSetupHud>();
            host.AddComponent<CaravanView>();
            host.AddComponent<TentRaiseFx>();
        }
    }
}
