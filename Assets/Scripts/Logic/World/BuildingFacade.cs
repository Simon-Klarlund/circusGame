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

        /// <summary>The turret of a corner-style neoclassical building (#449): wide ones with style 7 of 8 (about one in eight).</summary>
        public static bool HasTurret(TownBuilding b)
        {
            var q = Quantized(b);
            return q.Kind == BuildingKind.Neoclassical && q.Width >= 15f && q.Style % 8 == 7;
        }

        public const float TurretRadius = 1.6f;

        /// <summary>Local x of the turret's centre (it stands on the front-right corner; its front bulges 0.5 m out of the wall).</summary>
        public static float TurretX(TownBuilding b) => Quantized(b).Width * 0.5f - 1.7f;

        /// <summary>Floors, columns and column spacing of a neoclassical front (quantised size), shared by the mesh and the night windows.</summary>
        public static (int Floors, int Cols, float Step) NeoBays(TownBuilding b)
        {
            var q = Quantized(b);
            var cols = Math.Max(3, (int)Math.Round(q.Width / 3.4f));
            return (Math.Max(2, (int)Math.Round(q.Height / 3.6f)), cols, q.Width * 0.9f / cols);
        }

        /// <summary>A bay the turret stands in front of has no window of its own.</summary>
        public static bool NeoBayHidden(TownBuilding b, float u) => HasTurret(b) && Math.Abs(u - TurretX(b)) < 2.4f;

        /// <summary>
        /// The panes that light up at night, as (x, y, width, height) on the front of the exact-size building: the framed windows of houses,
        /// shops and taverns, or the arches and upper windows of a neoclassical front.
        /// </summary>
        public static List<(float X, float Y, float W, float H)> LitWindows(TownBuilding b)
        {
            var list = new List<(float, float, float, float)>();
            if (b.Kind != BuildingKind.Neoclassical)
            {
                foreach (var (x, y) in Windows(b))
                {
                    list.Add((x, y, 0.8f, 1.1f));
                }

                return list;
            }

            var q = Quantized(b);
            var (floors, cols, step) = NeoBays(b);
            float fh = q.Height / floors, sx = b.Width / q.Width, sy = b.Height / q.Height;
            for (var c = 0; c < cols; c++)
            {
                var u = (c + 0.5f - cols * 0.5f) * step;
                if (NeoBayHidden(b, u))
                {
                    continue;
                }

                list.Add((u * sx, (0.15f + fh * 0.8f * 0.4f) * sy, step * 0.45f * sx, fh * 0.5f * sy));
                for (var floor = 1; floor < floors; floor++)
                {
                    list.Add((u * sx, (floor * fh + fh * 0.5f) * sy, 1f, 1.7f));
                }
            }

            return list;
        }

        /// <summary>
        /// The panes on the back wall that light up at night, as (x, y, width, height) with x along the back wall's own right (the front's -x):
        /// the plain back windows <c>BuildingDetail</c> frames on houses, rows, taverns, bakeries and neoclassical blocks. Empty for other kinds.
        /// </summary>
        public static List<(float X, float Y, float W, float H)> LitBackWindows(TownBuilding b)
        {
            var list = new List<(float, float, float, float)>();
            if (b.Kind != BuildingKind.Neoclassical)
            {
                if (BuildingMeshes.HasDetail(b.Kind))
                {
                    foreach (var (x, y) in Windows(b))
                    {
                        list.Add((x, y, 0.8f, 1.1f));
                    }
                }

                return list;
            }

            // Mirrors BuildingDetail.Neoclassical's back bays (one per 5.5 m, upper floors) on the quantised mesh, stretched to the exact size.
            var q = Quantized(b);
            var floors = NeoBays(b).Floors;
            var bays = Math.Max(1, (int)(q.Width / 5.5f));
            float step = q.Width / bays, fh = q.Height / floors, sx = b.Width / q.Width, sy = b.Height / q.Height;
            for (var i = 0; i < bays; i++)
            {
                var u = (i + 0.5f - bays * 0.5f) * step;
                for (var floor = 1; floor < floors; floor++)
                {
                    list.Add((u * sx, (floor * fh + fh * 0.5f) * sy, 1f, 1.7f));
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
