using System;
using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Travel
{
    /// <summary>
    /// Adds the road trip (<see cref="RoadTripNetwork"/>, <see cref="RoadTripHud"/> and the grey-box roads) to any scene
    /// that has a <see cref="GameBootstrap"/>, right after the scene loads, like the other installers. The roads are
    /// built far from the yard, so the Braila level is untouched. Start with <c>-noroadtrip</c> to switch the trip off
    /// (then "Forlad Braila" goes straight to the demo end).
    /// </summary>
    public static class RoadTripInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => RoadTrip.Enabled = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (RoadTripNetwork.Current != null)
            {
                return;
            }

            var bootstrap = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null || !bootstrap.isActiveAndEnabled)
            {
                return;
            }

            var networkManager = NetworkManager.Singleton != null ? NetworkManager.Singleton : UnityEngine.Object.FindAnyObjectByType<NetworkManager>();
            if (networkManager == null)
            {
                Debug.LogWarning("The road trip found no NetworkManager, so there is no road trip this session.");
                return;
            }

            foreach (var argument in Environment.GetCommandLineArgs())
            {
                if (string.Equals(argument, "-noroadtrip", StringComparison.OrdinalIgnoreCase))
                {
                    RoadTrip.Enabled = false;
                }
            }

            Debug.Log($"[RoadTrip] RoadTrip.Enabled = {RoadTrip.Enabled} (start with -noroadtrip to switch it off).");

            // Borrow the grey-box material from the yard the bootstrap built (null is fine: primitives keep the default).
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            RoadTripLevel.Build(renderer != null ? renderer.sharedMaterial : null);

            var host = new GameObject("Road Trip");
            host.AddComponent<RoadTripNetwork>().Initialize(networkManager);
            host.AddComponent<RoadTripHud>();
        }
    }
}
