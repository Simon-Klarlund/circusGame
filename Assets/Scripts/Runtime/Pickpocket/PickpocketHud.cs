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
                InteractPrompt.Draw(network.Prompt, null, network.HoldProgress > 0f ? network.HoldProgress : -1f);
            }
        }
    }
}
