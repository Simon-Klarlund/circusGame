using CircusGame.Abilities;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The hotbar at the bottom centre (UI-10, CH-9, BAG-1): the six slots of the local player's bag, the selected
    /// one being the hands (picked with 1 to 6 or the scroll wheel in <see cref="FactoryInteractor"/>), a slot for the
    /// show pack or the ladder when the show hands one out, and a small strip with the first six abilities and their
    /// cooldowns (used from the X wheel or the inventory). Under it sits the held item's name with its drop key,
    /// above it the next-step hint. It only reads synced state and sends nothing. The full view is
    /// <see cref="InventoryScreen"/> (I).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HotbarHud : MonoBehaviour
    {
        /// <summary>Number of abilities shown in the strip beside the bag.</summary>
        public const int QuickSlots = 6;

        const float k_Slot = 52f;
        const float k_Gap = 6f;
        const float k_GroupGap = 16f;
        const float k_AbilitySlot = 64f;
        const float k_AbilityGap = 4f;
        const float k_Bottom = 14f;
        const int k_MaxNameChars = 11;

        static HotbarHud s_Instance;
        static bool s_Visible;

        GUIStyle m_Number;
        GUIStyle m_Label;
        GUIStyle m_AbilityName;
        GUIStyle m_WideSlot;
        GUIStyle m_Count;
        Texture2D m_SlotTexture;
        Texture2D m_SlotSelected;

        /// <summary>
        /// Height the bar takes at the bottom of the 720 px reference screen, so other bottom-centre HUD (show
        /// controls, onboarding) can sit above it. Zero while the bar is hidden.
        /// </summary>
        public static float ReservedHeight => s_Visible ? k_Slot + k_Bottom + 30f : 0f;

        /// <summary>
        /// Height of the show's key-hint rows drawn right above the bar this frame (set by <c>ShowHud</c>, zero when
        /// none), so the onboarding card stacks above them instead of over them (#350).
        /// </summary>
        public static float KeyHintHeight { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            KeyHintHeight = 0f;
            s_Instance = null;
            s_Visible = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (s_Instance != null || Application.isBatchMode)
            {
                return;
            }

            var host = new GameObject("HotbarHud");
            DontDestroyOnLoad(host);
            s_Instance = host.AddComponent<HotbarHud>();
            host.AddComponent<InventoryScreen>();
        }

        void OnDisable()
        {
            s_Visible = false;
        }

        void Update()
        {
            s_Visible = ShouldShow();
        }

        static bool ShouldShow()
        {
            return FirstPersonPlayer.Local != null && !LoadingScreen.IsShowing && !UiMenus.AnyOpen && !WardrobeMenu.AnyOpen && !HudContext.Busy;
        }

        void OnGUI()
        {
            if (!s_Visible)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            EnsureStyles();

            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null ? backRoom.Factory : null;
            var bag = factory != null ? factory.BagOf(backRoom.LocalClientId) : null;
            var selected = bag != null ? bag.Selected : 0;

            var abilities = AbilityNetwork.Current;
            var inventory = abilities != null ? abilities.Mine : null;
            var quick = inventory != null ? Mathf.Min(QuickSlots, inventory.SlotCount) : QuickSlots;
            var hasShowItem = ShowItem(out var showName, out var showIcon);

            var bagWidth = PlayerBag.SlotCount * k_Slot + (PlayerBag.SlotCount - 1) * k_Gap;
            var abilityWidth = 3 * k_AbilitySlot + 2 * k_AbilityGap;
            var total = bagWidth + k_GroupGap + abilityWidth + (hasShowItem ? k_Slot + k_GroupGap : 0f);
            var zone = UiTheme.Hud.Hotbar;
            var x = zone.X + (zone.Width - total) * 0.5f;
            var y = zone.Bottom - k_Bottom - k_Slot - 22f;

            // The show's pack or ladder: not in the bag, the show hands it out and takes it back.
            if (hasShowItem)
            {
                var rect = new Rect(x, y, k_Slot, k_Slot);
                GUI.DrawTexture(rect, m_SlotSelected);
                DrawIcon(rect, showIcon, 1f);
                x += k_Slot + k_GroupGap;
            }

            // The bag: slot numbers 1 to 6, the selected slot is the hands.
            for (var i = 0; i < PlayerBag.SlotCount; i++)
            {
                var rect = new Rect(x, y, k_Slot, k_Slot);
                var item = bag != null ? bag.Get(i) : NightItem.Empty;
                var isSelected = i == selected && !hasShowItem;
                GUI.DrawTexture(rect, isSelected ? m_SlotSelected : m_SlotTexture);
                if (isSelected)
                {
                    var previous = GUI.color;
                    GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, 0.9f * previous.a);
                    GUI.DrawTexture(new Rect(rect.x + 6f, rect.yMax + 2f, rect.width - 12f, 3f), Texture2D.whiteTexture);
                    GUI.color = previous;
                }

                if (!item.IsEmpty)
                {
                    DrawIcon(rect, ItemIcons.For(item.Kind), 1f);
                    if (item.Count > 1)
                    {
                        GUI.Label(new Rect(rect.x, rect.yMax - 24f, rect.width - 9f, 20f), item.Count.ToString(), m_Count);
                    }
                }

                GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, 18f, 18f), (i + 1).ToString(), m_Number);
                x += k_Slot + k_Gap;
            }

            x += k_GroupGap - k_Gap;

            // Abilities: two rows of three small slots with cooldowns.
            var now = Time.timeAsDouble;
            for (var i = 0; i < quick; i++)
            {
                var height = (k_Slot - k_AbilityGap) * 0.5f;
                var rect = new Rect(x + (i % 3) * (k_AbilitySlot + k_AbilityGap), y + (i / 3) * (height + k_AbilityGap), k_AbilitySlot, height);
                // GUIStyle.Draw throws outside Repaint, and OnGUI also runs for Layout and input events (#471).
                if (Event.current.type == EventType.Repaint)
                {
                    m_WideSlot.Draw(rect, false, false, false, false);
                }
                var ability = inventory != null ? inventory.Get(i) : null;
                if (ability == null)
                {
                    continue;
                }

                var previous = GUI.contentColor;
                GUI.contentColor = RarityColor(ability.Rarity);
                GUI.Label(rect, ShortName(ability.Name), m_AbilityName);
                GUI.contentColor = previous;

                var cooldown = inventory.CooldownLeft(i, now);
                if (cooldown > 0f)
                {
                    var fraction = ability.CooldownSeconds > 0f ? Mathf.Clamp01(cooldown / ability.CooldownSeconds) : 1f;
                    var color = GUI.color;
                    GUI.color = new Color(0f, 0f, 0f, 0.6f * color.a);
                    GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height * (1f - fraction), rect.width, rect.height * fraction), Texture2D.whiteTexture);
                    GUI.color = color;
                }
            }

            // Held item name + drop key under the bar, next-step hint above it.
            string line = null;
            string detail = null;
            if (hasShowItem)
            {
                line = showName;
            }
            else if (bag != null && !bag.Held.IsEmpty)
            {
                line = $"{bag.Held.DisplayName} · G: Drop";
                detail = BackRoomFactory.NextStepHint(bag.Held);
            }

            if (line != null)
            {
                UiTheme.KeyHints(zone.X + zone.Width * 0.5f, zone.Bottom - 2f, zone.Width, line);
            }

            if (!string.IsNullOrEmpty(detail))
            {
                UiTheme.Shadowed(new Rect(zone.X, y - 20f, zone.Width, 18f), detail, m_Label, 1f);
            }
        }

        // What the show has put in the local player's hands: the ladder or the show pack.
        static bool ShowItem(out string name, out Texture2D icon)
        {
            name = null;
            icon = null;
            var director = ShowDirector.Instance;
            var local = ShowParticipant.Local;
            if (director != null && local != null && director.LadderMode == LadderMode.Carried && director.LadderCarrier == local.OwnerClientId)
            {
                name = "Ladder";
                icon = ItemIcons.Ladder;
                return true;
            }

            if (local != null && local.HasCigarettes)
            {
                name = local.HasSmoked ? "Show pack (lit)" : "Show pack";
                icon = ItemIcons.Pack;
                return true;
            }

            return false;
        }

        static void DrawIcon(Rect slot, Texture2D icon, float alpha)
        {
            if (icon == null)
            {
                return;
            }

            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * previous.a);
            GUI.DrawTexture(new Rect(slot.x + 6f, slot.y + 6f, slot.width - 12f, slot.height - 12f), icon, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        /// <summary>The ability's name cut to fit a strip slot, with ".." when shortened.</summary>
        public static string ShortName(string name) =>
            string.IsNullOrEmpty(name) || name.Length <= k_MaxNameChars ? name : name.Substring(0, k_MaxNameChars - 2).TrimEnd() + "..";

        /// <summary>The colour the hotbar and inventory use for a rarity.</summary>
        public static Color RarityColor(AbilityRarity rarity)
        {
            switch (rarity)
            {
                case AbilityRarity.Common:
                    return UiTheme.Paper;
                case AbilityRarity.Rare:
                    return UiTheme.PrintYellow;
                default:
                    return UiTheme.PosterRed;
            }
        }

        void EnsureStyles()
        {
            m_Number ??= UiTheme.HudStyle(13, UiTheme.PrintYellow, TextAnchor.UpperLeft, true);
            m_Label ??= UiTheme.HudStyle(10, UiTheme.Paper, TextAnchor.MiddleCenter);
            m_Count ??= UiTheme.HudStyle(14, UiTheme.Paper, TextAnchor.LowerRight, true);
            if (m_SlotTexture == null)
            {
                m_SlotTexture = UiTheme.SlotTexture(false);
                m_SlotSelected = UiTheme.SlotTexture(true);
                // 9-slice so the wide ability slots keep crisp corners (same fix as the inventory, #415).
                m_WideSlot = new GUIStyle { border = new RectOffset(10, 10, 10, 10), normal = { background = m_SlotTexture } };
                m_AbilityName = UiTheme.HudStyle(10, UiTheme.Paper, TextAnchor.MiddleCenter);
                m_AbilityName.clipping = TextClipping.Clip;
                m_AbilityName.wordWrap = false;
            }
        }
    }
}
