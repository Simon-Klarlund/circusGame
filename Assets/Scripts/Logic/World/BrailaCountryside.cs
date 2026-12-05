using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>A grove or a strip of trees: the trees are drawn as one mesh, so <see cref="Radius"/> is only for culling.</summary>
    public sealed class ForestPatch
    {
        public ForestPatch(float x, float z, float radius)
        {
            X = x;
            Z = z;
            Radius = radius;
        }

        public float X { get; }
        public float Z { get; }
        public float Radius { get; }
        public List<TownTree> Trees { get; } = new List<TownTree>();
    }

    /// <summary>A flat field. <see cref="Kind"/> 0 to 3 picks wheat, ploughed earth, sunflowers or meadow.</summary>
    public readonly struct FieldPatch
    {
        public FieldPatch(TownRect rect, int kind)
        {
            Rect = rect;
            Kind = kind;
        }

        public TownRect Rect { get; }
        public int Kind { get; }
    }

    /// <summary>What <see cref="BrailaCountryside.Generate"/> makes: fields and forest patches between the roads.</summary>
    public sealed class CountrysideContent
    {
        public List<FieldPatch> Fields { get; } = new List<FieldPatch>();
        public List<ForestPatch> Forests { get; } = new List<ForestPatch>();
    }

    /// <summary>
    /// Braila's open world beyond the town (K-open-world, docs/braila-town.md): the countryside of the 2 x 2 km island with farms, fields,
    /// groves, dirt roads and willows along every shore. The island is bounded by water (<see cref="BrailaWater"/>), not by hills.
    /// Engine-free so tests can check that everything is inside the land, off the roads and out of the water. Everything is
    /// deterministic; the same on every client.
    /// </summary>
    public static class BrailaCountryside
    {
        public const int Seed = 1859;

        /// <summary>The road in crosses the south channel on the causeway; this is the causeway's clear width (parapet to parapet).</summary>
        public const float RoadGapMinX = BrailaTownLayout.RoadInX - BrailaWater.CausewayHalfWidth;
        public const float RoadGapMaxX = BrailaTownLayout.RoadInX + BrailaWater.CausewayHalfWidth;

        /// <summary>The road block stands across the causeway, in the middle of the water.</summary>
        public const float RoadBlockZ = (BrailaWater.CausewayMinZ + BrailaWater.CausewayMaxZ) * 0.5f;

        /// <summary>Fields and groves keep out of this band along the shores, where the willows stand.</summary>
        public const float ShoreBand = 30f;

        /// <summary>The Danube's bank: an unclimbable reed bank (collider) stands from here eastwards, 4 m wide.</summary>
        public const float BankBlockMinX = BrailaTownLayout.QuayEdgeX;
        public const float BankBlockWidth = 4f;

        const float k_CellSize = 80f;

        /// <summary>
        /// Farms beside the farm roads round the edge of town (#496): origin of the farmhouse and the yaw its front looks along (towards the road).
        /// The west road's farms stand on both sides every 60 m; the south road's stand on its north side.
        /// </summary>
        static readonly float[][] s_Farms =
        {
            new[] { -210f, -220f, 270f },
            new[] { -230f, -220f, 90f },
            new[] { -210f, -160f, 270f },
            new[] { -230f, -160f, 90f },
            new[] { -210f, -100f, 270f },
            new[] { -230f, -100f, 90f },
            new[] { -210f, -40f, 270f },
            new[] { -230f, -40f, 90f },
            new[] { -210f, 20f, 270f },
            new[] { -230f, 20f, 90f },
            new[] { -175f, -280f, 180f },
            new[] { -115f, -280f, 180f },
            new[] { -55f, -280f, 180f },
            new[] { 5f, -280f, 180f },
        };

        /// <summary>The playable ground fields and groves may use: the island less the shore band and the promenade side.</summary>
        public static readonly TownRect Inner = new TownRect(BrailaWater.LandMinX + ShoreBand, BrailaWater.LandMinZ + ShoreBand,
            BrailaTownLayout.QuayEdgeX - 16f, BrailaWater.LandMaxZ - ShoreBand);

        /// <summary>Farmhouse, barn and two sheds for every farm, as town buildings (BrailaHouses draws and collides them).</summary>
        public static List<TownBuilding> FarmBuildings()
        {
            var list = new List<TownBuilding>();
            for (var i = 0; i < s_Farms.Length; i++)
            {
                var farm = s_Farms[i];
                var yaw = farm[2];
                var fx = (float)Math.Round(Math.Sin(yaw * Math.PI / 180.0));
                var fz = (float)Math.Round(Math.Cos(yaw * Math.PI / 180.0));
                var rx = fz;
                var rz = -fx;

                void Add(BuildingKind kind, float along, float side, float width, float depth, float height, RoofKind roof, int style)
                {
                    list.Add(new TownBuilding(kind, farm[0] + fx * along + rx * side, farm[1] + fz * along + rz * side, width, depth, height, roof, yaw,
                        i * 37 + style, false, TownDistrict.Suburb));
                }

                Add(BuildingKind.House, 0f, 0f, 9f, 7f, 5f, RoofKind.Pitched, 1);
                Add(BuildingKind.Warehouse, -16f, -5f, 14f, 10f, 6.5f, RoofKind.Pitched, 2);
                Add(BuildingKind.Shed, -3f, 12f, 2.2f, 2.2f, 2.2f, RoofKind.Flat, 3);
                Add(BuildingKind.Shed, -6f, -13f, 2.2f, 2.2f, 2.2f, RoofKind.Flat, 4);
            }

            return list;
        }

        /// <summary>The packed-earth yard of each farm (its buildings' box with a margin), drawn as dirt.</summary>
        public static List<TownRect> FarmYards()
        {
            var yards = new List<TownRect>();
            var all = FarmBuildings();
            for (var i = 0; i < s_Farms.Length; i++)
            {
                var rect = all[i * 4].Rect;
                for (var k = 1; k < 4; k++)
                {
                    var r = all[i * 4 + k].Rect;
                    rect = new TownRect(Math.Min(rect.MinX, r.MinX), Math.Min(rect.MinZ, r.MinZ), Math.Max(rect.MaxX, r.MaxX), Math.Max(rect.MaxZ, r.MaxZ));
                }

                yards.Add(rect.Inflated(3f));
            }

            return yards;
        }

        /// <summary>Boxes that fields and groves must not touch: the town and its extra edge, the new centre, port and far suburb, every road and the farms.</summary>
        public static List<TownRect> Blockers()
        {
            var list = new List<TownRect>
            {
                new TownRect(BrailaTownLayout.MinX, BrailaTownLayout.MinZ, BrailaTownLayout.MaxX, BrailaTownLayout.MaxZ).Inflated(12f),
                BrailaTownBlocks.SuburbRing.Inflated(12f),
                BrailaExpansion.CentreBox.Inflated(12f),
                BrailaExpansion.PortBox.Inflated(12f),
                BrailaExpansion.FarSuburbBox.Inflated(12f),
            };
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                foreach (var rect in BrailaTownBlocks.StreetRects(street))
                {
                    list.Add(rect.Inflated(6f));
                }
            }

            foreach (var yard in FarmYards())
            {
                list.Add(yard.Inflated(6f));
            }

            return list;
        }

        /// <summary>
        /// Willows along every shore of the island: the west lake, the north channel, the south channel (leaving the causeway's approach open) and
        /// the Danube bank outside the quay stretch (which has its own promenade). A few long strips, combined into one mesh each.
        /// </summary>
        /// <summary>The quay stretch the east shore's willows leave free: the fan's quay south of the old town (#496) up to the port's promenade.</summary>
        public const float ShoreTownMinZ = BrailaTownLayout.FanZ - 131f;

        /// <summary>See <see cref="ShoreTownMinZ"/>.</summary>
        public const float ShoreTownMaxZ = BrailaExpansion.PromenadeMaxZ + 25f;

        public static List<ForestPatch> ShoreTrees()
        {
            var random = new Random(Seed + 6);
            var patches = new List<ForestPatch>();
            ShoreLine(patches, random, true, BrailaWater.LandMinX + 6f, BrailaWater.LandMinZ + 10f, BrailaWater.LandMaxZ - 10f);
            ShoreLine(patches, random, false, BrailaWater.LandMaxZ - 6f, BrailaWater.LandMinX + 10f, BrailaTownLayout.QuayEdgeX - 12f);
            ShoreLine(patches, random, false, BrailaWater.LandMinZ + 6f, BrailaWater.LandMinX + 10f, BrailaTownLayout.QuayEdgeX - 12f);
            ShoreLine(patches, random, true, 158f, BrailaWater.LandMinZ + 10f, BrailaWater.LandMaxZ - 10f);
            return patches;
        }

        /// <summary>
        /// A tree line along the open (south) side of the south farm road, every 10 m (#533): the fields beyond lie flat and start 30 m off the
        /// road, so the stretch looked like an empty meadow from the road.
        /// </summary>
        public static ForestPatch RoadsideTrees()
        {
            var random = new Random(Seed + 7);
            const float x0 = BrailaTownLayout.FarmRoadX + 12f;
            const float x1 = BrailaTownLayout.FanX - 12f;
            var patch = new ForestPatch((x0 + x1) * 0.5f, BrailaTownLayout.FarmRoadZ - 7f, (x1 - x0) * 0.5f);
            for (var x = x0; x < x1; x += 10f)
            {
                var tx = x + (float)random.NextDouble() * 2f;
                var tz = BrailaTownLayout.FarmRoadZ - 7f - (float)random.NextDouble(); // outside the street margin
                if (!BrailaTownLayout.IsOnStreet(tx, tz))
                {
                    patch.Trees.Add(new TownTree(tx, tz, 7f + (float)random.NextDouble() * 3f));
                }
            }

            return patch;
        }

        /// <summary>
        /// Tree rows along the west track, the west farm road and the farm link (#533: the plain between the town and the farms was bare grass).
        /// One patch per track; a tree every 12 m on alternating sides, 7 m off the centre line, skipped on a road, in a field, in a farm yard or
        /// within 5 m of a building.
        /// </summary>
        public static List<ForestPatch> TrackTrees()
        {
            var random = new Random(Seed + 11);
            var fields = Generate().Fields;
            var yards = FarmYards();
            var buildings = BrailaTownBlocks.Generate().Buildings;
            var patches = new List<ForestPatch>();
            foreach (var name in new[] { "West track", "West farm road", "Farm link south" })
            {
                var track = Array.Find(BrailaTownLayout.AllStreets, s => s.Name == name);
                var length = track.Length;
                var (mx, mz, _, _) = track.At(length * 0.5f);
                var patch = new ForestPatch(mx, mz, length * 0.5f + 8f);
                var side = 1f;
                for (var d = 6f; d < length - 6f; d += 12f)
                {
                    var (px, pz, tx, tz) = track.At(d + (float)random.NextDouble() * 3f);
                    side = -side;
                    var x = px - tz * 7f * side;
                    var z = pz + tx * 7f * side;
                    if (BrailaWater.IsLand(x, z) && !BrailaTownLayout.IsOnStreet(x, z) && !fields.Exists(f => f.Rect.Contains(x, z)) &&
                        !yards.Exists(y => y.Inflated(3f).Contains(x, z)) && !buildings.Exists(b => b.DistanceTo(x, z) < 5f))
                    {
                        patch.Trees.Add(new TownTree(x, z, 7f + (float)random.NextDouble() * 3f));
                    }
                }

                patches.Add(patch);
            }

            return patches;
        }

        // Trees every 9 m along a shore, in chunks of 250 m. alongZ: the line runs along z at x = fixedCoord; otherwise along x at z = fixedCoord.
        static void ShoreLine(List<ForestPatch> patches, Random random, bool alongZ, float fixedCoord, float from, float to)
        {
            const float chunk = 250f;
            for (var a0 = from; a0 < to; a0 += chunk)
            {
                var a1 = Math.Min(a0 + chunk, to);
                var patch = alongZ ? new ForestPatch(fixedCoord, (a0 + a1) * 0.5f, (a1 - a0) * 0.5f) : new ForestPatch((a0 + a1) * 0.5f, fixedCoord, (a1 - a0) * 0.5f);
                for (var a = a0; a < a1; a += 9f)
                {
                    var along = a + (float)random.NextDouble() * 3f;
                    var across = fixedCoord + (float)random.NextDouble() * 4f;
                    var tx = alongZ ? across : along;
                    var tz = alongZ ? along : across;
                    var inTown = alongZ && across > 150f && tz > ShoreTownMinZ && tz < ShoreTownMaxZ;
                    var atCauseway = !alongZ && Math.Abs(tx - BrailaTownLayout.RoadInX) < 22f && tz < BrailaWater.LandMinZ + 20f;
                    if (inTown || atCauseway)
                    {
                        continue;
                    }

                    patch.Trees.Add(new TownTree(tx, tz, 6f + (float)random.NextDouble() * 4f));
                }

                patches.Add(patch);
            }
        }

        /// <summary>Fields and groves, one candidate per grid cell, skipped where a cell meets a road, a farm, the town or the edge band.</summary>
        public static CountrysideContent Generate()
        {
            var random = new Random(Seed + 3);
            var content = new CountrysideContent();
            var blockers = Blockers();
            for (var x0 = BrailaWater.LandMinX + ShoreBand; x0 < Inner.MaxX; x0 += k_CellSize)
            {
                for (var z0 = BrailaWater.LandMinZ + ShoreBand; z0 < Inner.MaxZ; z0 += k_CellSize)
                {
                    var roll = random.NextDouble();
                    var u1 = (float)random.NextDouble();
                    var u2 = (float)random.NextDouble();
                    var u3 = (float)random.NextDouble();
                    if (roll >= 0.85)
                    {
                        continue;
                    }

                    // A road or farm yard through the cell used to leave all of it bare (tour 14, west track); then each free quarter gets a half-size patch.
                    if (!Place(content, random, blockers, x0, z0, k_CellSize, roll, u1, u2, u3))
                    {
                        var half = k_CellSize * 0.5f;
                        for (var q = 0; q < 4; q++)
                        {
                            Place(content, random, blockers, x0 + (q % 2) * half, z0 + (q / 2) * half, half, roll, u1, u2, u3);
                        }
                    }
                }
            }

            return content;
        }

        // A field (roll < 0.55) or a grove in the square cell at (x0, z0) of the given size, scaled from the 80 m cell; false if it does not fit.
        static bool Place(CountrysideContent content, Random random, List<TownRect> blockers, float x0, float z0, float size, double roll, float u1, float u2, float u3)
        {
            var cell = new TownRect(x0 + 4f, z0 + 4f, x0 + size - 4f, z0 + size - 4f);
            if (!Inside(Inner, cell) || Hits(blockers, cell))
            {
                return false;
            }

            var scale = size / k_CellSize;
            var cx = x0 + size * 0.5f;
            var cz = z0 + size * 0.5f;
            if (roll < 0.55)
            {
                var w = (52f + 18f * u1) * scale;
                var d = (52f + 18f * u2) * scale;
                content.Fields.Add(new FieldPatch(new TownRect(cx - w * 0.5f, cz - d * 0.5f, cx + w * 0.5f, cz + d * 0.5f), (int)(u3 * 4f) % 4));
                return true;
            }

            var radius = (26f + 8f * u1) * scale;
            var patch = new ForestPatch(cx, cz, radius);
            for (var gx = -radius; gx <= radius; gx += 6.5f)
            {
                for (var gz = -radius; gz <= radius; gz += 6.5f)
                {
                    var tx = cx + gx + ((float)random.NextDouble() - 0.5f) * 3f;
                    var tz = cz + gz + ((float)random.NextDouble() - 0.5f) * 3f;
                    var height = 7f + 6f * (float)random.NextDouble();
                    if ((tx - cx) * (tx - cx) + (tz - cz) * (tz - cz) <= (radius - 2.5f) * (radius - 2.5f))
                    {
                        patch.Trees.Add(new TownTree(tx, tz, height));
                    }
                }
            }

            content.Forests.Add(patch);
            return true;
        }

        static bool Inside(TownRect outer, TownRect inner) =>
            inner.MinX >= outer.MinX && inner.MaxX <= outer.MaxX && inner.MinZ >= outer.MinZ && inner.MaxZ <= outer.MaxZ;

        static bool Hits(List<TownRect> blockers, TownRect rect)
        {
            foreach (var blocker in blockers)
            {
                if (rect.Overlaps(blocker))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
