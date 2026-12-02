using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Lobby
{
    /// <summary>
    /// Adds the pre-game lobby (<see cref="LobbyNetwork"/> and <see cref="LobbyScreen"/>) to any scene that has a
    /// <see cref="GameBootstrap"/>, right after the scene loads, like the other installers, so it needs no edit in
    /// <see cref="GameBootstrap"/> or the scene.
    /// </summary>
    public static class LobbyInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (LobbyNetwork.Current != null)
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
                Debug.LogWarning("The lobby found no NetworkManager, so sessions start without a lobby.");
                return;
            }

            var host = new GameObject("Lobby");
            host.AddComponent<LobbyNetwork>().Initialize(networkManager);
            host.AddComponent<LobbyScreen>();
            host.AddComponent<MenuCameraDrift>();
            host.AddComponent<MenuCursor>();
        }
    }
}
