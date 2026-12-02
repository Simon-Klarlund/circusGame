using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>
    /// Where the openings and the chimney of a <see cref="TownBuilding"/> are (#437), so the house meshes, the night windows
    /// (<c>TownWindows</c>) and the chimney smoke (<c>TownSmoke</c>) agree. House meshes are cached per quantised size
    /// (<see cref="Quantized"/>) and stretched to the exact size, so everything here is a fraction of the width and keeps working.
    /// </summary>
    public static class BuildingFacade
    {
        public const float SizeStep = 0.5f;
        public const float HeightStep = 0.1f;

        /// <summary>The building with width and depth rounded to 0.5 m and height to 0.1 m (rounding twice changes nothing).</summary>
        public static TownBuilding Quantized(TownBuilding b) => new TownBuilding(b.Kind, b.X, b.Z, Round(b.Width, SizeStep), Round(b.Depth, SizeStep),
            Round(b.Height, HeightStep), b.Roof, b.Yaw, b.Style, b.Awning, b.District);

        static float Round(float value, float step) => (float)Math.Round(value / step) * step;

        /// <summary>Kinds with lit windows at night and window frames on the front.</summary>
        public static bool HasWindows(BuildingKind kind) =>
            kind == BuildingKind.House || kind == BuildingKind.Row || kind == BuildingKind.Tavern || kind == BuildingKind.Bakery;

        /// <summary>Local X of the front door (shops and houses; the warehouse gate is in the middle).</summary>
        public static float DoorX(TownBuilding b) => b.Kind == BuildingKind.Warehouse ? 0f : Math.Min(b.Width * 0.25f, 1.5f);

        /// <summary>
        /// Window centres on the front as (local x, y). The count follows the quantised size; x is a share of this building's width.
        /// Ground-floor windows that would sit on the door are left out.
        /// </summary>
        public static List<(float X, float Y)> Windows(TownBuilding b)
        {
            var list = new List<(float, float)>();
            if (!HasWindows(b.Kind))
            {
                return list;
            }

            var q = Quantized(b);
            var columns = q.Width > 7f ? 3 : 2;
            for (var floor = 0; floor < q.Floors; floor++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var x = ((column + 0.5f) / columns - 0.5f) * b.Width * 0.8f;
                    if (floor == 0 && Math.Abs(x - DoorX(b)) < 1.1f)
                    {
                        continue;
                    }

                    list.Add((x, 1.6f + 3f * floor));
                }
            }

            return list;
        }

        /// <summary>How far the roof rises above the walls.</summary>
        public static float RoofRise(TownBuilding b)
        {
            switch (b.Kind)
            {
                case BuildingKind.Tower: return b.Width * 1.3f;
                case BuildingKind.Church: return b.Width * 0.38f;
                case BuildingKind.Warehouse: return 2.2f;
                case BuildingKind.Mill: return 3.5f;
                case BuildingKind.Kiosk: return 0.9f;
                case BuildingKind.Shed: return 0.5f;
                default: return b.Roof == RoofKind.Pitched ? Math.Max(1.2f, Math.Min(3f, b.Depth * 0.3f)) : 0.9f;
            }
        }

        /// <summary>True when the roof is a gable or hip over a house, shop or tavern, so it carries a chimney.</summary>
        public static bool HasChimney(TownBuilding b) =>
            (b.Kind == BuildingKind.House || b.Kind == BuildingKind.Row || b.Kind == BuildingKind.Tavern || b.Kind == BuildingKind.Bakery) && b.Roof == RoofKind.Pitched;

        /// <summary>The chimney's local x and z, off the ridge on the back slope, and the height of its top.</summary>
        public static (float X, float Z, float Top) Chimney(TownBuilding b) =>
            (b.Width * 0.15f, -b.Depth * 0.2f, b.Height + RoofRise(b) + 0.7f);

        /// <summary>Hip roof rather than gable: bakeries and one house in four.</summary>
        public static bool IsHip(TownBuilding b) =>
            b.Kind == BuildingKind.Bakery || b.Kind == BuildingKind.Neoclassical || (b.Kind == BuildingKind.House && b.Roof == RoofKind.Pitched && b.Style % 4 == 3);

        /// <summary>Shutters beside the windows of about half the houses.</summary>
        public static bool HasShutters(TownBuilding b) => (b.Kind == BuildingKind.House || b.Kind == BuildingKind.Row) && b.Style % 4 >= 1 && b.Style % 4 <= 2;
    }
}
