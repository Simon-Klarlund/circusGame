using CircusGame.Night;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// One place that knows which mouse-driven panels are open (phone, wardrobe, rolling table), so they stop
    /// fighting over the cursor (UI-7): a panel that closes only locks the mouse again when no other panel is open
    /// and there still is a local player, and the Esc toggle in <see cref="FirstPersonPlayer"/> leaves the cursor
    /// alone while a panel owns it.
    /// </summary>
    public static class UiMenus
    {
        public static bool PhoneOpen { get; set; }
        public static bool WardrobeOpen { get; set; }
        public static bool AbilitiesOpen { get; set; }

        /// <summary>True while the inventory screen (I) is open (UI-10).</summary>
        public static bool InventoryOpen { get; set; }

        /// <summary>True while Viorel's manual is open (LOT-2).</summary>
        public static bool ManualOpen { get; set; }

        /// <summary>True while the full-screen map (M) is open (#497).</summary>
        public static bool MapOpen { get; set; }

        /// <summary>True while the build menu for the lot's decor is open (#502).</summary>
        public static bool DecorOpen { get; set; }

        /// <summary>True while the host has the day board in hand to launder (L).</summary>
        public static bool DayBoardOpen { get; set; }
        /// <summary>True while the demo-end screen is up (#6).</summary>
        public static bool DemoEndOpen { get; set; }
        /// <summary>True while the pre-game lobby covers the screen (CH-2).</summary>
        public static bool LobbyOpen { get; set; }

        /// <summary>True while the show plan on the planning bench is open (SP-2).</summary>
        public static bool PlanOpen { get; set; }

        static int s_LastCloseFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PhoneOpen = false;
            WardrobeOpen = false;
            DayBoardOpen = false;
            DemoEndOpen = false;
            LobbyOpen = false;
            AbilitiesOpen = false;
            InventoryOpen = false;
            ManualOpen = false;
            MapOpen = false;
            DecorOpen = false;
            s_LastCloseFrame = -1;
        }

        /// <summary>
        /// True in the frame a panel closed. The Esc that closed it must not also toggle the cursor in
        /// <see cref="FirstPersonPlayer"/>, whichever script happens to update first.
        /// </summary>
        public static bool ClosedThisFrame => s_LastCloseFrame == Time.frameCount;

        /// <summary>True while a panel owns the mouse, or one just closed this frame.</summary>
        public static bool OwnsCursor => AnyOpen || ClosedThisFrame;

        /// <summary>True when a new panel may open: not asleep and not in the middle of rolling.</summary>
        public static bool CanOpenPanel
        {
            get
            {
                var cycle = CircusGame.DayNight.DayNightCycle.Current;
                return !RollingActive && (cycle == null || !cycle.IsAsleep);
            }
        }

        public static bool RollingActive => RollingMinigame.Current != null && RollingMinigame.Current.IsActive;

        /// <summary>True while any panel that needs a free mouse is open.</summary>
        public static bool AnyOpen => PhoneOpen || WardrobeOpen || DayBoardOpen || AbilitiesOpen || InventoryOpen || ManualOpen || MapOpen || DecorOpen || DemoEndOpen || LobbyOpen || PlanOpen || RollingActive;

        /// <summary>Locks the mouse for first-person play unless another panel still needs it or there is no player.</summary>
        public static void RelockCursor()
        {
            s_LastCloseFrame = Time.frameCount;
            if (AnyOpen || FirstPersonPlayer.Local == null)
            {
                return;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <summary>Frees the mouse for a panel.</summary>
        public static void FreeCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
