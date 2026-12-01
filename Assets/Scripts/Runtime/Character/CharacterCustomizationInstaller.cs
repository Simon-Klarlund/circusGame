using CircusGame.Bootstrap;
using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Character
{
    /// <summary>
    /// Adds character customization (<see cref="CharacterAppearanceNetwork"/>, the AD3 <see cref="SicknessDirector"/>
    /// and the <see cref="WardrobeMenu"/>) to
    /// any scene that has a <see cref="GameBootstrap"/>, right after the scene loads.
    /// It installs itself instead of being added in <see cref="GameBootstrap"/> so it doesn't conflict with the
    /// other milestone work that edits that file at the same time; it can move into the bootstrap later.
    /// </summary>
    public static class CharacterCustomizationInstaller
    {
        static bool s_Subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Subscribed = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnFirstScene()
        {
            if (!s_Subscribed)
            {
                s_Subscribed = true;
                // Later scene switches (e.g. StageSceneSwitcher) need the install again.
                SceneManager.sceneLoaded += (_, _) => Install();
            }

            Install();
        }

        // Idempotent: skips when the component already exists.
        static void Install()
        {
            if (CharacterAppearanceNetwork.Current != null)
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
                Debug.LogWarning("Character customization found no NetworkManager, so players keep the default look.");
                return;
            }

            var host = new GameObject("Character Customization");
            var appearance = host.AddComponent<CharacterAppearanceNetwork>();
            appearance.Initialize(networkManager);
            host.AddComponent<SicknessDirector>().Initialize(networkManager, appearance);
            host.AddComponent<WardrobeMenu>();
            host.AddComponent<FirstPersonHands>();
        }
    }
}
