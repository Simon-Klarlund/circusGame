using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>A low grassy mound in a park: centre, base radius and height, all in metres. Gentle enough to walk and drive over.</summary>
    public readonly struct TownHill
    {
        public TownHill(float x, float z, float radius, float height)
        {
            X = x;
            Z = z;
            Radius = radius;
            Height = height;
        }

        public float X { get; }
        public float Z { get; }
        public float Radius { get; }
        public float Height { get; }
    }

    /// <summary>What <see cref="TownGreens.Generate"/> adds to the town: lawns, hills, park trees and small street props.</summary>
    public sealed class TownGreenContent
    {
        public List<TownRect> Lawns { get; } = new List<TownRect>();
        public List<TownHill> Hills { get; } = new List<TownHill>();
        public List<ForestPatch> Trees { get; } = new List<ForestPatch>();
        public List<PortProp> Props { get; } = new List<PortProp>();
    }

    /// <summary>
    /// Makes the town less bare: every patch of open ground between the houses (no street, building, wall, plan spot or reserved ground on it)
    /// becomes a lawn, bigger patches become little parks with a low hill, trees, benches and flower beds; houses get flower pots by the door
    /// and the streets get cast-iron lamps. Engine-free and deterministic, so every client builds the same town.
    /// </summary>
    public static partial class TownGreens
    {
        public const int Seed = 4411;

        /// <summary>Size of one ground cell that is tested for open ground.</summary>
        public const float Cell = 8f;

        /// <summary>How far a lawn keeps from a street's edge and from a building.</summary>
        public const float StreetGap = 1f;
        public const float BuildingGap = 1f;

        /// <summary>Street lamps stand this far apart along a street and this far outside its edge.</summary>
        public const float LampSpacing = 30f;
        public const float LampOffset = 0.8f;

        /// <summary>The lot and its edge: the crew's own ground, left as it is.</summary>
        public static readonly TownRect Lot = new TownRect(-36f, -36f, 36f, 36f);

        /// <summary>Where the town is: greens and props stay inside these boxes, so the countryside's fields keep their own ground.</summary>
        public static readonly TownRect[] TownBoxes =
        {
            new TownRect(BrailaTownLayout.MinX, BrailaTownLayout.MinZ, BrailaTownLayout.QuayEdgeX, BrailaTownLayout.MaxZ),
            BrailaTownBlocks.SuburbRing,
            BrailaExpansion.CentreBox,
            BrailaExpansion.PortBox,
            BrailaExpansion.FarSuburbBox,
        };

        public static TownGreenContent Generate(TownBlocks blocks)
        {
            var random = new Random(Seed);
            var content = new TownGreenContent();
            var open = OpenCells(blocks, out var originX, out var originZ, out var columns, out var rows);

            // Lawns: each row's run of open cells is one strip.
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    if (!open[c, r])
                    {
                        continue;
                    }

                    var start = c;
                    while (c + 1 < columns && open[c + 1, r])
                    {
                        c++;
                    }

                    content.Lawns.Add(new TownRect(originX + start * Cell, originZ + r * Cell, originX + (c + 1) * Cell, originZ + (r + 1) * Cell));
                }
            }

            // Hills: a 3 x 3 block of open cells gets a mound in its middle; its cells are then used up.
            var used = new bool[columns, rows];
            for (var r = 0; r + 2 < rows; r++)
            {
                for (var c = 0; c + 2 < columns; c++)
                {
                    if (!Block(open, used, c, r, 3))
                    {
                        continue;
                    }

                    for (var dc = 0; dc < 3; dc++)
                    {
                        for (var dr = 0; dr < 3; dr++)
                        {
                            used[c + dc, r + dr] = true;
                        }
                    }

                    var hx = originX + (c + 1.5f) * Cell;
                    var hz = originZ + (r + 1.5f) * Cell;
                    content.Hills.Add(new TownHill(hx, hz, 9f + 2f * (float)random.NextDouble(), 1f + 1.2f * (float)random.NextDouble()));
                    content.Trees.Add(Grove(hx, hz, random)); // a few trees round the hill's foot
                }
            }

            AddCamps(open, used, originX, originZ, columns, rows, content);

            // The rest of the open cells: a tree, a bench or a flower bed, or just grass.
            var patches = new Dictionary<(int, int), ForestPatch>();
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    if (!open[c, r] || used[c, r])
                    {
                        continue;
                    }

                    var x = originX + (c + 0.5f) * Cell;
                    var z = originZ + (r + 0.5f) * Cell;
                    var roll = random.NextDouble();
                    var jx = ((float)random.NextDouble() - 0.5f) * 3f;
                    var jz = ((float)random.NextDouble() - 0.5f) * 3f;
                    if (roll < 0.45)
                    {
                        AddTree(patches, x + jx, z + jz, 5f + 3f * (float)random.NextDouble());
                    }
                    else if (roll < 0.62)
                    {
                        content.Props.Add(new PortProp(PortPropKind.Bench, x + jx, z + jz, FacingStreet(x, z), 1f));
                    }
                    else if (roll < 0.80)
                    {
                        content.Props.Add(new PortProp(PortPropKind.FlowerBed, x + jx, z + jz, random.NextDouble() < 0.5 ? 0f : 90f, 1f));
                    }
                    else if (roll < 0.86)
                    {
                        content.Props.Add(new PortProp(roll < 0.83 ? PortPropKind.Swing : PortPropKind.Seesaw, x, z, FacingStreet(x, z), 1f));
                    }
                }
            }

            AddLaneLife(blocks, patches, content);
            // The gardens' trees too, so they share the parks' faceted look (the asset-pack trees came out mint green).
            foreach (var tree in blocks.Trees)
            {
                if (blocks.Buildings.TrueForAll(b => b.DistanceTo(tree.X, tree.Z) > GardenTreeClearance))
                {
                    AddTree(patches, tree.X, tree.Z, tree.Height);
                }
            }

            content.Trees.AddRange(patches.Values);
            AddPortSquare(content);
            AddFlowerPots(blocks, content, random);
            AddLamps(blocks, content);
            AddTownLife(blocks, content);
            return content;
        }

        static bool[,] OpenCells(TownBlocks blocks, out float originX, out float originZ, out int columns, out int rows)
        {
            originX = float.MaxValue;
            originZ = float.MaxValue;
            var maxX = float.MinValue;
            var maxZ = float.MinValue;
            foreach (var box in TownBoxes)
            {
                originX = Math.Min(originX, box.MinX);
                originZ = Math.Min(originZ, box.MinZ);
                maxX = Math.Max(maxX, box.MaxX);
                maxZ = Math.Max(maxZ, box.MaxZ);
            }

            columns = (int)Math.Floor((maxX - originX) / Cell);
            rows = (int)Math.Floor((maxZ - originZ) / Cell);
            var open = new bool[columns, rows];
            for (var c = 0; c < columns; c++)
            {
                for (var r = 0; r < rows; r++)
                {
                    open[c, r] = IsOpen(new TownRect(originX + c * Cell, originZ + r * Cell, originX + (c + 1) * Cell, originZ + (r + 1) * Cell), blocks);
                }
            }

            return open;
        }

        /// <summary>True when nothing stands on the cell: inside the town, on land, off the lot, the streets, the squares, buildings, walls, spots and reserved ground.</summary>
        public static bool IsOpen(TownRect cell, TownBlocks blocks)
        {
            if (!InTown(cell) || cell.Overlaps(Lot) || BrailaTownBlocks.IsReserved(cell))
            {
                return false;
            }

            var cx = (cell.MinX + cell.MaxX) * 0.5f;
            var cz = (cell.MinZ + cell.MaxZ) * 0.5f;
            foreach (var (x, z) in new[] { (cell.MinX, cell.MinZ), (cell.MinX, cell.MaxZ), (cell.MaxX, cell.MinZ), (cell.MaxX, cell.MaxZ), (cx, cz) })
            {
                if (!BrailaWater.IsLand(x, z) || BrailaTownLayout.IsInPortSquare(x, z, StreetGap))
                {
                    return false;
                }
            }

            foreach (var square in BrailaTownLayout.Squares)
            {
                if (new TownRect(square[0], square[1], square[2], square[3]).Overlaps(cell))
                {
                    return false;
                }
            }

            // A street is on the cell when its centre line comes within half its width (plus the gap) of the cell's box.
            var half = Cell * 0.5f;
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                var (nx, nz) = street.NearestPoint(cx, cz);
                var dx = Math.Max(0f, Math.Abs(nx - cx) - half);
                var dz = Math.Max(0f, Math.Abs(nz - cz) - half);
                if (dx * dx + dz * dz <= (street.Width * 0.5f + StreetGap) * (street.Width * 0.5f + StreetGap) || IsAcross(street, cell))
                {
                    return false;
                }
            }

            foreach (var building in blocks.Buildings)
            {
                if (building.Rect.Inflated(BuildingGap).Overlaps(cell))
                {
                    return false;
                }
            }

            foreach (var wall in blocks.Walls)
            {
                if (wall.Rect.Overlaps(cell))
                {
                    return false;
                }
            }

            foreach (var spot in BrailaTownLayout.Spots)
            {
                if (cell.Inflated(3f).Contains(spot.X, spot.Z))
                {
                    return false;
                }
            }

            return true;
        }

        // The nearest point to the centre can miss a street that only clips a corner; sample the street's line through the cell too.
        static bool IsAcross(StreetSegment street, TownRect cell)
        {
            var bounds = street.Bounds.Inflated(StreetGap);
            if (!bounds.Overlaps(cell))
            {
                return false;
            }

            var grown = cell.Inflated(street.Width * 0.5f + StreetGap);
            for (var d = 0f; d <= street.Length; d += 2f)
            {
                var p = street.At(d);
                if (grown.Contains(p.X, p.Z))
                {
                    return true;
                }
            }

            return false;
        }

        static bool InTown(TownRect cell)
        {
            foreach (var box in TownBoxes)
            {
                if (cell.MinX >= box.MinX && cell.MaxX <= box.MaxX && cell.MinZ >= box.MinZ && cell.MaxZ <= box.MaxZ)
                {
                    return true;
                }
            }

            return false;
        }

        static bool Block(bool[,] open, bool[,] used, int c, int r, int size)
        {
            for (var dc = 0; dc < size; dc++)
            {
                for (var dr = 0; dr < size; dr++)
                {
                    if (!open[c + dc, r + dr] || used[c + dc, r + dr])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        static ForestPatch Grove(float x, float z, Random random)
        {
            var patch = new ForestPatch(x, z, 14f);
            var count = 2 + random.Next(3);
            for (var i = 0; i < count; i++)
            {
                var angle = random.NextDouble() * Math.PI * 2.0;
                var distance = 8.5f + 2.5f * (float)random.NextDouble(); // round the foot, inside the 24 m block
                patch.Trees.Add(new TownTree(x + (float)Math.Cos(angle) * distance, z + (float)Math.Sin(angle) * distance, 5f + 3f * (float)random.NextDouble()));
            }

            return patch;
        }

        /// <summary>Trees stand along the dirt lanes this far apart, every fourth spot a bench instead (#530: the lanes were bare corridors).</summary>
        public const float LaneTreeSpacing = 12f;

        // One combined mesh per 120 m cell, like the avenues.
        static void AddTree(Dictionary<(int, int), ForestPatch> patches, float x, float z, float height)
        {
            var key = ((int)Math.Floor(x / 120f), (int)Math.Floor(z / 120f));
            if (!patches.TryGetValue(key, out var patch))
            {
                patch = new ForestPatch((key.Item1 + 0.5f) * 120f, (key.Item2 + 0.5f) * 120f, 85f);
                patches[key] = patch;
            }

            patch.Trees.Add(new TownTree(x, z, height));
        }

        /// <summary>How far a lane tree's trunk stays from any building, so its crown does not reach into the wall.</summary>
        public const float TreeCrownClearance = 2.2f;

        /// <summary>A garden tree closer than this to a house or shed is left out: its crown would stand in the wall.</summary>
        public const float GardenTreeClearance = 1.6f;

        static void AddLaneLife(TownBlocks blocks, Dictionary<(int, int), ForestPatch> patches, TownGreenContent content)
        {
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.Kind != StreetKind.Dirt)
                {
                    continue;
                }

                var side = 1f;
                var n = 0;
                for (var d = LaneTreeSpacing * 0.5f; d < street.Length; d += LaneTreeSpacing, side = -side)
                {
                    var p = street.At(d);
                    var offset = street.Width * 0.5f + 0.7f;
                    var x = p.X + p.TangentZ * offset * side;
                    var z = p.Z - p.TangentX * offset * side;
                    // A tree keeps its crown out of the walls (0.4 m let it grow through the tavern's, photo tour 7); a bench only needs its own room.
                    var bench = n % 4 == 3;
                    if (!InTown(new TownRect(x, z, x, z)) || Lot.Contains(x, z) || NearOtherStreet(street, x, z) ||
                        !IsClearForProp(x, z, bench ? 0.4f : TreeCrownClearance, blocks, null))
                    {
                        continue;
                    }

                    n++;
                    if (bench)
                    {
                        // Back to the houses, facing the lane.
                        content.Props.Add(new PortProp(PortPropKind.Bench, x, z, (float)(Math.Atan2(p.X - x, p.Z - z) * 180.0 / Math.PI), 1f));
                        continue;
                    }

                    AddTree(patches, x, z, 5.5f + (n % 3));
                }
            }
        }

        /// <summary>The monument on the old port's square (#532): the boulevard's obelisk on its round flower bed, smaller, south of the drive in.</summary>
        public static readonly (float X, float Z) PortMonument = (BrailaTownLayout.FanX - 18f, BrailaTownLayout.FanZ - 20f);
        public const float PortMonumentScale = 0.6f;

        // The port square was a bare cobble field: a monument with benches round it, lamps round the edge and a few trees, all clear of the drive
        // in (along z = FanZ) and of Petru's spot.
        static void AddPortSquare(TownGreenContent content)
        {
            var (mx, mz) = PortMonument;
            content.Props.Add(new PortProp(PortPropKind.Roundabout, mx, mz, 0f, PortMonumentScale));
            for (var i = 0; i < 6; i++)
            {
                var a = i * Math.PI / 3.0;
                var x = mx + (float)Math.Cos(a) * 7.5f;
                var z = mz + (float)Math.Sin(a) * 7.5f;
                content.Props.Add(new PortProp(PortPropKind.Bench, x, z, (float)(Math.Atan2(mx - x, mz - z) * 180.0 / Math.PI), 1f));
            }

            foreach (var angle in new[] { 100f, 130f, 160f, 200f, 230f, 260f })
            {
                content.Props.Add(new PortProp(PortPropKind.Lamp, FanPoint(angle, 31f).X, FanPoint(angle, 31f).Z, 0f, 1f));
            }

            var trees = new ForestPatch(BrailaTownLayout.FanX - 20f, BrailaTownLayout.FanZ, 30f);
            foreach (var angle in new[] { 120f, 205f, 250f })
            {
                trees.Trees.Add(new TownTree(FanPoint(angle, 22f).X, FanPoint(angle, 22f).Z, 7f));
            }

            content.Trees.Add(trees);
        }

        static (float X, float Z) FanPoint(float angleDeg, float radius) =>
            (BrailaTownLayout.FanX + radius * (float)Math.Cos(angleDeg * Math.PI / 180.0), BrailaTownLayout.FanZ + radius * (float)Math.Sin(angleDeg * Math.PI / 180.0));

        static float FacingStreet(float x, float z) =>
            BrailaTownLayout.TryFaceNearestStreet(x, z, 40f, out var dx, out var dz) ? (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI) : 0f;

        // Two pots flanking about half the front doors of houses, rows, bakery and tavern.
        static void AddFlowerPots(TownBlocks blocks, TownGreenContent content, Random random)
        {
            foreach (var b in blocks.Buildings)
            {
                if ((b.Kind != BuildingKind.House && b.Kind != BuildingKind.Row && b.Kind != BuildingKind.Bakery && b.Kind != BuildingKind.Tavern)
                    || random.NextDouble() < 0.45)
                {
                    continue;
                }

                var yaw = b.Yaw * Math.PI / 180.0;
                var (fx, fz) = ((float)Math.Sin(yaw), (float)Math.Cos(yaw));
                var (rx, rz) = ((float)Math.Cos(yaw), (float)-Math.Sin(yaw)); // the building's local +x in the world
                var door = BuildingFacade.DoorX(b);
                var front = b.Depth * 0.5f + 0.3f;
                foreach (var side in new[] { -1.05f, 1.05f })
                {
                    var u = door + side;
                    if (Math.Abs(u) > b.Width * 0.5f - 0.3f)
                    {
                        continue;
                    }

                    var x = b.X + rx * u + fx * front;
                    var z = b.Z + rz * u + fz * front;
                    if (IsClearForProp(x, z, 0.25f, blocks, b))
                    {
                        content.Props.Add(new PortProp(PortPropKind.FlowerPot, x, z, b.Yaw, 1.3f + 0.4f * (float)random.NextDouble())); // big enough to notice (#530)
                    }
                }
            }
        }

        // Lamps along every town street, alternating sides, clear of crossings, houses and the lamps the boulevard and promenade already have.
        static void AddLamps(TownBlocks blocks, TownGreenContent content)
        {
            var existing = new List<PortProp>();
            foreach (var prop in BrailaExpansion.Props())
            {
                if (prop.Kind == PortPropKind.Lamp)
                {
                    existing.Add(prop);
                }
            }

            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.Kind == StreetKind.Boulevard)
                {
                    continue;
                }

                var side = 1f;
                for (var d = LampSpacing * 0.5f; d < street.Length; d += LampSpacing, side = -side)
                {
                    var p = street.At(d);
                    var offset = street.Width * 0.5f + LampOffset;
                    var x = p.X + p.TangentZ * offset * side;
                    var z = p.Z - p.TangentX * offset * side;
                    if (!InTown(new TownRect(x, z, x, z)) || Lot.Contains(x, z) || NearOtherStreet(street, x, z) || Near(existing, x, z, 12f)
                        || !IsClearForProp(x, z, 0.5f, blocks, null))
                    {
                        continue;
                    }

                    content.Props.Add(new PortProp(PortPropKind.Lamp, x, z, 0f, 1f));
                    existing.Add(content.Props[content.Props.Count - 1]);
                }
            }
        }

        static bool NearOtherStreet(StreetSegment street, float x, float z)
        {
            foreach (var other in BrailaTownLayout.AllStreets)
            {
                if (other.Name != street.Name && other.DistanceTo(x, z) < other.Width * 0.5f + 4f)
                {
                    return true;
                }
            }

            return BrailaTownLayout.IsInPortSquare(x, z, 2f);
        }

        static bool Near(List<PortProp> props, float x, float z, float distance)
        {
            foreach (var prop in props)
            {
                if ((prop.X - x) * (prop.X - x) + (prop.Z - z) * (prop.Z - z) < distance * distance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when a small prop of this radius at (x, z) is on land, off every street surface, building (but <paramref name="own"/>'s front), wall, spot and reserved ground.</summary>
        public static bool IsClearForProp(float x, float z, float radius, TownBlocks blocks, TownBuilding? own)
        {
            var box = new TownRect(x - radius, z - radius, x + radius, z + radius);
            if (!BrailaWater.IsLand(x, z) || BrailaTownBlocks.IsReserved(box) || BrailaTownLayout.IsInPortSquare(x, z, radius))
            {
                return false;
            }

            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.DistanceTo(x, z) < street.Width * 0.5f + radius + 0.1f)
                {
                    return false;
                }
            }

            foreach (var b in blocks.Buildings)
            {
                if ((own == null || !Same(b, own.Value)) && b.DistanceTo(x, z) < radius + 0.2f)
                {
                    return false;
                }
            }

            foreach (var wall in blocks.Walls)
            {
                if (wall.Rect.Overlaps(box))
                {
                    return false;
                }
            }

            foreach (var spot in BrailaTownLayout.Spots)
            {
                if ((spot.X - x) * (spot.X - x) + (spot.Z - z) * (spot.Z - z) < (radius + 2f) * (radius + 2f))
                {
                    return false;
                }
            }

            return true;
        }

        static bool Same(TownBuilding a, TownBuilding b) => a.X == b.X && a.Z == b.Z && a.Kind == b.Kind;
    }
}
