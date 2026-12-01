using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// Adds the townsfolk (<see cref="TownsfolkNetwork"/>, the grey-box figures from <see cref="TownsfolkLevel"/>,
    /// <see cref="TownsfolkView"/> and <see cref="TownsfolkHud"/>) to any scene that has a <see cref="GameBootstrap"/>,
    /// right after the scene loads. Like the other installers it adds itself instead of editing <see cref="GameBootstrap"/>.
    /// </summary>
    public static class TownsfolkInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (TownsfolkNetwork.Current != null)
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
                Debug.LogWarning("The townsfolk found no NetworkManager, so there are none this session.");
                return;
            }

            // Borrow the grey-box material from the yard, like the easter-egg houses (null is fine: default material).
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            var material = renderer != null ? renderer.sharedMaterial : null;

            var figures = TownsfolkLevel.Build(material);

            var host = new GameObject("Townsfolk system");
            host.AddComponent<TownsfolkNetwork>().Initialize(networkManager);
            host.AddComponent<TownsfolkView>().Initialize(figures);
            host.AddComponent<TownsfolkHud>();
        }
    }
}
