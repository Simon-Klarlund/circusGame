using CircusGame.DayNight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// Small IMGUI panel in the top-right corner with the day number, the phase and the time left in it.
    /// At night each player can sleep (Z or the button); when everyone sleeps the night is skipped (decision Q35).
    /// Placeholder until the real HUD and a bed to sleep in are designed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightHud : MonoBehaviour
    {
        const float k_Width = 240f;

        static readonly Color k_SleepTint = new Color(0.02f, 0.02f, 0.06f, 0.85f);

        InputAction m_Sleep;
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
            if (cycle == null || !cycle.IsRunning)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_LabelStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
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

            var height = cycle.CanSleep ? 124f : 64f;
            var area = new Rect(UiTheme.Width - k_Width - 12f, 12f, k_Width, height);
            UiTheme.Panel(area);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 7f, area.width - 24f, area.height - 14f));

            var phase = state.IsNight ? "Night" : "Day";
            var heading = UiTheme.Heading;
            var previousColor = GUI.contentColor;
            // Night reads cold blue, day warm yellow (the heading style itself is tobacco yellow).
            GUI.contentColor = state.IsNight ? new Color(0.70f, 0.80f, 1f) : Color.white;
            GUILayout.Label($"Day {state.DayNumber} · {phase}", heading);
            GUI.contentColor = previousColor;

            var until = state.IsNight ? "morning" : "night";
            GUILayout.Label($"{DayNightClock.FormatCountdown(state.SecondsLeftInPhase)} until {until}", m_LabelStyle);

            if (cycle.CanSleep)
            {
                GUILayout.Label(sleepers, m_LabelStyle);
                var label = cycle.IsAsleep ? "Wake up (Z)" : "Sleep (Z)";
                if (UiTheme.Button(label))
                {
                    cycle.SetAsleep(!cycle.IsAsleep);
                }
            }

            GUILayout.EndArea();
        }
    }
}
