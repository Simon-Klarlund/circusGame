using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Adds the show replay and highlight reel (<see cref="ShowReplayNetwork"/> and <see cref="ShowReplayView"/>, #20, #21) to
    /// any scene that has a <see cref="GameBootstrap"/>, right after the scene loads, like the other installers, so
    /// <see cref="GameBootstrap"/> and the scene stay untouched.
    /// </summary>
    public static class ShowReplayInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (ShowReplayNetwork.Current != null)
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
                Debug.LogWarning("The show replay found no NetworkManager, so there is no replay this session.");
                return;
            }

            // Borrow the grey-box material from the yard the bootstrap built (null is fine: primitives keep the default).
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;

            var host = new GameObject("Show Replay");
            host.AddComponent<ShowReplayNetwork>().Initialize(networkManager);
            host.AddComponent<ShowReplayView>().Initialize(renderer != null ? renderer.sharedMaterial : null);
        }
    }
}
