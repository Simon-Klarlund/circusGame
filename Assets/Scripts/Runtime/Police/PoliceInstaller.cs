using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Police
{
    /// <summary>
    /// Adds the police bear, the cell and bail (<see cref="PoliceNetwork"/>, <see cref="PoliceBearView"/>,
    /// <see cref="PoliceHud"/>) and the cell's cellmates (<see cref="CellmateNetwork"/>, <see cref="CellmateHud"/>, #55) to any scene that has a <see cref="GameBootstrap"/>, right after the scene loads. Like
    /// the other installers it adds itself instead of editing <see cref="GameBootstrap"/>.
    /// </summary>
    public static class PoliceInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (PoliceNetwork.Current != null)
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
                Debug.LogWarning("The police found no NetworkManager, so there is no police bear this session.");
                return;
            }

            // The bootstrap keeps the grey-box material private; borrow it from the yard it built (null is fine: the
            // primitives then keep Unity's default material).
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            var material = renderer != null ? renderer.sharedMaterial : null;

            PoliceCellLevel.Build(material);
            CellmateFigures.Build();

            var host = new GameObject("Police");
            var police = host.AddComponent<PoliceNetwork>();
            police.Initialize(networkManager);
            host.AddComponent<PoliceBearView>().Initialize(material);
            host.AddComponent<PoliceHud>();
            host.AddComponent<CellmateNetwork>().Initialize(networkManager, police.Roster);
            host.AddComponent<CellmateHud>();
        }
    }
}
