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

            m_LabelStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            m_SleepStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, wordWrap = true };

            var state = cycle.State;
            var sleepers = $"{cycle.PlayersAsleep}/{cycle.PlayerCount} sover";

            if (cycle.IsAsleep)
            {
                var previous = GUI.color;
                GUI.color = k_SleepTint;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = previous;
                GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height),
                    $"Zzz… Du sover.\n{sleepers}. Natten springes over, når alle sover.\nTryk Z for at vågne.", m_SleepStyle);
            }

            var height = cycle.CanSleep ? 116f : 60f;
            var area = new Rect(Screen.width - k_Width - 12f, 12f, k_Width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 6f, area.width - 20f, area.height - 12f));

            var phase = state.IsNight ? "Nat" : "Dag";
            GUILayout.Label($"Dag {state.DayNumber} · {phase}", m_LabelStyle);

            var until = state.IsNight ? "morgen" : "nat";
            GUILayout.Label($"{DayNightClock.FormatCountdown(state.SecondsLeftInPhase)} til {until}", m_LabelStyle);

            if (cycle.CanSleep)
            {
                GUILayout.Label(sleepers, m_LabelStyle);
                var label = cycle.IsAsleep ? "Vågn op (Z)" : "Sov (Z)";
                if (GUILayout.Button(label))
                {
                    cycle.SetAsleep(!cycle.IsAsleep);
                }
            }

            GUILayout.EndArea();
        }
    }
}
