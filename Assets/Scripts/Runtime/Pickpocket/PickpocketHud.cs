using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Pickpocket
{
    /// <summary>
    /// Placeholder IMGUI for the pickpocketing (#51): the "Hold E" prompt with a progress bar when the local player
    /// stands behind an audience member, and the latest result line. Drawn in the shared <see cref="UiTheme"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PickpocketHud : MonoBehaviour
    {
        const float k_Width = 360f;

        GUIStyle m_Center;

        void OnGUI()
        {
            var network = PickpocketNetwork.Current;
            if (network == null)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Center ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };

            if (!string.IsNullOrEmpty(network.LastMessage) && Time.unscaledTime < network.LastMessageUntil)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, 130f, k_Width, 54f);
                UiTheme.Panel(area);
                GUI.Label(area, network.LastMessage, m_Center);
            }

            if (!string.IsNullOrEmpty(network.Prompt))
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, UiTheme.Height - 150f, k_Width, 46f);
                UiTheme.Panel(area);
                GUI.Label(new Rect(area.x, area.y + 2f, area.width, 24f), network.Prompt, m_Center);
                var bar = new Rect(area.x + 16f, area.y + 30f, area.width - 32f, 8f);
                var previous = GUI.color;
                GUI.color = UiTheme.Ink;
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = UiTheme.PrintYellow;
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * network.HoldProgress, bar.height), Texture2D.whiteTexture);
                GUI.color = previous;
            }
        }
    }
}
