using CircusGame.DayNight;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Small IMGUI panel in the top-right corner with the day number, the phase and the time left in it.
    /// At night the host gets a button to sleep through the rest of the night (decision Q35).
    /// Placeholder until the real HUD is designed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightHud : MonoBehaviour
    {
        const float k_Width = 230f;

        GUIStyle m_LabelStyle;

        void OnGUI()
        {
            var cycle = DayNightCycle.Current;
            if (cycle == null || !cycle.IsRunning)
            {
                return;
            }

            m_LabelStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };

            var state = cycle.State;
            var height = cycle.CanSkipNight ? 96f : 60f;
            var area = new Rect(Screen.width - k_Width - 12f, 12f, k_Width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 6f, area.width - 20f, area.height - 12f));

            var phase = state.IsNight ? "Nat" : "Dag";
            GUILayout.Label($"Dag {state.DayNumber} · {phase}", m_LabelStyle);

            var until = state.IsNight ? "morgen" : "nat";
            GUILayout.Label($"{DayNightClock.FormatCountdown(state.SecondsLeftInPhase)} til {until}", m_LabelStyle);

            if (cycle.CanSkipNight && GUILayout.Button("Sov og spring natten over"))
            {
                cycle.TrySkipNight();
            }

            GUILayout.EndArea();
        }
    }
}
