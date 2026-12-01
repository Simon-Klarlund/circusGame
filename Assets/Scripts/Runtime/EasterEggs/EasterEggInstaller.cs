using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// Adds the easter-egg houses (<see cref="EasterEggNetwork"/>, the three grey-box houses, <see cref="EasterEggView"/>
    /// and <see cref="EasterEggHud"/>) to any scene that has a <see cref="GameBootstrap"/>, right after the scene loads.
    /// Like the other installers it adds itself instead of editing <see cref="GameBootstrap"/>.
    /// </summary>
    public static class EasterEggInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (EasterEggNetwork.Current != null)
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
                Debug.LogWarning("The easter-egg houses found no NetworkManager, so there are none this session.");
                return;
            }

            // The bootstrap keeps the grey-box material private; borrow it from the yard it built (null is fine: the
            // primitives then keep Unity's default material).
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            var material = renderer != null ? renderer.sharedMaterial : null;

            var level = EasterEggLevel.Build(material);

            var host = new GameObject("Easter eggs");
            host.AddComponent<EasterEggNetwork>().Initialize(networkManager);
            host.AddComponent<EasterEggView>().Initialize(level);
            host.AddComponent<EasterEggHud>();
        }
    }
}
