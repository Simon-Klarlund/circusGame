using System.Collections.Generic;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Police
{
    /// <summary>
    /// Placeholder IMGUI for the police: the latest message ("Politibjørnen har set dig!"), a panel for the player in
    /// the cell, and a bail panel for free friends with one button per jailed player (key K pays for the first one).
    /// Drawn in the shared <see cref="UiTheme"/>. The money and the release are decided on the host.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoliceHud : MonoBehaviour
    {
        const float k_Width = 440f;

        readonly List<ulong> m_Prisoners = new List<ulong>();
        GUIStyle m_Center;

        void Update()
        {
            var network = PoliceNetwork.Current;
            if (network == null || network.LocalIsJailed || network.Roster.Count == 0)
            {
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.kKey.wasPressedThisFrame && !UiMenus.OwnsCursor)
            {
                CollectPrisoners(network);
                if (m_Prisoners.Count > 0)
                {
                    network.RequestBail(m_Prisoners[0]);
                }
            }
        }

        void OnGUI()
        {
            var network = PoliceNetwork.Current;
            if (network == null)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_Center ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };

            var y = 60f;
            if (!string.IsNullOrEmpty(network.LastMessage) && Time.unscaledTime < network.LastMessageUntil)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, y, k_Width, 54f);
                UiTheme.Panel(area);
                GUI.Label(area, network.LastMessage, m_Center);
                y += 62f;
            }

            if (network.LocalIsJailed)
            {
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, y, k_Width, 70f);
                UiTheme.Panel(area);
                GUI.Label(area, $"<b>You're in jail.</b>\nYou get out at noon, or if a friend pays {PoliceTuning.BailPrice} lei bail. You can also sleep (Z).", m_Center);
                return;
            }

            CollectPrisoners(network);
            if (m_Prisoners.Count > 0)
            {
                var height = 40f + 34f * m_Prisoners.Count;
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, y, k_Width, height);
                UiTheme.Panel(area);
                GUI.Label(new Rect(area.x, area.y + 4f, area.width, 24f),
                    $"In jail · bail {PoliceTuning.BailPrice} lei dirty money · <color=#F2C14E>[K]</color> pay", m_Center);
                for (var i = 0; i < m_Prisoners.Count; i++)
                {
                    var button = new Rect(area.x + 20f, area.y + 34f + 34f * i, area.width - 40f, 28f);
                    if (GUI.Button(button, $"Pay bail for {PoliceNetwork.NameOf(m_Prisoners[i])}"))
                    {
                        network.RequestBail(m_Prisoners[i]);
                    }
                }
            }

            if (Debug.isDebugBuild && network.IsAuthority && !HudContext.Cinematic)
            {
                // Above IntroHud's "F10: skip intro" line, which sits at the very bottom.
                GUI.Label(new Rect(12f, UiTheme.Height - 54f, 520f, 24f),
                    $"Dev: F11 bear also patrols by day ({(network.ForceActive ? "on" : "off")}), F12 jail/release the host");
            }
        }

        void CollectPrisoners(PoliceNetwork network)
        {
            m_Prisoners.Clear();
            foreach (var pair in network.Roster.Prisoners)
            {
                if (pair.Key != network.LocalClientId)
                {
                    m_Prisoners.Add(pair.Key);
                }
            }

            m_Prisoners.Sort();
        }
    }
}
