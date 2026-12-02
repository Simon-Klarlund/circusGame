using CircusGame.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// Adds the truck, smoking and night factory sounds (#101) to any scene that has a <see cref="GameBootstrap"/>, right
    /// after the scene loads. Like the phone shop and character customization it installs itself instead of being added
    /// in <see cref="GameBootstrap"/>, so it doesn't conflict with other work in that file.
    /// </summary>
    public static class SoundEffectsInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Object.FindAnyObjectByType<TruckAudioDirector>() != null)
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
                Debug.LogWarning("The sound effects found no NetworkManager, so there are no truck sounds this session.");
                return;
            }

            var host = new GameObject("Sound Effects");
            host.AddComponent<TruckAudioDirector>().Initialize(networkManager);
            host.AddComponent<SmokingAudio>();
            host.AddComponent<FactoryAudio>();
            host.AddComponent<ShowMusic>();
            host.AddComponent<OpeningMoodDirector>();
            host.AddComponent<MenuMusic>();
            host.AddComponent<AmbienceAudio>();
        }
    }
}
