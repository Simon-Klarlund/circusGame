using System;
using System.Globalization;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>
    /// One building as four meshes in house-local coordinates (origin on the ground at the centre, +Z front): the chamfered
    /// <see cref="Walls"/>, the <see cref="Roof"/> with chimney, the <see cref="Trim"/> (plinth, door, window frames and sills,
    /// shutters, kind-specific details) and the striped <see cref="Awning"/>. Each is drawn with its own tint, so the vertex shade
    /// does the painting and a few materials serve the whole town.
    /// </summary>
    public sealed class BuildingParts
    {
        public readonly MeshData Walls = new MeshData();
        public readonly MeshData Roof = new MeshData();
        public readonly MeshData Trim = new MeshData();
        public readonly MeshData Awning = new MeshData();

        public int TriangleCount => Walls.TriangleCount + Roof.TriangleCount + Trim.TriangleCount + Awning.TriangleCount;
    }

    /// <summary>
    /// Builds the stylised town buildings (#437): bevelled walls, overhanging roofs (gable, hip, lean-to, parapet) with a slight sag
    /// and tilt, a dark plinth, door and window frames with sills, shutters, chimneys and awnings, plus a few details that give each
    /// landmark its silhouette (church, bell tower, tavern, bakery, kiosk, warehouse). Engine-free; Runtime caches one Unity mesh per
    /// <see cref="Key"/> and stretches it to the exact size.
    /// </summary>
    public static class BuildingMeshes
    {
        /// <summary>Soft upper limit for one ordinary house, a few hundred triangles; landmarks may go to <see cref="LandmarkTriangles"/>.</summary>
        public const int HouseTriangles = 1200;

        public const int LandmarkTriangles = 2000;

        const float k_Glass = 0.14f;

        /// <summary>The cache key: everything the mesh depends on, with sizes already quantised.</summary>
        public static string Key(TownBuilding b)
        {
            var q = BuildingFacade.Quantized(b);
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2:0.0}|{3:0.0}|{4:0.0}|{5}|{6}", q.Kind, q.Roof, q.Width, q.Depth, q.Height, q.Style % 4, q.Awning);
        }

        public static BuildingParts Build(TownBuilding building)
        {
            var q = BuildingFacade.Quantized(building);
            var p = new BuildingParts();
            float w = q.Width, d = q.Depth, h = q.Height;

            SolidShapes.ChamferBox(p.Walls, 0f, 0f, 0f, w, h, d, q.Kind == BuildingKind.Shed ? 0.08f : 0.18f, 0.9f);
            // Grime climbs the wall a little, darkest at the ground.
            p.Walls.ScaleShade((x, y, z) => 0.7f + 0.3f * Math.Min(1f, y / 1.8f));
            p.Walls.RecalculateNormals();
            if (q.Kind == BuildingKind.Pier)
            {
                return p;
            }

            SolidShapes.Box(p.Trim, WallFrame.World, -w * 0.5f - 0.07f, w * 0.5f + 0.07f, 0f, 0.5f, -d * 0.5f - 0.07f, d * 0.5f + 0.07f, 0.55f, true, false);
            AddRoof(p, q);
            switch (q.Kind)
            {
                case BuildingKind.Church:
                    AddChurch(p, q);
                    break;
                case BuildingKind.Tower:
                    AddBellTower(p, q);
                    break;
                case BuildingKind.Warehouse:
                    AddWarehouse(p, q);
                    break;
                case BuildingKind.Kiosk:
                    AddKiosk(p, q);
                    break;
                case BuildingKind.Shed:
                    break;
                default:
                    AddDoor(p, q);
                    AddWindows(p, q);
                    if (q.Kind == BuildingKind.Tavern)
                    {
                        AddTavern(p, q);
                    }
                    else if (q.Kind == BuildingKind.Bakery)
                    {
                        AddBakery(p, q);
                    }

                    break;
            }

            if (q.Awning && q.Kind != BuildingKind.Shed)
            {
                if (q.Kind == BuildingKind.Kiosk)
                {
                    AddAwning(p.Awning, 2.4f, d * 0.5f, 2.55f, 0.4f, 1.0f);
                }
                else
                {
                    AddAwning(p.Awning, Math.Max(1.5f, w * 0.8f), d * 0.5f, 3f, 0.5f, 1.3f);
                }
            }

            p.Trim.RecalculateNormals();
            p.Roof.RecalculateNormals();
            return p;
        }

        static void AddRoof(BuildingParts p, TownBuilding q)
        {
            float w = q.Width, d = q.Depth, h = q.Height;
            var rise = BuildingFacade.RoofRise(q);
            var variant = q.Style % 4;
            var tilt = (variant - 1.5f) * 0.45f;
            var sag = 0.05f + 0.03f * variant;
            MeshData roof;
            switch (q.Kind)
            {
                case BuildingKind.Tower:
                    roof = RoofMeshes.Hip(w, d, rise, 0.35f, 0.3f, 0f);
                    break;
                case BuildingKind.Church:
                    roof = RoofMeshes.Gable(d, w, rise, 0.5f, 0.35f, 0.12f, tilt * 0.5f);
                    roof.RotateY(90f);
                    break;
                case BuildingKind.Kiosk:
                    roof = RoofMeshes.Hip(w, d, rise, 0.4f, 0.2f, 0f);
                    break;
                case BuildingKind.Shed:
                    roof = RoofMeshes.LeanTo(w, d, rise, 0.25f, 0.15f, tilt);
                    break;
                default:
                    if (q.Roof == RoofKind.Pitched)
                    {
                        roof = BuildingFacade.IsHip(q)
                            ? RoofMeshes.Hip(w, d, rise, 0.45f, 0.28f, tilt)
                            : RoofMeshes.Gable(w, d, rise, q.Kind == BuildingKind.Warehouse ? 0.45f : 0.5f, 0.28f, sag, tilt);
                    }
                    else
                    {
                        roof = variant == 0 && q.Kind != BuildingKind.Warehouse
                            ? RoofMeshes.LeanTo(w, d, rise, 0.3f, 0.2f, tilt)
                            : RoofMeshes.Parapet(w, d);
                    }

                    break;
            }

            roof.Translate(0f, h, 0f);
            p.Roof.Append(roof);

            if (BuildingFacade.HasChimney(q))
            {
                var (cx, cz, top) = BuildingFacade.Chimney(q);
                var size = q.Kind == BuildingKind.Bakery ? 1f : 0.7f;
                SolidShapes.Block(p.Roof, cx, h, cz, size, top - h, size, 0.78f, false);
                SolidShapes.Block(p.Roof, cx, top, cz, size + 0.22f, 0.16f, size + 0.22f, 0.95f, false);
            }
        }

        static void AddDoor(BuildingParts p, TownBuilding q)
        {
            var f = WallFrame.FrontWall(q.Depth);
            var x = BuildingFacade.DoorX(q);
            SolidShapes.RingFrame(p.Trim, f, x, 1.1f, 1.5f, 2.3f, 1f, 2.1f, 0.1f, 0.9f);
            SolidShapes.Pane(p.Trim, f, x, 1.1f, 1f, 2.1f, 0.02f, 0.38f);
            SolidShapes.Box(p.Trim, f, x - 0.75f, x + 0.75f, 0f, 0.14f, 0f, 0.42f, 0.7f, false, false);
        }

        static void AddWindows(BuildingParts p, TownBuilding q)
        {
            var f = WallFrame.FrontWall(q.Depth);
            var shutters = BuildingFacade.HasShutters(q);
            foreach (var (x, y) in BuildingFacade.Windows(q))
            {
                SolidShapes.RingFrame(p.Trim, f, x, y, 1.1f, 1.4f, 0.9f, 1.2f, 0.08f, 0.95f);
                SolidShapes.Pane(p.Trim, f, x, y, 0.9f, 1.2f, 0.012f, k_Glass);
                SolidShapes.Box(p.Trim, f, x - 0.68f, x + 0.68f, y - 0.74f, y - 0.62f, 0f, 0.2f, 0.85f, false, true);
                if (shutters)
                {
                    SolidShapes.Box(p.Trim, f, x - 1.05f, x - 0.58f, y - 0.7f, y + 0.7f, 0f, 0.05f, 0.7f, false, false);
                    SolidShapes.Box(p.Trim, f, x + 0.58f, x + 1.05f, y - 0.7f, y + 0.7f, 0f, 0.05f, 0.7f, false, false);
                }
            }
        }

        // A hanging sign on a bracket, a porch roof on two posts and a barrel by the door.
        static void AddTavern(BuildingParts p, TownBuilding q)
        {
            var f = WallFrame.FrontWall(q.Depth);
            var door = BuildingFacade.DoorX(q);
            var sign = -q.Width * 0.5f + 0.5f;
            SolidShapes.Box(p.Trim, f, sign - 0.04f, sign + 0.04f, 3.95f, 4.03f, 0f, 1.1f, 0.6f, false, true);
            SolidShapes.Box(p.Trim, f, sign - 0.05f, sign + 0.05f, 3.2f, 3.95f, 0.35f, 1.05f, 0.95f);
            SolidShapes.Box(p.Trim, f, door - 1.15f - 0.07f, door - 1.15f + 0.07f, 0f, 2.75f, 1.4f, 1.55f, 0.85f, true, false);
            SolidShapes.Box(p.Trim, f, door + 1.15f - 0.07f, door + 1.15f + 0.07f, 0f, 2.75f, 1.4f, 1.55f, 0.85f, true, false);
            var porch = RoofMeshes.LeanTo(2.6f, 1.4f, 0.5f, 0.1f, 0.12f, 0f);
            porch.Translate(door, 2.75f, q.Depth * 0.5f + 0.8f);
            p.Roof.Append(porch);
            SolidShapes.ChamferBox(p.Trim, door + 1.9f, 0f, q.Depth * 0.5f + 0.45f, 0.75f, 0.95f, 0.75f, 0.1f, 0.7f);
        }

        // A loaf-shaped sign over the door.
        static void AddBakery(BuildingParts p, TownBuilding q)
        {
            SolidShapes.ChamferBox(p.Trim, BuildingFacade.DoorX(q), 2.5f, q.Depth * 0.5f + 0.3f, 1f, 0.4f, 0.35f, 0.09f, 1f);
        }

        // A serving hatch with a counter and a sign board.
        static void AddKiosk(BuildingParts p, TownBuilding q)
        {
            var f = WallFrame.FrontWall(q.Depth);
            SolidShapes.RingFrame(p.Trim, f, 0f, 1.55f, 1.2f, 1.4f, 0.8f, 1f, 0.1f, 0.9f);
            SolidShapes.Pane(p.Trim, f, 0f, 1.55f, 1.4f, 0.8f, 0.02f, k_Glass);
            SolidShapes.Box(p.Trim, f, -0.95f, 0.95f, 0.96f, 1.04f, 0f, 0.45f, 0.9f, false, true);
            SolidShapes.Box(p.Trim, f, -0.9f, 0.9f, 2.2f, 2.5f, 0f, 0.07f, 0.95f, false, false);
        }

        // Long ribs like corrugated sheeting, a big gate and a vent on the ridge.
        static void AddWarehouse(BuildingParts p, TownBuilding q)
        {
            float w = q.Width, d = q.Depth, h = q.Height;
            var front = WallFrame.FrontWall(d);
            SolidShapes.RingFrame(p.Trim, front, 0f, 1.8f, 4.5f, 3.95f, 4f, 3.6f, 0.12f, 0.88f);
            SolidShapes.Pane(p.Trim, front, -1f, 1.8f, 1.95f, 3.6f, 0.03f, 0.5f);
            SolidShapes.Pane(p.Trim, front, 1f, 1.8f, 1.95f, 3.6f, 0.03f, 0.5f);
            SolidShapes.Box(p.Trim, front, -2f, 2f, 1.75f, 1.85f, 0f, 0.07f, 0.8f, false, false);
            var back = WallFrame.BackWall(d);
            for (var u = -w * 0.5f + 0.8f; u < w * 0.5f - 0.7f; u += 2.2f)
            {
                if (Math.Abs(u) > 2.9f)
                {
                    SolidShapes.Box(p.Trim, front, u - 0.07f, u + 0.07f, 0.5f, h - 0.25f, 0f, 0.1f, 0.8f, false, false);
                }

                SolidShapes.Box(p.Trim, back, u - 0.07f, u + 0.07f, 0.5f, h - 0.25f, 0f, 0.1f, 0.8f, false, false);
            }

            if (q.Roof == RoofKind.Pitched)
            {
                var top = h + BuildingFacade.RoofRise(q);
                SolidShapes.Block(p.Roof, 0f, top - 0.15f, 0f, 3f, 0.75f, 1f, 0.8f, false);
                SolidShapes.Block(p.Roof, 0f, top + 0.6f, 0f, 3.4f, 0.14f, 1.4f, 0.95f, false);
            }
        }

        // Pointed windows between buttresses, a rose window and a canopy over the door.
        static void AddChurch(BuildingParts p, TownBuilding q)
        {
            float w = q.Width, d = q.Depth, h = q.Height;
            var front = WallFrame.FrontWall(d);
            SolidShapes.RingFrame(p.Trim, front, 0f, 1.6f, 2.5f, 3.3f, 1.9f, 3f, 0.15f, 0.9f);
            SolidShapes.Pane(p.Trim, front, 0f, 1.55f, 1.9f, 3f, 0.03f, 0.35f);
            SolidShapes.ArchPane(p.Trim, front, 0f, 3.3f, 2.5f, 1.3f, 0.05f, 0.3f);
            SolidShapes.Disc(p.Trim, front, 0f, 6.4f, 1.1f, 0.12f, 10, 0.9f);
            SolidShapes.Disc(p.Trim, front, 0f, 6.4f, 0.75f, 0.14f, 10, k_Glass);
            SolidShapes.Box(p.Trim, front, -1.35f - 0.08f, -1.35f + 0.08f, 0f, 4.2f, 1.2f, 1.4f, 0.85f, true, false);
            SolidShapes.Box(p.Trim, front, 1.35f - 0.08f, 1.35f + 0.08f, 0f, 4.2f, 1.2f, 1.4f, 0.85f, true, false);
            var canopy = RoofMeshes.LeanTo(3.4f, 1.8f, 0.7f, 0.1f, 0.15f, 0f);
            canopy.Translate(0f, 4.4f, d * 0.5f + 0.75f);
            p.Roof.Append(canopy);

            var count = Math.Max(2, (int)((d - 2f) / 4.2f));
            var first = -d * 0.5f + 3f;
            var step = (d - 6f) / (count - 1);
            foreach (var side in new[] { WallFrame.LeftWall(w), WallFrame.RightWall(w) })
            {
                for (var k = 0; k < count; k++)
                {
                    var u = first + k * step;
                    SolidShapes.ArchPane(p.Trim, side, u, 2.6f, 1.5f, 3.6f, 0.03f, 0.95f);
                    SolidShapes.ArchPane(p.Trim, side, u, 2.75f, 1.1f, 3.2f, 0.05f, k_Glass);
                    SolidShapes.Box(p.Trim, side, u - 0.85f, u + 0.85f, 2.5f, 2.62f, 0f, 0.15f, 0.85f, false, true);
                }

                for (var k = 0; k <= count; k++)
                {
                    var u = first + (k - 0.5f) * step;
                    SolidShapes.Box(p.Trim, side, u - 0.28f, u + 0.28f, 0f, h - 1.2f, 0f, 0.55f, 0.85f, false, false);
                }
            }
        }

        // A cornice, pointed belfry openings, slits and a pinnacle on each corner.
        static void AddBellTower(BuildingParts p, TownBuilding q)
        {
            float w = q.Width, d = q.Depth, h = q.Height;
            SolidShapes.Block(p.Trim, 0f, h - 0.55f, 0f, w + 0.5f, 0.45f, d + 0.5f, 0.9f);
            foreach (var f in new[] { WallFrame.FrontWall(d), WallFrame.BackWall(d), WallFrame.LeftWall(w), WallFrame.RightWall(w) })
            {
                SolidShapes.ArchPane(p.Trim, f, 0f, h - 4.2f, 1.5f, 3f, 0.03f, 0.95f);
                SolidShapes.ArchPane(p.Trim, f, 0f, h - 4.05f, 1.1f, 2.7f, 0.05f, k_Glass);
            }

            foreach (var f in new[] { WallFrame.FrontWall(d), WallFrame.BackWall(d) })
            {
                SolidShapes.ArchPane(p.Trim, f, 0f, 3f, 0.5f, 1.8f, 0.03f, k_Glass);
            }

            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    var x = sx * (w * 0.5f + 0.1f);
                    var z = sz * (d * 0.5f + 0.1f);
                    SolidShapes.Block(p.Trim, x, h - 0.1f, z, 0.4f, 0.7f, 0.4f, 0.9f, false);
                    SolidShapes.Pyramid(p.Trim, x, h + 0.6f, z, 0.5f, 0.5f, 0.7f, 0.95f);
                }
            }
        }

        /// <summary>Striped canvas awning sloping out from a wall at <paramref name="zWall"/>, with a scalloped edge. Open underneath (a dark underside).</summary>
        static void AddAwning(MeshData m, float width, float zWall, float yTop, float drop, float projection)
        {
            var stripes = Math.Max(2, (int)Math.Round(width / 0.5f));
            var step = width / stripes;
            float zFront = zWall + projection, yFront = yTop - drop;
            for (var i = 0; i < stripes; i++)
            {
                float u0 = -width * 0.5f + i * step, u1 = u0 + step, uc = (u0 + u1) * 0.5f;
                var shade = i % 2 == 0 ? 1f : 0.62f;
                SolidShapes.Face(m, new Pt(uc, yTop - 2f, zWall), true, shade, new Pt(u0, yTop, zWall + 0.02f), new Pt(u1, yTop, zWall + 0.02f),
                    new Pt(u1, yFront, zFront), new Pt(u0, yFront, zFront));
                SolidShapes.Face(m, new Pt(uc, yFront, zFront - 2f), true, shade, new Pt(u0, yFront, zFront), new Pt(u1, yFront, zFront),
                    new Pt(uc, yFront - 0.2f, zFront));
            }

            SolidShapes.Face(m, new Pt(0f, yTop + 2f, zWall + projection * 0.5f), true, 0.45f, new Pt(-width * 0.5f, yTop - 0.03f, zWall + 0.02f),
                new Pt(width * 0.5f, yTop - 0.03f, zWall + 0.02f), new Pt(width * 0.5f, yFront - 0.03f, zFront), new Pt(-width * 0.5f, yFront - 0.03f, zFront));
            m.RecalculateNormals();
        }
    }
}
