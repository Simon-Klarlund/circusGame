using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Police
{
    /// <summary>
    /// The jailed player's side of the cellmates (#55): shows "E: talk to ..." while facing one, sends the talk to the
    /// host when E is pressed, and shows the answer. A cellmate also says hello a moment after the cell door shuts
    /// (FG-6); that line is picked on this machine only, because only the prisoner hears it. Placeholder IMGUI in the
    /// shared <see cref="UiTheme"/>; it only reads input, the roster and positions, and the host decides everything.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CellmateHud : MonoBehaviour
    {
        const float k_Width = 520f;

        readonly System.Random m_Random = new System.Random();

        InputAction m_Interact;
        bool m_OwnsInteract;
        bool m_Hooked; // the network is added in the same frame, so the event is hooked on the first Update
        bool m_WasJailed;
        float m_GreetAt = -1f;
        bool m_Facing;
        Cellmate m_Faced;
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

            var network = CellmateNetwork.Current;
            if (network != null)
            {
                network.Message -= ShowLine;
            }
        }

        void Update()
        {
            var network = CellmateNetwork.Current;
            var police = PoliceNetwork.Current;
            if (network == null || police == null)
            {
                m_Facing = false;
                return;
            }

            if (!m_Hooked)
            {
                network.Message += ShowLine;
                m_Hooked = true;
            }

            var local = FirstPersonPlayer.Local;
            var jailed = network.IsReady && local != null && police.LocalIsJailed;
            if (jailed && !m_WasJailed)
            {
                m_GreetAt = Time.unscaledTime + CellmateTuning.GreetingDelaySeconds;
            }
            else if (!jailed)
            {
                m_GreetAt = -1f;
            }

            m_WasJailed = jailed;
            if (m_GreetAt >= 0f && Time.unscaledTime >= m_GreetAt)
            {
                m_GreetAt = -1f;
                ShowLine(CellmateTexts.Greeting(m_Random));
            }

            m_Facing = jailed && CellmateRules.TryFindFacing(PoliceCellLevel.ToCell(local.transform.position), local.transform.eulerAngles.y, out m_Faced);
            if (m_Facing && m_Interact.WasPressedThisFrame() && Cursor.lockState == CursorLockMode.Locked && !UiMenus.OwnsCursor)
            {
                network.RequestTalk(m_Faced);
            }
        }

        void ShowLine(string line)
        {
            m_Line = line;
            m_LineUntil = Time.unscaledTime + CellmateTuning.MessageSeconds;
        }

        void OnGUI()
        {
            var showLine = !string.IsNullOrEmpty(m_Line) && Time.unscaledTime < m_LineUntil;
            if (!m_Facing && !showLine)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Center ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };

            if (showLine)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height * 0.66f, k_Width, 60f);
                UiTheme.Panel(area);
                GUI.Label(area, m_Line, m_Center);
            }

            if (m_Facing)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height * 0.52f, k_Width, 30f);
                GUI.Label(area, $"<b>{CellmateTexts.Name(m_Faced)}</b>", m_Center);
                UiTheme.KeyHints(UiTheme.Width * 0.5f, UiTheme.Height * 0.52f + 56f, k_Width, CellmateTexts.Prompt(m_Faced));
            }
        }
    }
}
