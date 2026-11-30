using CircusGame.Economy;
using CircusGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// Every player's phone (issue #81/#83), opened and closed with Tab (Select on a gamepad). For now it only holds
    /// the shop: the shared wallet at the top and the items below, paid with clean money only. Drawn with IMGUI as a
    /// placeholder until the real phone UI is designed. Buying only sends a request; the host decides.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhoneMenu : MonoBehaviour
    {
        const float k_Width = 420f;
        const float k_Height = 560f;

        InputAction m_Toggle;
        bool m_Open;
        bool m_UnlockedCursor;
        Vector2 m_Scroll;
        string m_Message;
        GUIStyle m_TitleStyle;
        GUIStyle m_WrapStyle;
        GUIStyle m_SmallStyle;

        public bool IsOpen => m_Open;

        void Awake()
        {
            m_Toggle = new InputAction("TogglePhone", InputActionType.Button);
            m_Toggle.AddBinding("<Keyboard>/tab");
            m_Toggle.AddBinding("<Gamepad>/select");
        }

        void OnEnable()
        {
            m_Toggle.Enable();
        }

        void OnDisable()
        {
            m_Toggle.Disable();
            SetOpen(false);
        }

        void OnDestroy()
        {
            m_Toggle.Dispose();
        }

        void Update()
        {
            var shop = PhoneShopNetwork.Current;
            var available = shop != null && shop.IsReady;
            if (!available)
            {
                SetOpen(false);
                return;
            }

            if (m_Toggle.WasPressedThisFrame())
            {
                SetOpen(!m_Open);
            }
            else if (m_Open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetOpen(false);
            }
        }

        void LateUpdate()
        {
            if (!m_Open)
            {
                return;
            }

            // Keep the cursor free even if the player pressed Esc (which also toggles the cursor lock).
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void SetOpen(bool open)
        {
            if (open == m_Open)
            {
                return;
            }

            m_Open = open;
            var shop = PhoneShopNetwork.Current;
            if (open)
            {
                UiTheme.PlayOpen();
                m_Message = null;
                if (shop != null)
                {
                    shop.PurchaseAnswered += OnPurchaseAnswered;
                }

                // Free the mouse so the buttons can be clicked; looking around pauses while the cursor is free.
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    m_UnlockedCursor = true;
                }
            }
            else
            {
                UiTheme.PlayClose();
                if (shop != null)
                {
                    shop.PurchaseAnswered -= OnPurchaseAnswered;
                }

                // Only re-lock while a player exists; after the session ended the main menu needs the cursor.
                var relock = m_UnlockedCursor && FirstPersonPlayer.Local != null;
                m_UnlockedCursor = false;
                if (relock)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        void OnPurchaseAnswered(PurchaseResult result, string itemId)
        {
            var shop = PhoneShopNetwork.Current;
            ShopItem item = null;
            shop?.Catalog.TryGet(itemId, out item);
            m_Message = PhoneShop.Describe(result, item);
            if (result == PurchaseResult.Bought)
            {
                UiTheme.PlayConfirm();
            }
            else
            {
                UiTheme.PlayError();
            }
        }

        void OnGUI()
        {
            var shop = PhoneShopNetwork.Current;
            if (!m_Open || shop == null || !shop.IsReady)
            {
                return;
            }

            UiTheme.Apply();
            EnsureStyles();

            var height = Mathf.Min(k_Height, Screen.height - 24f);
            var area = new Rect((Screen.width - k_Width) * 0.5f, (Screen.height - height) * 0.5f, k_Width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 10f, area.width - 24f, area.height - 20f));

            GUILayout.Label("Telefon · Butik", UiTheme.Title);

            var wallet = SharedWalletNetwork.Current;
            if (wallet != null && wallet.HasBalance)
            {
                GUILayout.Label($"Rene penge: {wallet.Balance.Clean} lei · Sorte penge: {wallet.Balance.Dirty} lei", m_WrapStyle);
            }

            GUILayout.Label("Butikken tager kun rene penge. Det, du køber, deles af hele crewet.", m_SmallStyle);

            if (!string.IsNullOrEmpty(m_Message))
            {
                GUILayout.Label(m_Message, m_WrapStyle);
            }

            m_Scroll = GUILayout.BeginScrollView(m_Scroll);
            DrawKind(shop, ShopItemKind.Tool, "Udstyr til prep room");
            DrawKind(shop, ShopItemKind.Upgrade, "Opgraderinger");
            DrawKind(shop, ShopItemKind.Consumable, "Engangsting");
            GUILayout.EndScrollView();

            if (GUILayout.Button("Læg telefonen væk (Tab)"))
            {
                SetOpen(false);
            }

            GUILayout.EndArea();
        }

        void DrawKind(PhoneShopNetwork shop, ShopItemKind kind, string heading)
        {
            GUILayout.Space(6f);
            GUILayout.Label(heading, m_TitleStyle);

            foreach (var item in shop.Catalog.Items)
            {
                if (item.Kind != kind)
                {
                    continue;
                }

                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                var owned = shop.Items.Count(item.Id);
                var ownedText = owned == 0 ? string.Empty :
                    item.MaxCount == 1 ? " · ejet" :
                    item.HasLimit ? $" · har {owned}/{item.MaxCount}" : $" · har {owned}";
                GUILayout.Label($"{item.Name} · {item.Price} lei{ownedText}", m_WrapStyle);
                GUILayout.Label(item.Description, m_SmallStyle);
                GUILayout.EndVertical();

                var check = shop.Check(item.Id);
                var previous = GUI.enabled;
                GUI.enabled = check == PurchaseResult.Bought;
                var label = check == PurchaseResult.LimitReached ? (item.MaxCount == 1 ? "Ejet" : "Fuldt") : "Køb";
                if (GUILayout.Button(label, GUILayout.Width(64f), GUILayout.Height(32f)))
                {
                    shop.RequestBuy(item.Id);
                }

                GUI.enabled = previous;
                GUILayout.EndHorizontal();
            }
        }

        void EnsureStyles()
        {
            if (m_TitleStyle != null)
            {
                return;
            }

            m_TitleStyle = UiTheme.Heading;
            m_WrapStyle = UiTheme.Body;
            m_SmallStyle = UiTheme.Small;
        }
    }
}
