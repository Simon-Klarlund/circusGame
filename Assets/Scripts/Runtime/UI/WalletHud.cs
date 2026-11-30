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
        const float k_Width = 230f;
        const long k_TestAmount = 100;

        GUIStyle m_LabelStyle;

        void OnGUI()
        {
            var network = SharedWalletNetwork.Current;
            if (network == null || !network.HasBalance)
            {
                return;
            }

            m_LabelStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };

            var showTestButtons = network.IsAuthority && Debug.isDebugBuild;
            var height = showTestButtons ? 112f : 64f;
            var area = new Rect(Screen.width - k_Width - 12f, Screen.height - height - 12f, k_Width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 6f, area.width - 20f, area.height - 12f));

            var balance = network.Balance;
            GUILayout.Label($"Fælles pung · {balance.Total} lei", m_LabelStyle);
            GUILayout.Label($"Sorte penge: {balance.Dirty} lei · Rene penge: {balance.Clean} lei", m_LabelStyle);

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
    }
}
