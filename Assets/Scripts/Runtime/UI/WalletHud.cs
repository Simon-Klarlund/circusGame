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
        GUIStyle m_TotalStyle;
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

            var balance = network.Balance;
            TrackChange(balance.Total);
            var flash = Mathf.Clamp01((m_FlashUntil - Time.unscaledTime) / k_FlashSeconds);

            // In the truck or a cutscene the wallet only pops up when money moves (UI-13).
            if (HudContext.Busy && flash <= 0f)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_HeaderStyle ??= UiTheme.HudStyle(11, UiTheme.Tobacco, TextAnchor.MiddleLeft, true);
            m_TotalStyle ??= UiTheme.HudStyle(20, UiTheme.Paper, TextAnchor.MiddleRight, true);
            m_RowStyle ??= UiTheme.HudStyle(12, UiTheme.Paper, TextAnchor.MiddleLeft);
            m_AmountStyle ??= UiTheme.HudStyle(12, UiTheme.Paper, TextAnchor.MiddleRight, true);

            // A compact card (UI-14): the total big, dirty and clean below with a coloured dot each. Every size is set
            // here, so the rows are never cut off at the bottom of the screen.
            var showTestButtons = network.IsAuthority && Debug.isDebugBuild && !HudContext.Busy;
            var height = showTestButtons ? 118f : 82f;
            // Bottom-aligned in the wallet zone, which sits beside the hotbar or above it, never under the ability strip (#471).
            var zone = UiTheme.Hud.Wallet;
            var area = new Rect(zone.X, zone.Bottom - height, zone.Width, height);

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

                GUI.contentColor = tint;
                UiTheme.Shadowed(new Rect(area.x, area.y - 26f - (1f - flash) * 14f, area.width - 10f, 24f), m_ChangeText, m_TotalStyle, 1f);
                GUI.contentColor = Color.white;
            }

            var left = area.x + 12f;
            var width = area.width - 24f;
            GUI.Label(new Rect(left, area.y + 8f, width, 24f), "CREW WALLET", m_HeaderStyle);
            GUI.Label(new Rect(left, area.y + 8f, width, 24f), Amount(0, balance.Total), m_TotalStyle);
            Row(1, new Rect(left, area.y + 36f, width, 18f), "Dirty cash", balance.Dirty, k_DirtyColor);
            Row(2, new Rect(left, area.y + 56f, width, 18f), "Clean money", balance.Clean, k_CleanColor);

            if (showTestButtons)
            {
                var wallet = network.Wallet;
                var half = (width - 6f) * 0.5f;
                if (GUI.Button(new Rect(left, area.y + 80f, half, 30f), $"+{k_TestAmount} dirty"))
                {
                    wallet.AddDirty(k_TestAmount);
                }

                if (GUI.Button(new Rect(left + half + 6f, area.y + 80f, half, 30f), "Launder") && wallet.Dirty > 0)
                {
                    wallet.TryLaunder(System.Math.Min(k_TestAmount, wallet.Dirty));
                }
            }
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

        void Row(int index, Rect rect, string label, long amount, Color color)
        {
            var previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, previous.a);
            GUI.DrawTexture(new Rect(rect.x, rect.y + 4f, 10f, 10f), UiTheme.SoftDot);
            GUI.color = previous;
            GUI.Label(new Rect(rect.x + 16f, rect.y, rect.width - 16f, rect.height), label, m_RowStyle);
            var content = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect, Amount(index, amount), m_AmountStyle);
            GUI.contentColor = content;
        }

        string Amount(int index, long amount)
        {
            if (m_RowTexts[index] == null || m_RowValues[index] != amount)
            {
                m_RowValues[index] = amount;
                m_RowTexts[index] = $"{amount} lei";
            }

            return m_RowTexts[index];
        }
    }
}
