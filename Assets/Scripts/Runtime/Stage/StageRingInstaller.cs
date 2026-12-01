using CircusGame.Bootstrap;
using CircusGame.Show;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Puts the stage builder into the show ring of the Greybox scene (SB-10): a 6 × 6 m stage in the middle of the
    /// ring, built between shows and played on during the act. Installs itself after the scene loads, like
    /// <c>CharacterCustomizationInstaller</c>, so <see cref="GameBootstrap"/> needn't change. The stand-alone
    /// stage builder scene keeps its own <see cref="StageBuilderBootstrap"/>.
    /// </summary>
    public static class StageRingInstaller
    {
        /// <summary>How far outside the stage's edge B still builds, in metres.</summary>
        const float k_BuildReach = 6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (StageBuildNetwork.Current != null)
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
                Debug.LogWarning("The stage in the show ring found no NetworkManager, so it is left out.");
                return;
            }

            StageGrid.Origin = ShowArena.RingCenter;
            var limits = StageLimits.Ring;
            var palette = new StagePalette(FindBaseMaterial());

            var host = new GameObject("Stage (show ring)");
            var network = host.AddComponent<StageBuildNetwork>();
            network.Initialize(networkManager, limits);
            host.AddComponent<StagePlayground>().Initialize(network);
            var world = host.AddComponent<StageBuildWorld>();
            world.Initialize(network, palette);
            var tool = host.AddComponent<StageBuilderTool>();
            tool.Initialize(network, palette, world);
            tool.BuildReach = k_BuildReach;
            host.AddComponent<StageBuilderHud>().Initialize(tool, network);
            host.AddComponent<StageAreaMarker>().Initialize(tool, palette, limits);
            host.AddComponent<StageShowBridge>().Initialize(network);
        }

        /// <summary>The grey-box base material, borrowed from the ring floor that ShowArena built.</summary>
        static Material FindBaseMaterial()
        {
            var floor = GameObject.Find("Ring floor");
            var renderer = floor != null ? floor.GetComponent<Renderer>() : null;
            return renderer != null ? renderer.sharedMaterial : null;
        }
    }
}
