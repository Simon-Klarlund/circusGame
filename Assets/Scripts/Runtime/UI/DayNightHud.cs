using CircusGame.DayNight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// The clock in the top-right corner (UI-14): a sun or moon, the day number, a bar for how far the phase has run and
    /// the time left in it. Hidden during road trips. At night each player can sleep (Z or the button); when everyone
    /// sleeps the night is skipped (decision Q35).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightHud : MonoBehaviour
    {
        const float k_Width = 232f;
        const float k_ClockHeight = 68f;

        static readonly Color k_MoonColor = new Color(0.70f, 0.80f, 1f);
        static readonly Color k_SleepTint = new Color(0.02f, 0.02f, 0.06f, 0.85f);

        InputAction m_Sleep;
        GUIStyle m_TitleStyle;
        GUIStyle m_PhaseStyle;
        GUIStyle m_LabelStyle;
        GUIStyle m_SleepStyle;

        void OnEnable()
        {
            // Created in code like the movement actions in FirstPersonInput, so the shared .inputactions asset stays untouched.
            m_Sleep = new InputAction("Sleep", InputActionType.Button);
            m_Sleep.AddBinding("<Keyboard>/z");
            m_Sleep.Enable();
        }

        void OnDisable()
        {
            m_Sleep?.Dispose();
            m_Sleep = null;
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            if (cycle == null || m_Sleep == null || !m_Sleep.WasPressedThisFrame())
            {
                return;
            }

            if (cycle.IsAsleep)
            {
                cycle.SetAsleep(false);
            }
            else if (cycle.CanSleep)
            {
                cycle.SetAsleep(true);
            }
        }

        void OnGUI()
        {
            var cycle = DayNightCycle.Current;
            if (cycle == null || !cycle.IsRunning || HudContext.Cinematic)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_TitleStyle ??= UiTheme.HudStyle(20, UiTheme.PrintYellow, TextAnchor.MiddleLeft, true);
            m_PhaseStyle ??= UiTheme.HudStyle(11, UiTheme.Paper, TextAnchor.MiddleRight, true);
            m_LabelStyle ??= UiTheme.HudStyle(12, UiTheme.Paper, TextAnchor.MiddleLeft);
            m_SleepStyle ??= new GUIStyle(UiTheme.Center) { fontSize = 22 };

            var state = cycle.State;
            var sleepers = $"{cycle.PlayersAsleep}/{cycle.PlayerCount} asleep";

            if (cycle.IsAsleep)
            {
                var previous = GUI.color;
                GUI.color = k_SleepTint;
                GUI.DrawTexture(new Rect(0f, 0f, UiTheme.Width, UiTheme.Height), Texture2D.whiteTexture);
                GUI.color = previous;
                GUI.Label(new Rect(0f, 0f, UiTheme.Width, UiTheme.Height),
                    $"Zzz… You are asleep.\n{sleepers}. The night is skipped when everyone sleeps.\nPress Z to wake up.", m_SleepStyle);
            }

            // A compact clock (UI-14): sun or moon, the day number, how far the phase has run and the time left.
            // Sizes are worked out here instead of by GUILayout, so nothing is cut off at any UI scale.
            var height = cycle.CanSleep ? k_ClockHeight + 52f : k_ClockHeight;
            var area = new Rect(UiTheme.Width - k_Width - 16f, 16f, k_Width, height);
            UiTheme.Panel(area);

            var night = state.IsNight;
            var accent = night ? k_MoonColor : UiTheme.PrintYellow;
            var previousColor = GUI.color;
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.35f * previousColor.a);
            GUI.DrawTexture(new Rect(area.x + 6f, area.y + 6f, 44f, 44f), UiTheme.SoftDot);
            GUI.color = new Color(accent.r, accent.g, accent.b, previousColor.a);
            GUI.DrawTexture(new Rect(area.x + 16f, area.y + 16f, 24f, 24f), UiTheme.SoftDot);
            if (night)
            {
                // A bite out of the disc turns it into a moon.
                GUI.color = new Color(0.10f, 0.11f, 0.16f, previousColor.a);
                GUI.DrawTexture(new Rect(area.x + 23f, area.y + 12f, 22f, 22f), UiTheme.SoftDot);
            }

            GUI.color = previousColor;

            var textLeft = area.x + 58f;
            var textWidth = area.xMax - textLeft - 12f;
            GUI.Label(new Rect(textLeft, area.y + 8f, textWidth, 24f), $"DAY {state.DayNumber}", m_TitleStyle);
            var contentColor = GUI.contentColor;
            GUI.contentColor = accent;
            GUI.Label(new Rect(textLeft, area.y + 8f, textWidth, 24f), night ? "NIGHT" : "DAY", m_PhaseStyle);
            GUI.contentColor = contentColor;

            UiTheme.Bar(new Rect(textLeft, area.y + 36f, textWidth, 6f), (float)state.PhaseProgress, accent);
            var until = night ? "morning" : "night";
            GUI.Label(new Rect(textLeft, area.y + 44f, textWidth, 18f),
                $"{DayNightClock.FormatCountdown(state.SecondsLeftInPhase)} until {until}", m_LabelStyle);

            if (cycle.CanSleep)
            {
                GUI.Label(new Rect(area.x + 12f, area.y + k_ClockHeight - 2f, area.width - 24f, 18f), sleepers, m_LabelStyle);
                var label = cycle.IsAsleep ? "Wake up (Z)" : "Sleep (Z)";
                if (UiTheme.Button(new Rect(area.x + 12f, area.y + k_ClockHeight + 18f, area.width - 24f, 26f), label))
                {
                    cycle.SetAsleep(!cycle.IsAsleep);
                }
            }
        }
    }
}
