using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Abilities
{
    /// <summary>
    /// Adds the ability system (<see cref="AbilityNetwork"/>, the hold-X <see cref="AbilityMenu"/>, the effect view and
    /// the host's dev keys) to any scene that has a <see cref="GameBootstrap"/>, right after the scene loads. Like the
    /// phone shop it installs itself instead of being added in <see cref="GameBootstrap"/>.
    /// </summary>
    public static class AbilityInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (AbilityNetwork.Current != null)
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
                Debug.LogWarning("The abilities found no NetworkManager, so there are no abilities this session.");
                return;
            }

            var host = new GameObject("Abilities");
            var network = host.AddComponent<AbilityNetwork>();
            network.Initialize(networkManager);
            host.AddComponent<AbilityMenu>().Initialize(network);
            host.AddComponent<AbilityEffectView>().Initialize(network);
            host.AddComponent<PrankEffectView>().Initialize(network);
            host.AddComponent<AbilityDevKeys>();
        }
    }
}
