using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Abilities
{
    /// <summary>
    /// The ability menu (#71): hold X (D-pad up on a gamepad) to open a grid of the 12 slots like an emote menu, point at
    /// a slot and let go of X to use it (or click it). The mouse is free while it is open, so looking around pauses.
    /// When the inventory was full and a new ability waits, the menu shows it and a click on a slot swaps it in
    /// (only over a slot of the same or lower rarity, EV-3), or "Smid væk" declines it. Drawn with IMGUI and
    /// <see cref="UiTheme"/> as a placeholder; it only sends requests, the host decides.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbilityMenu : MonoBehaviour
    {
        const int k_Columns = 4;
        const float k_SlotWidth = 170f;
        const float k_SlotHeight = 64f;
        const float k_Gap = 8f;

        AbilityNetwork m_Network;
        InputAction m_Hold;
        bool m_Open;
        bool m_UnlockedCursor;
        bool m_Acted;
        int m_Hover = -1;

        public bool IsOpen => m_Open;

        public void Initialize(AbilityNetwork network)
        {
            m_Network = network;
        }

        void Awake()
        {
            m_Hold = new InputAction("AbilityMenu", InputActionType.Button);
            m_Hold.AddBinding("<Keyboard>/x");
            m_Hold.AddBinding("<Gamepad>/dpad/up");
        }

        void OnEnable()
        {
            m_Hold.Enable();
        }

        void OnDisable()
        {
            m_Hold.Disable();
            SetOpen(false);
        }

        void OnDestroy()
        {
            m_Hold.Dispose();
        }

        void Update()
        {
            if (m_Network == null || !m_Network.IsReady)
            {
                SetOpen(false);
                return;
            }

            if (!m_Open)
            {
                if (m_Hold.WasPressedThisFrame() && !UiMenus.AnyOpen && UiMenus.CanOpenPanel)
                {
                    SetOpen(true);
                }

                return;
            }

            if (!m_Hold.IsPressed())
            {
                // Letting go of the key uses the slot under the mouse, emote-menu style. With an offer waiting, only clicks count.
                var inventory = m_Network.Mine;
                if (!m_Acted && inventory.Pending == null && m_Hover >= 0)
                {
                    m_Network.RequestUse(m_Hover);
                }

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
            UiMenus.AbilitiesOpen = open;
            if (open)
            {
                UiTheme.PlayOpen();
                m_Acted = false;
                m_Hover = -1;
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
                if (m_UnlockedCursor)
                {
                    m_UnlockedCursor = false;
                    UiMenus.RelockCursor();
                }
            }
        }

        void OnGUI()
        {
            if (!m_Open || m_Network == null)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();

            var inventory = m_Network.Mine;
            var rows = (inventory.SlotCount + k_Columns - 1) / k_Columns;
            var width = k_Columns * k_SlotWidth + (k_Columns - 1) * k_Gap + 32f;
            var height = rows * k_SlotHeight + (rows - 1) * k_Gap + 130f + (inventory.Pending != null ? 56f : 0f);
            var area = new Rect((UiTheme.Width - width) * 0.5f, (UiTheme.Height - height) * 0.5f, width, height);
            UiTheme.Panel(area);

            GUI.Label(new Rect(area.x + 16f, area.y + 10f, area.width - 32f, 30f), $"Evner · {inventory.Count}/{inventory.SlotCount}", UiTheme.Heading);

            var top = area.y + 46f;
            var pending = inventory.Pending;
            if (pending != null)
            {
                GUI.Label(new Rect(area.x + 16f, top, area.width - 200f, 48f),
                    $"Ny evne: {pending.Name} ({AbilityDefinition.RarityName(pending.Rarity).ToLowerInvariant()}). Klik en plads for at bytte, eller smid den væk.",
                    UiTheme.Body);
                if (UiTheme.Button(new Rect(area.xMax - 176f, top + 4f, 160f, 36f), "Smid væk"))
                {
                    m_Network.RequestResolve(-1);
                    m_Acted = true;
                }

                top += 56f;
            }

            var hover = -1;
            var now = Time.timeAsDouble;
            for (var i = 0; i < inventory.SlotCount; i++)
            {
                var column = i % k_Columns;
                var row = i / k_Columns;
                var rect = new Rect(area.x + 16f + column * (k_SlotWidth + k_Gap), top + row * (k_SlotHeight + k_Gap), k_SlotWidth, k_SlotHeight);
                var ability = inventory.Get(i);

                if (rect.Contains(Event.current.mousePosition))
                {
                    hover = i;
                }

                var cooldown = inventory.CooldownLeft(i, now);
                var usable = pending != null ? inventory.CanReplace(i, pending) : ability != null && cooldown <= 0f;
                var label = ability == null
                    ? "Tom plads"
                    : $"{ability.Name}\n{(cooldown > 0f ? $"Klar om {Mathf.CeilToInt(cooldown)} s" : AbilityDefinition.RarityName(ability.Rarity))}";

                var previousEnabled = GUI.enabled;
                var previousColor = GUI.contentColor;
                GUI.enabled = usable;
                GUI.contentColor = ability == null ? UiTheme.SmokeBlue : RarityColor(ability.Rarity);
                if (i == m_Hover && usable)
                {
                    GUI.backgroundColor = UiTheme.PrintYellow;
                }

                if (UiTheme.Button(rect, label))
                {
                    if (pending != null)
                    {
                        m_Network.RequestResolve(i);
                    }
                    else
                    {
                        m_Network.RequestUse(i);
                    }

                    m_Acted = true;
                }

                GUI.backgroundColor = Color.white;
                GUI.contentColor = previousColor;
                GUI.enabled = previousEnabled;
            }

            m_Hover = hover;

            var hovered = m_Hover >= 0 ? inventory.Get(m_Hover) : null;
            var infoTop = top + rows * (k_SlotHeight + k_Gap);
            GUI.Label(new Rect(area.x + 16f, infoTop, area.width - 32f, 40f),
                hovered != null ? $"{hovered.Name}: {hovered.Description}" : "Hold X, peg på en evne og slip for at bruge den.", UiTheme.Small);
        }

        static Color RarityColor(AbilityRarity rarity)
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
    }
}
