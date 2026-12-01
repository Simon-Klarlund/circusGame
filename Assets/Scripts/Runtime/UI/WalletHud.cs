using CircusGame.Economy;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Small IMGUI panel in the bottom-right corner with the crew's shared wallet: dirty and clean money in lei.
    /// In the Editor and development builds the host also gets test buttons to add and launder money, because no
    /// game system pays into the wallet yet. Drawn in the shared <see cref="UiTheme"/>; the total briefly lights up
    /// green or red when money comes in or goes out, so players notice a payout or a purchase.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WalletHud : MonoBehaviour
    {
        const float k_Width = 250f;
        const long k_TestAmount = 100;

        const float k_FlashSeconds = 1.2f;

        static readonly Color k_DirtyColor = UiTheme.DirtyMoney;
        static readonly Color k_CleanColor = UiTheme.CleanMoney;

        long m_LastTotal;
        bool m_HasLastTotal;
        float m_FlashUntil;
        long m_LastChange;
        string m_ChangeText;
        long m_ChangeTextValue;
        // One cached "N lei" string per row (total, dirty, clean).
        readonly long[] m_RowValues = { long.MinValue, long.MinValue, long.MinValue };
        readonly string[] m_RowTexts = new string[3];
        GUIStyle m_HeaderStyle;
        GUIStyle m_RowStyle;
        GUIStyle m_AmountStyle;

        void OnGUI()
        {
            var network = SharedWalletNetwork.Current;
            if (network == null || !network.HasBalance)
            {
                // Forget the old total so a new session doesn't flash a fake change.
                m_HasLastTotal = false;
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_HeaderStyle ??= new GUIStyle(UiTheme.Heading) { wordWrap = false };
            m_RowStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 13 };
            m_AmountStyle ??= new GUIStyle(m_RowStyle) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };

            // Playtest: one long wrapped line was hard to read and got cut off. Now a header with the total and one
            // row per kind of money, coloured so dirty and clean are told apart at a glance.
            var showTestButtons = network.IsAuthority && Debug.isDebugBuild;
            var height = showTestButtons ? 126f : 90f;
            var area = new Rect(UiTheme.Width - k_Width - 12f, UiTheme.Height - height - 12f, k_Width, height);
            var balance = network.Balance;
            TrackChange(balance.Total);

            var flash = Mathf.Clamp01((m_FlashUntil - Time.unscaledTime) / k_FlashSeconds);
            UiTheme.Panel(area);
            if (flash > 0f)
            {
                var previous = GUI.color;
                var tint = m_LastChange > 0 ? k_CleanColor : k_DirtyColor;
                GUI.color = new Color(tint.r, tint.g, tint.b, 0.35f * flash);
                GUI.Box(area, GUIContent.none);
                GUI.color = previous;
                if (m_ChangeText == null || m_ChangeTextValue != m_LastChange)
                {
                    m_ChangeTextValue = m_LastChange;
                    m_ChangeText = m_LastChange > 0 ? $"+{m_LastChange} lei" : $"{m_LastChange} lei";
                }

                var change = m_ChangeText;
                GUI.contentColor = tint;
                UiTheme.Shadowed(new Rect(area.x, area.y - 26f - (1f - flash) * 14f, area.width - 10f, 24f), change, m_AmountStyle, 1f);
                GUI.contentColor = Color.white;
            }

            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 7f, area.width - 24f, area.height - 14f));

            Row(0, "Fælles pung", balance.Total, m_HeaderStyle, Color.white);
            Row(1, "Sorte penge (kontanter)", balance.Dirty, m_RowStyle, k_DirtyColor);
            Row(2, "Rene penge", balance.Clean, m_RowStyle, k_CleanColor);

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

        void TrackChange(long total)
        {
            if (m_HasLastTotal && total != m_LastTotal)
            {
                m_LastChange = total - m_LastTotal;
                m_FlashUntil = Time.unscaledTime + k_FlashSeconds;
                if (m_LastChange > 0)
                {
                    UiTheme.PlayConfirm();
                }
            }

            m_LastTotal = total;
            m_HasLastTotal = true;
        }

        void Row(int index, string label, long amount, GUIStyle style, Color color)
        {
            var previous = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, style);
            GUILayout.FlexibleSpace();
            if (m_RowTexts[index] == null || m_RowValues[index] != amount)
            {
                m_RowValues[index] = amount;
                m_RowTexts[index] = $"{amount} lei";
            }

            GUILayout.Label(m_RowTexts[index], style == m_HeaderStyle ? style : m_AmountStyle);
            GUILayout.EndHorizontal();
            GUI.contentColor = previous;
        }
    }
}
