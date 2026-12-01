using CircusGame.Bootstrap;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Adds the wizard-dust look (<see cref="WizardEffectView"/>) to any scene that has a <see cref="GameBootstrap"/>, right
    /// after the scene loads, like the other installers. It needs no NetworkManager: everything it draws comes from
    /// <see cref="ShowParticipant"/>'s replicated state.
    /// </summary>
    public static class WizardEffectInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Object.FindAnyObjectByType<WizardEffectView>() != null)
            {
                return;
            }

            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null || !bootstrap.isActiveAndEnabled)
            {
                return;
            }

            new GameObject("Wizard Dust Effects").AddComponent<WizardEffectView>();
        }
    }
}
