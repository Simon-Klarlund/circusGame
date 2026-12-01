using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// The local player's side of the townsfolk: shows the name and "E: talk" next to a townsperson by day, sends the
    /// talk to the host when E is pressed there, and shows the answer. Placeholder IMGUI in the shared
    /// <see cref="UiTheme"/>, like <c>EasterEggHud</c>. It only reads input and positions; the host decides everything.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownsfolkHud : MonoBehaviour
    {
        const float k_Width = 560f;

        InputAction m_Interact;
        bool m_OwnsInteract;
        bool m_Hooked; // the network is added in the same frame, so the event is hooked on the first Update
        bool m_Near;
        Townsperson m_NearNpc;
        string m_Line;
        float m_LineUntil;
        GUIStyle m_Center;

        void Awake()
        {
            var asset = InputSystem.actions;
            m_Interact = asset != null ? asset.FindAction("Player/Interact") : null;
            if (m_Interact == null)
            {
                m_OwnsInteract = true;
                m_Interact = new InputAction("Interact", InputActionType.Button);
                m_Interact.AddBinding("<Keyboard>/e");
                m_Interact.AddBinding("<Gamepad>/buttonNorth");
            }

            m_Interact.Enable();
        }

        void OnDestroy()
        {
            if (m_OwnsInteract)
            {
                m_Interact?.Dispose();
            }

            var network = TownsfolkNetwork.Current;
            if (network != null)
            {
                network.Message -= OnMessage;
            }
        }

        void Update()
        {
            var network = TownsfolkNetwork.Current;
            if (network == null)
            {
                m_Near = false;
                return;
            }

            if (!m_Hooked)
            {
                network.Message += OnMessage;
                m_Hooked = true;
            }

            var local = FirstPersonPlayer.Local;
            m_Near = network.IsReady && local != null && TownsfolkView.AreOut
                && TownsfolkLocations.TryFindNear(local.transform.position, TownsfolkTuning.TalkRadius, out m_NearNpc);

            if (m_Near && m_Interact.WasPressedThisFrame() && Cursor.lockState == CursorLockMode.Locked && !UiMenus.OwnsCursor)
            {
                network.RequestTalk(m_NearNpc);
            }
        }

        void OnMessage(string line)
        {
            m_Line = line;
            m_LineUntil = Time.unscaledTime + TownsfolkTuning.MessageSeconds;
        }

        void OnGUI()
        {
            var showLine = !string.IsNullOrEmpty(m_Line) && Time.unscaledTime < m_LineUntil;
            if (!m_Near && !showLine)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Center ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };

            if (showLine)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height * 0.62f, k_Width, 80f);
                UiTheme.Panel(area);
                GUI.Label(area, m_Line, m_Center);
            }

            if (m_Near)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height * 0.52f, k_Width, 30f);
                GUI.Label(area, $"<b>{TownsfolkTexts.Name(m_NearNpc)}</b>", m_Center);
                UiTheme.KeyHints(UiTheme.Width * 0.5f, UiTheme.Height * 0.52f + 56f, k_Width, TownsfolkTexts.Prompt);
            }
        }
    }
}
