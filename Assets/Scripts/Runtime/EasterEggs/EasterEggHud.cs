using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// The local player's side of the easter-egg houses: shows "E: bank på" by a door, sends the knock to the host when
    /// E is pressed there, and shows the answer. Placeholder IMGUI in the shared <see cref="UiTheme"/>. It only reads
    /// input and positions; the host decides everything.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EasterEggHud : MonoBehaviour
    {
        const float k_Width = 520f;

        InputAction m_Interact;
        bool m_OwnsInteract;
        bool m_Hooked; // the network is added in the same frame, so the event is hooked on the first Update
        bool m_Near;
        EasterEggHouse m_NearHouse;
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

            var network = EasterEggNetwork.Current;
            if (network != null)
            {
                network.Message -= OnMessage;
            }
        }

        void Update()
        {
            var network = EasterEggNetwork.Current;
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
            m_Near = network.IsReady && local != null
                && EasterEggLocations.TryFindHouse(local.transform.position, EasterEggTuning.KnockRadius, out m_NearHouse);

            if (m_Near && m_Interact.WasPressedThisFrame() && Cursor.lockState == CursorLockMode.Locked && !UiMenus.OwnsCursor)
            {
                network.RequestKnock(m_NearHouse);
            }
        }

        void OnMessage(string line)
        {
            m_Line = line;
            m_LineUntil = Time.unscaledTime + EasterEggTuning.MessageSeconds;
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
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height * 0.62f, k_Width, 60f);
                UiTheme.Panel(area);
                GUI.Label(area, m_Line, m_Center);
            }

            if (m_Near)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height * 0.52f, k_Width, 30f);
                GUI.Label(area, $"<b>{EasterEggLines.Name(m_NearHouse)}</b>", m_Center);
                UiTheme.KeyHints(UiTheme.Width * 0.5f, UiTheme.Height * 0.52f + 56f, k_Width, EasterEggLines.Prompt(m_NearHouse));
            }
        }
    }
}
