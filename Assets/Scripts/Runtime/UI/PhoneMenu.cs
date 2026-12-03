using CircusGame.Economy;
using CircusGame.Night;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// Every player's phone (issue #81/#83), opened and closed with Tab (Select on a gamepad). Pages: the shop (default), debt and leaving, marketing and the map (#85). The shop page has
    /// the shared wallet at the top and the items below, paid with clean money only. Drawn with IMGUI as a
    /// placeholder until the real phone UI is designed. Buying only sends a request; the host decides.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhoneMenu : MonoBehaviour
    {
        const float k_Width = 460f;
        const float k_Height = 560f;

        InputAction m_Toggle;
        bool m_Open;
        bool m_UnlockedCursor;
        readonly PhoneProgressPage m_ProgressPage = new PhoneProgressPage();
        readonly PhoneMarketingPage m_MarketingPage = new PhoneMarketingPage();
        readonly PhoneMapPage m_MapPage = new PhoneMapPage();
        PhoneTab m_Tab;
        Vector2 m_Scroll;
        string m_Message;
        GUIStyle m_TitleStyle;
        GUIStyle m_WrapStyle;
        GUIStyle m_SmallStyle;

        enum PhoneTab
        {
            Shop,
            Progress,
            Marketing,
            Map,
        }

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
            var available = shop != null && shop.IsReady && CircusGame.Hire.HireNetwork.PhonesUnlocked;
            if (!available)
            {
                SetOpen(false);
                return;
            }

            if (m_Toggle.WasPressedThisFrame() && (m_Open || UiMenus.CanOpenPanel))
            {
                SetOpen(!m_Open);
            }
            else if (m_Open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                // Esc closes the phone instead of locking the mouse under it.
                SetOpen(false);
            }
        }

        void SetOpen(bool open)
        {
            if (open == m_Open)
            {
                return;
            }

            m_Open = open;
            UiMenus.PhoneOpen = open;
            var shop = PhoneShopNetwork.Current;
            if (open)
            {
                UiTheme.PlayOpen();
                m_Message = null;
                m_ProgressPage.Open();
                m_MarketingPage.Open();
                if (shop != null)
                {
                    shop.PurchaseAnswered += OnPurchaseAnswered;
                }

                // Free the mouse so the buttons can be clicked; looking around pauses while the cursor is free.
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    UiMenus.FreeCursor();
                    m_UnlockedCursor = true;
                }
            }
            else
            {
                UiTheme.PlayClose();
                m_ProgressPage.Close();
                m_MarketingPage.Close();
                if (shop != null)
                {
                    shop.PurchaseAnswered -= OnPurchaseAnswered;
                }

                // Only re-lock if the phone freed the mouse; RelockCursor also skips it when the session ended
                // (no player) or another panel is still open.
                if (m_UnlockedCursor)
                {
                    m_UnlockedCursor = false;
                    UiMenus.RelockCursor();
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
            PhoneMapPage.DrawWaypoint();
            var shop = PhoneShopNetwork.Current;
            if (!m_Open || shop == null || !shop.IsReady)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            EnsureStyles();

            var height = Mathf.Min(k_Height, UiTheme.Height - 24f);
            var area = new Rect((UiTheme.Width - k_Width) * 0.5f, (UiTheme.Height - height) * 0.5f, k_Width, height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 10f, area.width - 24f, area.height - 20f));

            GUILayout.Label("Phone · " + TabTitle(m_Tab), UiTheme.Title);

            GUILayout.BeginHorizontal();
            DrawTabButton(PhoneTab.Shop);
            DrawTabButton(PhoneTab.Progress);
            DrawTabButton(PhoneTab.Marketing);
            DrawTabButton(PhoneTab.Map);
            GUILayout.EndHorizontal();

            var wallet = SharedWalletNetwork.Current;
            if (wallet != null && wallet.HasBalance)
            {
                GUILayout.Label($"Clean money: {wallet.Balance.Clean} lei · Dirty money: {wallet.Balance.Dirty} lei", m_WrapStyle);
            }

            if (m_Tab != PhoneTab.Shop)
            {
                // The map page keeps the wheel scroll but hides the bar (#392); the other pages keep their bar.
                m_Scroll = m_Tab == PhoneTab.Map
                    ? GUILayout.BeginScrollView(m_Scroll, false, false, GUIStyle.none, GUIStyle.none)
                    : GUILayout.BeginScrollView(m_Scroll);
                switch (m_Tab)
                {
                    case PhoneTab.Progress:
                        m_ProgressPage.Draw();
                        break;
                    case PhoneTab.Marketing:
                        m_MarketingPage.Draw();
                        break;
                    default:
                        m_MapPage.Draw();
                        break;
                }

                GUILayout.EndScrollView();
            }
            else
            {
                GUILayout.Label("The shop only takes clean money. Whatever you buy is shared by the whole crew.", m_SmallStyle);

                if (!string.IsNullOrEmpty(m_Message))
                {
                    GUILayout.Label(m_Message, m_WrapStyle);
                }

                m_Scroll = GUILayout.BeginScrollView(m_Scroll);
                DrawKind(shop, ShopItemKind.Tool, "Prep room equipment");
                DrawKind(shop, ShopItemKind.Upgrade, "Upgrades");
                DrawKind(shop, ShopItemKind.Consumable, "Consumables");
                DrawKind(shop, ShopItemKind.Crew, "Hire crew");
                DrawKind(shop, ShopItemKind.Expansion, "Back room expansions");
                DrawKind(shop, ShopItemKind.Cosmetic, "Truck appearance");
                GUILayout.EndScrollView();
            }

            if (GUILayout.Button("Put the phone away (Tab)"))
            {
                SetOpen(false);
            }

            GUILayout.EndArea();
        }

        static string TabTitle(PhoneTab tab)
        {
            switch (tab)
            {
                case PhoneTab.Progress: return "Debt & departure";
                case PhoneTab.Marketing: return "Marketing";
                case PhoneTab.Map: return "Map";
                default: return "Shop";
            }
        }

        void DrawTabButton(PhoneTab tab)
        {
            var title = TabTitle(tab);
            if (GUILayout.Button(m_Tab == tab ? $"[ {title} ]" : title))
            {
                m_Tab = tab;
            }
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
                    item.MaxCount == 1 ? " · owned" :
                    item.HasLimit ? $" · have {owned}/{item.MaxCount}" : $" · have {owned}";
                GUILayout.Label($"{item.Name} · {item.Price} lei{ownedText}", m_WrapStyle);
                GUILayout.Label(item.Description, m_SmallStyle);
                var talent = item.Kind == ShopItemKind.Crew ? CrewTalentLine(item.Id) : string.Empty;
                if (talent.Length > 0)
                {
                    GUILayout.Label(talent, m_SmallStyle);
                }

                GUILayout.EndVertical();

                var check = shop.Check(item.Id);
                var previous = GUI.enabled;
                GUI.enabled = check == PurchaseResult.Bought;
                var label = check == PurchaseResult.LimitReached ? (item.MaxCount == 1 ? "Owned" : "Full") : check == PurchaseResult.RentReserved ? "Rent first" : "Buy";
                if (GUILayout.Button(label, GUILayout.Width(64f), GUILayout.Height(32f)))
                {
                    shop.RequestBuy(item.Id);
                }

                GUI.enabled = previous;
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>
        /// The hidden talent (#61, CA-7) of a hired weak artist: a hint before it unlocks, the talent after. Empty for
        /// artists without one or not on the crew, so the shop doesn't spoil it before the hire.
        /// </summary>
        static string CrewTalentLine(string itemId)
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null || !CrewRoster.TryFromShopItem(itemId, out var id) || !factory.Roster.IsHired(id))
            {
                return string.Empty;
            }

            return factory.Talents.Line(id);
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
