using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>Placeholder IMGUI panel for the stage builder: what is selected, the keys, and why a part can't go somewhere.</summary>
    [DisallowMultipleComponent]
    public sealed class StageBuilderHud : MonoBehaviour
    {
        const float k_Width = 330f;

        StageBuilderTool m_Tool;
        StageBuildNetwork m_Network;
        GUIStyle m_Label;
        GUIStyle m_Warning;
        GUIStyle m_Crosshair;
        Texture2D m_Swatch;

        public void Initialize(StageBuilderTool tool, StageBuildNetwork network)
        {
            m_Tool = tool;
            m_Network = network;
        }

        void OnDestroy()
        {
            if (m_Swatch != null)
            {
                Destroy(m_Swatch);
            }
        }

        void OnGUI()
        {
            if (m_Tool == null || m_Network == null || !m_Network.IsRunning || m_Network.IsLocked || !m_Tool.NearStage)
            {
                return;
            }

            CircusGame.UI.UiTheme.Apply();
            EnsureStyles();
            UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;

            if (m_Tool.HasStatus)
            {
                GUI.Label(new Rect(0f, height * 0.5f + 30f, width, 30f), m_Tool.Status, m_Warning);
            }

            if (!m_Tool.IsActive)
            {
                // Bottom of the notices zone, above the hotbar (#475) instead of over the bag slots.
                var notices = UiTheme.Hud.Notices;
                GUI.Box(new Rect(notices.X, notices.Bottom - 30f, 220f, 30f), GUIContent.none);
                GUI.Label(new Rect(notices.X + 10f, notices.Bottom - 26f, 200f, 24f), "Press B to build the stage", m_Label);
                return;
            }

            GUI.Label(new Rect(width * 0.5f - 10f, height * 0.5f - 12f, 20f, 24f), "+", m_Crosshair);

            var definition = StagePartCatalog.Get(m_Tool.SelectedKind);
            const float panelHeight = 256f;
            var area = new Rect(12f, height - panelHeight - 12f, k_Width, panelHeight);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 6f, area.width - 20f, area.height - 12f));
            GUILayout.Label("<b>Stage builder</b>  (B to stop)", m_Label);
            GUILayout.Label($"Part: {((int)m_Tool.SelectedKind + 1) % 10}. {definition.Name}   (1–0 / scroll)", m_Label);
            GUILayout.Label(definition.Hint, m_Label);
            if (definition.CanStretch)
            {
                GUILayout.Label($"Length: {m_Tool.Length} of {definition.MaxLength}   (Q / E)", m_Label);
            }

            GUILayout.Label($"Rotate: {m_Tool.Rotation * StageGrid.DegreesPerStep:0}°   (R = 90°, T = 15°)", m_Label);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Colour:   (C)", m_Label, GUILayout.Width(90f));
            var previous = GUI.color;
            GUI.color = StagePalette.ColorFor(m_Tool.ColorIndex);
            GUILayout.Label(m_Swatch, GUILayout.Width(40f), GUILayout.Height(16f));
            GUI.color = previous;
            GUILayout.EndHorizontal();
            GUILayout.Label($"Grid: {m_Tool.GridStepUnits * StageGrid.MetersPerUnit:0.##} m   (G)", m_Label);
            GUILayout.Label("Left click: place · Right click: remove · F: copy", m_Label);
            GUILayout.Label($"Parts: {m_Network.Layout.Count}/{m_Network.Layout.Limits.MaxParts}   F9: clear (host)", m_Label);
            GUILayout.EndArea();

            if (m_Tool.HasTarget && m_Tool.TargetError != PlacementError.None && !m_Tool.HasStatus)
            {
                GUI.Label(new Rect(0f, height * 0.5f + 30f, width, 30f), StageTexts.ForError(m_Tool.TargetError), m_Warning);
            }
        }

        void EnsureStyles()
        {
            if (m_Label != null)
            {
                return;
            }

            m_Label = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, fontSize = 13 };
            m_Warning = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold };
            m_Warning.normal.textColor = CircusGame.UI.UiTheme.PrintYellow;
            m_Crosshair = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
            m_Swatch = new Texture2D(1, 1);
            m_Swatch.SetPixel(0, 0, Color.white);
            m_Swatch.Apply();
        }
    }
}
