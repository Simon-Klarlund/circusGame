using CircusGame.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircusGame.Stage
{
    /// <summary>
    /// A small button on the main menu (only while not in a game) that switches between the grey-box yard and the
    /// stage builder test scene. Added at startup by itself, so neither bootstrap needs to know about it.
    /// </summary>
    public sealed class StageSceneSwitcher : MonoBehaviour
    {
        public const string GreyboxScene = "Greybox";
        public const string StageBuilderScene = "StageBuilder";

        const float k_ReferenceHeight = 720f;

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
                target = StageBuilderScene;
                label = "Prøv stage builderen";
            }
            else if (scene == StageBuilderScene)
            {
                target = GreyboxScene;
                label = "Tilbage til gården";
            }
            else
            {
                return;
            }

            CircusGame.UI.UiTheme.Apply();
            var scale = Mathf.Max(1f, Screen.height / k_ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;
            if (CircusGame.UI.UiTheme.Button(new Rect((width - 220f) * 0.5f, height - 50f, 220f, 34f), label))
            {
                SwitchTo(target);
            }
        }

        static void SwitchTo(string scene)
        {
            // Netcode keeps its NetworkManager across scene loads by default; each scene makes its own, so drop the old one.
            var networkManager = NetworkManager.Singleton;
            if (networkManager != null && !networkManager.IsListening)
            {
                Destroy(networkManager.gameObject);
            }

            CircusGame.UI.LoadingScreen.LoadScene(scene, scene == StageBuilderScene ? "Stiller scenen op" : "Kører tilbage til gården");
        }
    }
}
