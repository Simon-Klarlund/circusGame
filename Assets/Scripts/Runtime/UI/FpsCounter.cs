using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// Small frame-rate readout at the top centre, under the hype bar, toggled with F3 or the key left of 1 (playtest: occasional stutter). Besides the average
    /// FPS it shows the slowest frame of the last second and how many garbage collections ran in it, because a short
    /// stutter barely moves the average but shows up as a long worst frame, often together with a GC.
    /// Installs itself at startup and survives scene changes, so every scene has it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FpsCounter : MonoBehaviour
    {
        const float k_Window = 1f;

        static FpsCounter s_Instance;

        InputAction m_Toggle;
        bool m_Visible = true;
        float m_WindowTime;
        int m_WindowFrames;
        float m_WindowWorst;
        int m_GcAtWindowStart;
        string m_Text = string.Empty;
        Color m_Color = Color.white;
        GUIStyle m_Style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null)
            {
                return;
            }

            var go = new GameObject("FPS counter");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<FpsCounter>();
        }

        void OnEnable()
        {
            m_Toggle = new InputAction("ToggleFps", InputActionType.Button);
            m_Toggle.AddBinding("<Keyboard>/f3");

            // The key left of 1 (½ on a Danish keyboard), for keyboards without an F-row.
            m_Toggle.AddBinding("<Keyboard>/backquote");
            m_Toggle.Enable();
            m_GcAtWindowStart = System.GC.CollectionCount(0);
        }

        void OnDisable()
        {
            m_Toggle?.Dispose();
            m_Toggle = null;
        }

        void Update()
        {
            if (m_Toggle != null && m_Toggle.WasPressedThisFrame())
            {
                m_Visible = !m_Visible;
            }

            // Unscaled, so a paused or slowed game still reports real frame times.
            var frame = Time.unscaledDeltaTime;
            m_WindowTime += frame;
            m_WindowFrames++;
            m_WindowWorst = Mathf.Max(m_WindowWorst, frame);

            if (m_WindowTime < k_Window)
            {
                return;
            }

            // Strings are only built once a second, so the counter itself adds almost no garbage.
            var fps = m_WindowFrames / m_WindowTime;
            var gcCount = System.GC.CollectionCount(0);
            var collections = gcCount - m_GcAtWindowStart;
            m_Text = $"{fps:0} FPS · værste {m_WindowWorst * 1000f:0} ms" + (collections > 0 ? $" · GC {collections}" : string.Empty);
            m_Color = fps >= 55f && m_WindowWorst < 0.05f ? new Color(0.6f, 1f, 0.6f)
                : fps >= 30f ? new Color(1f, 0.85f, 0.4f)
                : new Color(1f, 0.45f, 0.4f);

            m_WindowTime = 0f;
            m_WindowFrames = 0;
            m_WindowWorst = 0f;
            m_GcAtWindowStart = gcCount;
        }

        void OnGUI()
        {
            if (!m_Visible || string.IsNullOrEmpty(m_Text))
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };

            var rect = new Rect((UiTheme.Width - 260f) * 0.5f, 52f, 260f, 22f);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), m_Text, m_Style);
            GUI.color = m_Color;
            GUI.Label(rect, m_Text, m_Style);
            GUI.color = previous;
        }
    }
}
