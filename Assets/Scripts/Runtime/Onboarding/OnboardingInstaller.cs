using CircusGame.Bootstrap;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Onboarding
{
    /// <summary>
    /// Adds the <see cref="OnboardingHud"/> to any scene with a <see cref="GameBootstrap"/>, after the scene loads,
    /// like the intro and the phone shop, so it needs no edit in <see cref="GameBootstrap"/> or the scene. It is local
    /// only (no network object): each client reads the state the host already replicates.
    /// </summary>
    public static class OnboardingInstaller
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
                SceneManager.sceneLoaded += (_, _) => Install();
            }

            Install();
        }

        static void Install()
        {
            if (Object.FindAnyObjectByType<OnboardingHud>() != null)
            {
                return;
            }

            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null || !bootstrap.isActiveAndEnabled)
            {
                return;
            }

            new GameObject("Onboarding Hints").AddComponent<OnboardingHud>();
        }
    }
}
