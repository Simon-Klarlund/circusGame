using CircusGame.UI;
using CircusGame.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Stage
{
    /// <summary>
    /// Switches between the grey-box yard and the stage builder test scene: the main menu's "Stage builder" link calls
    /// <see cref="OpenStageBuilder"/>, and a small button in the stage builder scene goes back. Added at startup by itself, so neither bootstrap needs to know about it.
    /// </summary>
    public sealed class StageSceneSwitcher : MonoBehaviour
    {
        public const string GreyboxScene = "Greybox";
        public const string StageBuilderScene = "StageBuilder";


        static StageSceneSwitcher s_Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null)
            {
                return;
            }

            var go = new GameObject("Stage scene switcher");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<StageSceneSwitcher>();
        }

        void OnGUI()
        {
            var session = SessionService.Current;
            if (session != null && session.State != SessionState.Offline)
            {
                return;
            }

            var scene = SceneManager.GetActiveScene().name;
            string target;
            string label;
            if (scene == GreyboxScene)
            {
                // The main menu has its own small "Stage builder" link now (MM-1), so nothing floats over the shot.
                return;
            }

            if (scene == StageBuilderScene)
            {
                target = GreyboxScene;
                label = "Back to the yard";
            }
            else
            {
                return;
            }

            CircusGame.UI.UiTheme.Apply();
            UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;
            if (CircusGame.UI.UiTheme.Button(new Rect((width - 220f) * 0.5f, height - 50f, 220f, 34f), label))
            {
                SwitchTo(target);
            }
        }

        /// <summary>Opens the stage builder test scene from the main menu (MM-1).</summary>
        public static void OpenStageBuilder() => SwitchTo(StageBuilderScene);

        static void SwitchTo(string scene)
        {
            // Netcode keeps its NetworkManager across scene loads by default; each scene makes its own, so drop the old one.
            var networkManager = NetworkManager.Singleton;
            if (networkManager != null && !networkManager.IsListening)
            {
                Destroy(networkManager.gameObject);
            }

            CircusGame.UI.LoadingScreen.LoadScene(scene, scene == StageBuilderScene ? "Setting up the stage" : "Driving back to the yard");
        }
    }
}
