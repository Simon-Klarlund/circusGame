using CircusGame.Abilities;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// The inventory screen (UI-10, CH-9), toggled with I (Esc closes): what is in the hands, all 12 ability slots
    /// with name, rarity, cooldown and description on hover, and the crew's shared things (wallet, hidden crate,
    /// truck bed). Read-only over state that is already synced; using an ability from here sends the same request
    /// as the hotbar. Added by <see cref="HotbarHud"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryScreen : MonoBehaviour
    {
        const int k_Columns = 4;
        const float k_Slot = 64f;
        const float k_Gap = 8f;
        const float k_Width = 640f;
        const float k_Height = 430f;

        InputAction m_Toggle;
        InputAction m_Close;
        bool m_Open;
        bool m_UnlockedCursor;
        int m_Hover = -1;
        Texture2D m_SlotTexture;
        Texture2D m_SlotSelected;
        GUIStyle m_SlotLabel;
        GUIStyle m_Section;

        void Awake()
        {
            m_Toggle = new InputAction("Inventory", InputActionType.Button, "<Keyboard>/i");
            m_Toggle.AddBinding("<Gamepad>/select");
            m_Close = new InputAction("InventoryClose", InputActionType.Button, "<Keyboard>/escape");
        }

        void OnEnable()
        {
            m_Toggle.Enable();
            m_Close.Enable();
        }

        void OnDisable()
        {
            m_Toggle.Disable();
            m_Close.Disable();
            SetOpen(false);
        }

        void OnDestroy()
        {
            m_Toggle.Dispose();
            m_Close.Dispose();
        }

        void Update()
        {
            if (FirstPersonPlayer.Local == null)
            {
                SetOpen(false);
                return;
            }

            if (m_Open)
            {
                if (m_Toggle.WasPressedThisFrame() || m_Close.WasPressedThisFrame())
                {
                    SetOpen(false);
                }

                return;
            }

            if (m_Toggle.WasPressedThisFrame() && !UiMenus.AnyOpen && UiMenus.CanOpenPanel && !CircusGame.Stage.StageBuilderTool.AnyActive)
            {
                SetOpen(true);
            }
        }

        void SetOpen(bool open)
        {
            if (open == m_Open)
            {
                return;
            }

            m_Open = open;
            UiMenus.InventoryOpen = open;
            if (open)
            {
                UiTheme.PlayOpen();
                m_Hover = -1;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    UiMenus.FreeCursor();
                    m_UnlockedCursor = true;
                }
            }
            else
            {
                UiTheme.PlayClose();
                if (m_UnlockedCursor)
                {
                    m_UnlockedCursor = false;
                    UiMenus.RelockCursor();
                }
            }
        }

        void OnGUI()
        {
            if (!m_Open)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            EnsureStyles();
            GUI.depth = -5;

            // Dim the world behind the panel.
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f * previous.a);
            GUI.DrawTexture(new Rect(0f, 0f, UiTheme.Width, UiTheme.Height), Texture2D.whiteTexture);
            GUI.color = previous;

            var area = new Rect((UiTheme.Width - k_Width) * 0.5f, (UiTheme.Height - k_Height) * 0.5f, k_Width, k_Height);
            UiTheme.Panel(area);
            GUI.Label(new Rect(area.x + 20f, area.y + 12f, area.width - 40f, 30f), "INVENTORY", UiTheme.Title);
            UiTheme.KeyHints(area.center.x, area.yMax - 8f, area.width - 40f, "I: Close · 1-6: Use from hotbar · X: Ability wheel");

            var left = area.x + 20f;
            var top = area.y + 54f;

            // Hands.
            GUI.Label(new Rect(left, top, 140f, 18f), "HANDS", m_Section);
            var hands = new Rect(left, top + 22f, 96f, 96f);
            var heldName = HeldName(out var icon);
            GUI.DrawTexture(hands, heldName != null ? m_SlotSelected : m_SlotTexture);
            if (icon != null)
            {
                GUI.DrawTexture(new Rect(hands.x + 12f, hands.y + 12f, hands.width - 24f, hands.height - 24f), icon, ScaleMode.ScaleToFit);
            }

            GUI.Label(new Rect(left, hands.yMax + 4f, 140f, 60f), heldName ?? "Empty hands", UiTheme.Small);

            // Crew things.
            var crewTop = hands.yMax + 70f;
            GUI.Label(new Rect(left, crewTop, 160f, 18f), "CREW", m_Section);
            GUI.Label(new Rect(left, crewTop + 20f, 170f, 120f), CrewText(), UiTheme.Small);

            // Abilities.
            var gridLeft = left + 190f;
            var abilities = AbilityNetwork.Current;
            var inventory = abilities != null ? abilities.Mine : null;
            var count = inventory != null ? inventory.Count : 0;
            var slots = inventory != null ? inventory.SlotCount : 12;
            GUI.Label(new Rect(gridLeft, top, 300f, 18f), $"ABILITIES {count}/{slots}", m_Section);

            var now = Time.timeAsDouble;
            var hover = -1;
            for (var i = 0; i < slots; i++)
            {
                var rect = new Rect(gridLeft + (i % k_Columns) * (k_Slot + k_Gap) + (i % k_Columns) * 34f,
                    top + 22f + (i / k_Columns) * (k_Slot + k_Gap), k_Slot + 34f, k_Slot);
                var ability = inventory != null ? inventory.Get(i) : null;
                var hovered = rect.Contains(Event.current.mousePosition);
                if (hovered)
                {
                    hover = i;
                }

                GUI.DrawTexture(rect, hovered && ability != null ? m_SlotSelected : m_SlotTexture);
                if (i < HotbarHud.QuickSlots)
                {
                    GUI.Label(new Rect(rect.x + 5f, rect.y + 3f, 14f, 14f), (i + 1).ToString(), m_SlotLabel);
                }

                if (ability == null)
                {
                    continue;
                }

                var color = GUI.contentColor;
                GUI.contentColor = HotbarHud.RarityColor(ability.Rarity);
                var cooldown = inventory.CooldownLeft(i, now);
                var label = cooldown > 0f ? $"{ability.Name}\n{Mathf.CeilToInt(cooldown)} s" : ability.Name;
                GUI.Label(new Rect(rect.x + 4f, rect.y + 14f, rect.width - 8f, rect.height - 18f), label, UiTheme.Center);
                GUI.contentColor = color;

                if (hovered && Event.current.type == EventType.MouseDown && Event.current.button == 0 && cooldown <= 0f)
                {
                    abilities.RequestUse(i);
                    UiTheme.PlayClick();
                    Event.current.Use();
                }
            }

            m_Hover = hover;
            var info = m_Hover >= 0 && inventory != null ? inventory.Get(m_Hover) : null;
            var infoText = info != null
                ? $"<b>{info.Name}</b> · {AbilityDefinition.RarityName(info.Rarity)}\n{info.Description}"
                : "Abilities come from NPCs, deliveries and secret houses. Click one to use it.";
            GUI.Label(new Rect(gridLeft, top + 22f + 3 * (k_Slot + k_Gap) + 4f, area.xMax - gridLeft - 20f, 54f), infoText, UiTheme.Small);
        }

        static string HeldName(out Texture2D icon)
        {
            icon = ItemIcons.Hand;
            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null ? backRoom.Factory : null;
            if (factory != null)
            {
                var item = factory.GetHeld(backRoom.LocalClientId);
                if (!item.IsEmpty)
                {
                    icon = ItemIcons.For(item.Kind);
                    return item.DisplayName;
                }
            }

            var local = CircusGame.Show.ShowParticipant.Local;
            if (local != null && local.HasCigarettes)
            {
                icon = ItemIcons.Pack;
                return "Show pack";
            }

            return null;
        }

        static string CrewText()
        {
            var text = string.Empty;
            var wallet = SharedWalletNetwork.Current;
            if (wallet != null && wallet.HasBalance)
            {
                text += $"Clean money: {wallet.Balance.Clean} lei\nDirty money: {wallet.Balance.Dirty} lei\n";
            }

            var truck = TruckController.Current;
            if (truck != null)
            {
                text += $"Hidden crate: {truck.StashCount}/{truck.StashCapacity} packs\n";
            }

            return text.Length > 0 ? text : "Nothing yet.";
        }

        void EnsureStyles()
        {
            m_SlotLabel ??= UiTheme.HudStyle(10, UiTheme.PrintYellow, TextAnchor.UpperLeft, true);
            m_Section ??= UiTheme.HudStyle(12, UiTheme.Tobacco, TextAnchor.MiddleLeft, true);
            if (m_SlotTexture == null)
            {
                m_SlotTexture = UiTheme.SlotTexture(false);
                m_SlotSelected = UiTheme.SlotTexture(true);
            }
        }
    }
}
