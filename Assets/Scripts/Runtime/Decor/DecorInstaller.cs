using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Decor
{
    /// <summary>
    /// Adds the lot's decor (<see cref="DecorNetwork"/>, its view and the local builder) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like <c>LotSetupInstaller</c>, so it needs no edit in
    /// <see cref="GameBootstrap"/> or the scene.
    /// </summary>
    public static class DecorInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (DecorNetwork.Current != null)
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
                Debug.LogWarning("The lot decor found no NetworkManager, so nothing can be built.");
                return;
            }

            // Borrow the grey-box material from the yard the bootstrap built (null is fine: the material guard repairs empty slots).
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            DecorModels.SetBase(renderer != null ? renderer.sharedMaterial : null);

            var host = new GameObject("Lot decor");
            host.AddComponent<DecorNetwork>().Initialize(networkManager);
            host.AddComponent<DecorView>();
            host.AddComponent<DecorBuilder>();
        }
    }
}
