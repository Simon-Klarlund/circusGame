using CircusGame.Abilities;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Show;
using CircusGame.Stage;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.UI
{
    /// <summary>
    /// The hotbar at the bottom centre (UI-10, CH-9): one hands slot that shows what the local player carries (a
    /// back room item, the show pack or the ladder) and six quick slots for the first six abilities, used with the
    /// number keys 1 to 6. Under it sits the held item's name with its drop key, above it the next-step hint. It
    /// only reads state other systems already sync and only sends the existing ability "use" request, so it adds
    /// no network traffic. The full 12-slot view is <see cref="InventoryScreen"/> (I).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HotbarHud : MonoBehaviour
    {
        /// <summary>Number of ability quick slots on the bar.</summary>
        public const int QuickSlots = 6;

        const float k_Slot = 52f;
        const float k_Gap = 6f;
        const float k_HandsGap = 16f;
        const float k_Bottom = 14f;

        static HotbarHud s_Instance;
        static bool s_Visible;

        InputAction[] m_Keys;
        GUIStyle m_Number;
        GUIStyle m_Label;
        GUIStyle m_Cooldown;
        Texture2D m_SlotTexture;
        Texture2D m_SlotSelected;

        /// <summary>
        /// Height the bar takes at the bottom of the 720 px reference screen, so other bottom-centre HUD (show
        /// controls, onboarding) can sit above it. Zero while the bar is hidden.
        /// </summary>
        public static float ReservedHeight => s_Visible ? k_Slot + k_Bottom + 30f : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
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

        void Awake()
        {
            m_Keys = new InputAction[QuickSlots];
            for (var i = 0; i < QuickSlots; i++)
            {
                m_Keys[i] = new InputAction($"Hotbar{i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");
            }
        }

        void OnEnable()
        {
            foreach (var key in m_Keys)
            {
                key.Enable();
            }
        }

        void OnDisable()
        {
            foreach (var key in m_Keys)
            {
                key.Disable();
            }

            s_Visible = false;
        }

        void OnDestroy()
        {
            foreach (var key in m_Keys)
            {
                key.Dispose();
            }
        }

        void Update()
        {
            s_Visible = ShouldShow();
            if (!s_Visible || Cursor.lockState != CursorLockMode.Locked || UiMenus.OwnsCursor || StageBuilding())
            {
                return;
            }

            var abilities = AbilityNetwork.Current;
            if (abilities == null || abilities.Mine == null)
            {
                return;
            }

            for (var i = 0; i < QuickSlots; i++)
            {
                if (m_Keys[i].WasPressedThisFrame() && abilities.Mine.Get(i) != null)
                {
                    abilities.RequestUse(i);
                    UiTheme.PlayClick();
                }
            }
        }

        static bool ShouldShow()
        {
            return FirstPersonPlayer.Local != null && !LoadingScreen.IsShowing && !UiMenus.AnyOpen && !WardrobeMenu.AnyOpen;
        }

        // The stage builder uses the number keys to pick parts.
        static bool StageBuilding()
        {
            return StageBuilderTool.AnyActive;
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

            var abilities = AbilityNetwork.Current;
            var inventory = abilities != null ? abilities.Mine : null;
            var quick = inventory != null ? Mathf.Min(QuickSlots, inventory.SlotCount) : QuickSlots;

            var total = k_Slot + k_HandsGap + quick * k_Slot + (quick - 1) * k_Gap;
            var x = (UiTheme.Width - total) * 0.5f;
            var y = UiTheme.Height - k_Bottom - k_Slot - 22f;

            // Hands.
            var held = Held(out var heldName, out var heldDetail, out var icon, out var dropHint);
            var hands = new Rect(x, y, k_Slot, k_Slot);
            GUI.DrawTexture(hands, held ? m_SlotSelected : m_SlotTexture);
            DrawIcon(hands, icon, held ? 1f : 0.6f);
            x += k_Slot + k_HandsGap;

            // Ability quick slots.
            var now = Time.timeAsDouble;
            for (var i = 0; i < quick; i++)
            {
                var rect = new Rect(x, y, k_Slot, k_Slot);
                GUI.DrawTexture(rect, m_SlotTexture);
                var ability = inventory != null ? inventory.Get(i) : null;
                if (ability != null)
                {
                    var previous = GUI.color;
                    GUI.color = RarityColor(ability.Rarity);
                    var star = UiTheme.Assets != null ? UiTheme.Assets.Star : null;
                    if (star != null)
                    {
                        GUI.DrawTexture(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, rect.height - 24f), star, ScaleMode.ScaleToFit);
                    }

                    GUI.color = previous;
                    GUI.Label(new Rect(rect.x + 2f, rect.yMax - 16f, rect.width - 4f, 14f), Initials(ability.Name), m_Label);

                    var cooldown = inventory.CooldownLeft(i, now);
                    if (cooldown > 0f)
                    {
                        var fraction = ability.CooldownSeconds > 0f ? Mathf.Clamp01(cooldown / ability.CooldownSeconds) : 1f;
                        GUI.color = new Color(0f, 0f, 0f, 0.6f * previous.a);
                        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height * (1f - fraction), rect.width, rect.height * fraction), Texture2D.whiteTexture);
                        GUI.color = previous;
                        GUI.Label(rect, Mathf.CeilToInt(cooldown).ToString(), m_Cooldown);
                    }
                }

                GUI.Label(new Rect(rect.x + 4f, rect.y + 2f, 14f, 14f), (i + 1).ToString(), m_Number);
                x += k_Slot + k_Gap;
            }

            // Held item name + drop key under the bar, next-step hint above it.
            var line = held ? (dropHint != null ? $"{heldName} · {dropHint}" : heldName) : null;
            if (line != null)
            {
                UiTheme.KeyHints(UiTheme.Width * 0.5f, UiTheme.Height - 2f, 600f, line);
            }

            if (!string.IsNullOrEmpty(heldDetail))
            {
                UiTheme.Shadowed(new Rect(UiTheme.Width * 0.5f - 300f, y - 20f, 600f, 18f), heldDetail, m_Label, 1f);
            }
        }

        // What the local player carries: a back room item first, then the show's pack, then the ladder.
        static bool Held(out string name, out string detail, out Texture2D icon, out string dropHint)
        {
            name = null;
            detail = null;
            dropHint = null;
            icon = ItemIcons.Hand;

            var backRoom = BackRoomNetwork.Current;
            var factory = backRoom != null ? backRoom.Factory : null;
            if (factory != null)
            {
                var item = factory.GetHeld(backRoom.LocalClientId);
                if (!item.IsEmpty)
                {
                    name = item.DisplayName;
                    icon = ItemIcons.For(item.Kind);
                    dropHint = "G: Drop";
                    detail = BackRoomFactory.NextStepHint(item);
                    return true;
                }
            }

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

        /// <summary>Two-letter tag for an ability slot until abilities get icons.</summary>
        public static string Initials(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            var words = name.Split(' ');
            return words.Length >= 2 && words[1].Length > 0
                ? $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}"
                : name.Length > 4 ? name.Substring(0, 4) : name;
        }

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
            m_Number ??= UiTheme.HudStyle(10, UiTheme.PrintYellow, TextAnchor.UpperLeft, true);
            m_Label ??= UiTheme.HudStyle(10, UiTheme.Paper, TextAnchor.MiddleCenter);
            m_Cooldown ??= UiTheme.HudStyle(18, UiTheme.Paper, TextAnchor.MiddleCenter, true);
            if (m_SlotTexture == null)
            {
                m_SlotTexture = UiTheme.SlotTexture(false);
                m_SlotSelected = UiTheme.SlotTexture(true);
            }
        }
    }
}
