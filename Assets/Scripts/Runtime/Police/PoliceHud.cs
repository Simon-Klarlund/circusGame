using System.Collections.Generic;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Police
{
    /// <summary>
    /// Placeholder IMGUI for the police: the latest message ("Politibjørnen har set dig!"), a panel for the player in
    /// the cell, and a bail panel for free friends with one button per jailed player (key B pays for the first one).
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
            if (keyboard != null && keyboard.bKey.wasPressedThisFrame && !UiMenus.OwnsCursor)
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
                GUI.Label(area, $"<b>Du sidder i fængsel.</b>\nDu slipper ud ved middag, eller hvis en ven betaler {PoliceTuning.BailPrice} lei i kaution. Du kan også sove (Z).", m_Center);
                return;
            }

            CollectPrisoners(network);
            if (m_Prisoners.Count > 0)
            {
                var height = 40f + 34f * m_Prisoners.Count;
                var area = new Rect((UiTheme.Width - k_Width) * 0.5f, y, k_Width, height);
                UiTheme.Panel(area);
                GUI.Label(new Rect(area.x, area.y + 4f, area.width, 24f),
                    $"I fængsel · kaution {PoliceTuning.BailPrice} lei sorte penge · <color=#F2C14E>[B]</color> betal", m_Center);
                for (var i = 0; i < m_Prisoners.Count; i++)
                {
                    var button = new Rect(area.x + 20f, area.y + 34f + 34f * i, area.width - 40f, 28f);
                    if (GUI.Button(button, $"Betal kaution for {PoliceNetwork.NameOf(m_Prisoners[i])}"))
                    {
                        network.RequestBail(m_Prisoners[i]);
                    }
                }
            }

            if (Debug.isDebugBuild && network.IsAuthority)
            {
                GUI.Label(new Rect(12f, UiTheme.Height - 40f, 520f, 24f),
                    $"Udvikler: F10 bjørnen patruljerer også om dagen ({(network.ForceActive ? "tændt" : "slukket")}), F11 fængsl/løslad værten");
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
