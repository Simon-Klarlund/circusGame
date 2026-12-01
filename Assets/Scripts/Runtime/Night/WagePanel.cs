using System.Text;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Night
{
    /// <summary>
    /// The morning wage panel (#36, WG-7): by day it lists what each hired crew member is owed in cigarettes and how
    /// grumpy they are, on every machine. Only the host can pay: key J or the "Betal lønnen" button (the button needs
    /// a free mouse, like the phone). The server takes the cigarettes from the packs on the workbench. Placeholder IMGUI
    /// in <see cref="UiTheme"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WagePanel : MonoBehaviour
    {
        const float k_Width = 330f;
        const float k_ResultSeconds = 5f;

        InputAction m_Pay;
        string m_ResultText;
        float m_ResultUntil;

        void Awake()
        {
            m_Pay = new InputAction("PayWages", InputActionType.Button);
            m_Pay.AddBinding("<Keyboard>/j");
        }

        void OnEnable()
        {
            m_Pay.Enable();
        }

        void OnDisable()
        {
            m_Pay.Disable();
        }

        void OnDestroy()
        {
            m_Pay.Dispose();
        }

        void Update()
        {
            var network = BackRoomNetwork.Current;
            if (network == null || !network.IsAuthority || network.Factory == null || network.Factory.IsNight)
            {
                return;
            }

            if (m_Pay.WasPressedThisFrame() && UiMenus.CanOpenPanel)
            {
                Pay(network);
            }
        }

        void Pay(BackRoomNetwork network)
        {
            var result = network.RequestPayWages();
            if (result == null)
            {
                return;
            }

            var text = new StringBuilder();
            if (result.Value.Paid.Count > 0)
            {
                text.Append($"Wages paid: {result.Value.CigarettesTaken} cigarettes from the workbench.");
                UiTheme.PlayConfirm();
            }

            if (result.Value.Unpaid.Count > 0)
            {
                text.Append(text.Length > 0 ? " " : string.Empty);
                text.Append("Not enough packs on the workbench for everyone.");
                if (result.Value.Paid.Count == 0)
                {
                    UiTheme.PlayError();
                }
            }

            m_ResultText = text.ToString();
            m_ResultUntil = Time.unscaledTime + k_ResultSeconds;
        }

        void OnGUI()
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null || factory.IsNight || HudContext.Busy)
            {
                return;
            }

            // Only by the back room, where the packs are (UI-13); a fresh pay result stays until it fades.
            var showResult = Time.unscaledTime < m_ResultUntil && !string.IsNullOrEmpty(m_ResultText);
            if (!HudContext.NearBackRoom && !showResult)
            {
                return;
            }

            var wages = factory.Wages;
            var roster = factory.Roster;
            var due = wages.TotalDue(roster);
            var lines = new StringBuilder();
            var grumbles = new StringBuilder();
            var rows = 0;
            for (var i = 0; i < CrewDefinition.All.Count; i++)
            {
                var id = (CrewId)i;
                if (!roster.IsHired(id))
                {
                    continue;
                }

                lines.AppendLine(wages.StatusLine(id));
                rows++;
                var grumble = CrewWages.Grumble(id, wages.Mood(id));
                if (grumble.Length > 0)
                {
                    grumbles.AppendLine(grumble);
                    rows += 2;
                }
            }

            if (due <= 0 && !showResult && grumbles.Length == 0)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();

            var height = 90f + rows * 18f + (showResult ? 36f : 0f) + (network.IsAuthority && due > 0 ? 40f : 0f);
            var area = new Rect(16f, 150f, k_Width, height);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 8f, area.width - 24f, area.height - 16f));
            GUILayout.Label("Crew wages", UiTheme.Heading);
            GUILayout.Label(due > 0
                ? $"Wages are paid in cigarettes: {due} points owed. Good cigarettes count double."
                : "Everyone is paid today.", UiTheme.Small);
            GUILayout.Label(lines.ToString().TrimEnd(), UiTheme.Body);
            if (grumbles.Length > 0)
            {
                GUILayout.Label(grumbles.ToString().TrimEnd(), UiTheme.Small);
            }

            if (showResult)
            {
                GUILayout.Label(m_ResultText, UiTheme.Body);
            }

            if (network.IsAuthority && due > 0)
            {
                if (UiTheme.Button("Pay wages (J)", GUILayout.Height(30f)))
                {
                    Pay(network);
                }
            }
            else if (!network.IsAuthority && due > 0)
            {
                GUILayout.Label("The host pays wages with packs from the workbench.", UiTheme.Hint);
            }

            GUILayout.EndArea();
        }
    }
}
