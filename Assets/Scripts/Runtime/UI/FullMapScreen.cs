using CircusGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// The full-screen map (#497), opened and closed with M (Esc also closes). Draws <see cref="TownMapPanel"/> over the whole
    /// screen; pins and the waypoint live in <see cref="MapState"/> and are local to each player. Does not open during
    /// cinematics or while another panel owns the mouse.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FullMapScreen : MonoBehaviour
    {
        const float k_Margin = 40f;

        static FullMapScreen s_Instance;

        readonly TownMapPanel m_Panel = new TownMapPanel(500f);
        InputAction m_Toggle;
        InputAction m_Close;
        bool m_Open;
        bool m_UnlockedCursor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null || Application.isBatchMode)
            {
                return;
            }

            var host = new GameObject("FullMapScreen");
            DontDestroyOnLoad(host);
            s_Instance = host.AddComponent<FullMapScreen>();
        }

        void Awake()
        {
            m_Toggle = new InputAction("Map", InputActionType.Button, "<Keyboard>/m");
            m_Close = new InputAction("MapClose", InputActionType.Button, "<Keyboard>/escape");
            m_Toggle.Enable();
            m_Close.Enable();
        }

        void OnDestroy()
        {
            SetOpen(false);
            m_Toggle.Dispose();
            m_Close.Dispose();
        }

        void Update()
        {
            if (m_Open)
            {
                if (FirstPersonPlayer.Local == null || HudContext.Cinematic || m_Toggle.WasPressedThisFrame() || m_Close.WasPressedThisFrame())
                {
                    SetOpen(false);
                }

                return;
            }

            if (FirstPersonPlayer.Local != null && m_Toggle.WasPressedThisFrame() && Cursor.lockState == CursorLockMode.Locked &&
                !UiMenus.AnyOpen && UiMenus.CanOpenPanel && !HudContext.Cinematic)
            {
                SetOpen(true);
            }
        }

        void SetOpen(bool open)
        {
            if (open == m_Open)
            {
                return;
            }

            m_Open = open;
            UiMenus.MapOpen = open;
            if (open)
            {
                m_Panel.Reset();
                UiTheme.PlayOpen();
                UiMenus.FreeCursor();
                m_UnlockedCursor = true;
            }
            else
            {
                UiTheme.PlayClose();
                if (m_UnlockedCursor)
                {
                    m_UnlockedCursor = false;
                    UiMenus.RelockCursor();
                }
            }
        }

        void OnGUI()
        {
            if (!m_Open)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            GUI.depth = -6;
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0f, 0f, UiTheme.Width, UiTheme.Height), Texture2D.whiteTexture);
            GUI.color = previous;

            GUI.Label(new Rect(k_Margin, 14f, 400f, 30f), "Map of Braila", UiTheme.Heading);
            var area = new Rect(k_Margin, 50f, UiTheme.Width - k_Margin * 2f, UiTheme.Height - 50f - 96f);
            m_Panel.Draw(area);
            m_Panel.DrawToolbar(new Rect(area.x, area.yMax + 8f, Mathf.Min(area.width, 520f), 30f));
            UiTheme.KeyHints(UiTheme.Width * 0.5f, UiTheme.Height - 8f, UiTheme.Width - 80f,
                "Wheel: Zoom · Drag: Move · Click place: Waypoint · Click ground: Pin · Right-click: Waypoint · M: Close");
        }
    }
}
