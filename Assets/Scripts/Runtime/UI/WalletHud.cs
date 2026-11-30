using CircusGame.Economy;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Small IMGUI panel in the bottom-right corner with the crew's shared wallet: dirty and clean money in lei.
    /// In the Editor and development builds the host also gets test buttons to add and launder money, because no
    /// game system pays into the wallet yet. Placeholder until the real HUD is designed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WalletHud : MonoBehaviour
    {
        const float k_Width = 250f;
        const long k_TestAmount = 100;

        static readonly Color k_DirtyColor = new Color(0.95f, 0.55f, 0.45f);
        static readonly Color k_CleanColor = new Color(0.55f, 0.90f, 0.55f);

        GUIStyle m_HeaderStyle;
        GUIStyle m_RowStyle;
        GUIStyle m_AmountStyle;

        void OnGUI()
        {
            var network = SharedWalletNetwork.Current;
            if (network == null || !network.HasBalance)
            {
                return;
            }

            m_HeaderStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 };
            m_RowStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 13 };
            m_AmountStyle ??= new GUIStyle(m_RowStyle) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };

            // Playtest: one long wrapped line was hard to read and got cut off. Now a header with the total and one
            // row per kind of money, coloured so dirty and clean are told apart at a glance.
            var showTestButtons = network.IsAuthority && Debug.isDebugBuild;
            var height = showTestButtons ? 118f : 84f;
            var area = new Rect(Screen.width - k_Width - 12f, Screen.height - height - 12f, k_Width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 6f, area.width - 20f, area.height - 12f));

            var balance = network.Balance;
            Row("Fælles pung", balance.Total, m_HeaderStyle, Color.white);
            Row("Sorte penge (kontanter)", balance.Dirty, m_RowStyle, k_DirtyColor);
            Row("Rene penge", balance.Clean, m_RowStyle, k_CleanColor);

            if (showTestButtons)
            {
                var wallet = network.Wallet;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"+{k_TestAmount} sorte"))
                {
                    wallet.AddDirty(k_TestAmount);
                }

                if (GUILayout.Button("Hvidvask") && wallet.Dirty > 0)
                {
                    wallet.TryLaunder(System.Math.Min(k_TestAmount, wallet.Dirty));
                }

                GUILayout.EndHorizontal();
            }

            GUILayout.EndArea();
        }

        void Row(string label, long amount, GUIStyle style, Color color)
        {
            var previous = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, style);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{amount} lei", style == m_HeaderStyle ? style : m_AmountStyle);
            GUILayout.EndHorizontal();
            GUI.contentColor = previous;
        }
    }
}
