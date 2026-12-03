using System;

namespace CircusGame.UI
{
    /// <summary>A plain rectangle in the HUD's virtual pixels (y grows downwards), so the layout needs no UnityEngine.</summary>
    public readonly struct HudRect
    {
        public HudRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }
        public float Right => X + Width;
        public float Bottom => Y + Height;

        /// <summary>True when the two rectangles share area (touching edges do not count).</summary>
        public bool Overlaps(HudRect other) =>
            X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

        /// <summary>True when this rectangle lies fully inside a screen of the given size.</summary>
        public bool FitsIn(float width, float height) => X >= 0f && Y >= 0f && Right <= width && Bottom <= height;
    }

    /// <summary>
    /// The one HUD layout (#475, #471): fixed zones for every piece of the in-game HUD, worked out from the virtual
    /// screen size that <c>UiTheme.BeginScaled</c> gives (720 px tall at UI scale 1, so 480 to 960 px tall at scales 1.5
    /// to 0.75). No two zones overlap at any supported size, so a HUD piece that stays inside its zone can never cover
    /// another one. Top: objective line, clock, dev hints, banner. Sides: notices (tips, notes) on the left and the wallet
    /// on the right, beside the hotbar when the screen is wide enough and above it when not. Centre-low: the prompt.
    /// Bottom: the hotbar with its held-item line. Every number is here; the minimum supported size is
    /// <see cref="MinWidth"/> x <see cref="MinHeight"/>.
    /// </summary>
    public sealed class HudLayout
    {
        public const float MinWidth = 768f;
        public const float MinHeight = 480f;
        public const float Margin = 16f;
        public const float Gap = 8f;

        public const float ClockWidth = 232f;
        public const float ClockHeight = 120f;
        public const float ObjectiveHeight = 46f;
        public const float DevHintsHeight = 68f;
        public const float BannerHeight = 74f;
        public const float HotbarWidth = 640f;
        public const float HotbarHeight = 118f;
        public const float WalletWidth = 220f;
        public const float WalletHeight = 118f;
        public const float NoticesHeight = 150f;
        public const float PromptMinWidth = 280f;
        public const float PromptHeight = 110f;

        const float k_ObjectiveTop = 14f;
        const float k_ColumnMaxWidth = 300f;

        HudLayout()
        {
        }

        /// <summary>Top-right clock panel (with room for the sleep button at night).</summary>
        public HudRect Clock { get; private set; }

        /// <summary>The objective line, top, left of the clock; long text wraps to two rows.</summary>
        public HudRect Objective { get; private set; }

        /// <summary>Developer key hints, under the objective (dev builds only).</summary>
        public HudRect DevHints { get; private set; }

        /// <summary>The full-width announcement band under the clock.</summary>
        public HudRect Banner { get; private set; }

        /// <summary>Left column: onboarding tip card and the short notes ("Press B ..."), bottom aligned.</summary>
        public HudRect Notices { get; private set; }

        /// <summary>Crew wallet, right column.</summary>
        public HudRect Wallet { get; private set; }

        /// <summary>Centre between the side columns, low: interact prompts stack here.</summary>
        public HudRect Prompt { get; private set; }

        /// <summary>Bottom centre: bag slots, ability strip and the held-item line, with the next-step hint above the slots.</summary>
        public HudRect Hotbar { get; private set; }

        /// <summary>Where a pinned waypoint marker may sit: below the objective, above the hotbar.</summary>
        public HudRect WaypointArea { get; private set; }

        /// <summary>All zones, for tests.</summary>
        public HudRect[] All => new[] { Clock, Objective, DevHints, Banner, Notices, Wallet, Prompt, Hotbar };

        /// <summary>Works the zones out for a virtual screen. Sizes below the minimum are treated as the minimum.</summary>
        public static HudLayout Compute(float width, float height)
        {
            width = Math.Max(width, MinWidth);
            height = Math.Max(height, MinHeight);

            var clock = new HudRect(width - Margin - ClockWidth, Margin, ClockWidth, ClockHeight);
            var objectiveWidth = clock.X - Gap - Margin;
            var objective = new HudRect(Margin, k_ObjectiveTop, objectiveWidth, ObjectiveHeight);
            var devHints = new HudRect(Margin, objective.Bottom + 4f, objectiveWidth, DevHintsHeight);
            var banner = new HudRect(0f, clock.Bottom + Gap, width, BannerHeight);
            var hotbar = new HudRect((width - HotbarWidth) * 0.5f, height - HotbarHeight, HotbarWidth, HotbarHeight);

            // Side columns leave the centre at least PromptMinWidth for prompts.
            var column = Math.Min(k_ColumnMaxWidth, (width - PromptMinWidth) * 0.5f - Margin - Gap);
            var top = banner.Bottom + Gap;
            var bottom = hotbar.Y - Gap;

            // Beside the hotbar when it clears it, otherwise stacked above it.
            var noticesHeight = Math.Min(NoticesHeight, bottom - top);
            var noticesBeside = hotbar.X - Gap >= Margin + column;
            var notices = new HudRect(Margin, noticesBeside ? height - Margin - noticesHeight : bottom - noticesHeight, column, noticesHeight);

            var walletWidth = Math.Min(WalletWidth, column);
            var walletBeside = hotbar.Right + Gap <= width - Margin - walletWidth;
            var wallet = new HudRect(width - Margin - walletWidth, walletBeside ? height - Margin - WalletHeight : bottom - WalletHeight, walletWidth, WalletHeight);

            var promptX = Margin + column + Gap;
            var promptY = Math.Max(height * 0.5f + 28f, banner.Bottom + Gap);
            var prompt = new HudRect(promptX, promptY, width - Margin - column - Gap - promptX, Math.Min(PromptHeight, bottom - promptY));

            var layout = new HudLayout();
            layout.Clock = clock;
            layout.Objective = objective;
            layout.DevHints = devHints;
            layout.Banner = banner;
            layout.Notices = notices;
            layout.Wallet = wallet;
            layout.Prompt = prompt;
            layout.Hotbar = hotbar;
            layout.WaypointArea = new HudRect(Margin, objective.Bottom + Gap, width - 2f * Margin, bottom - objective.Bottom - Gap);
            return layout;
        }
    }
}
