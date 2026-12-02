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
    /// Braila's open world beyond the town (K-open-world, docs/braila-town.md): about 1 x 1 km of countryside with farms, fields,
    /// groves, dirt roads and the Danube bank, closed by a ring of steep wooded ridges (the edge blockers) with one gap, where the
    /// road in leaves the area and a road block stands. Engine-free so tests can check that everything is inside the area, off the
    /// roads and out of the river, and that the ridges leave no hole. Everything is deterministic; the same on every client.
    /// </summary>
    public static class BrailaCountryside
    {
        public const int Seed = 1859;

        /// <summary>The road in leaves the area through this gap in the south ridges (x range), 24 m wide round the road.</summary>
        public const float RoadGapMinX = BrailaTownLayout.RoadInX - 12f;
        public const float RoadGapMaxX = BrailaTownLayout.RoadInX + 12f;

        /// <summary>The road block stands across the gap here.</summary>
        public const float RoadBlockZ = BrailaTownLayout.AreaMinZ + 8f;

        /// <summary>Ridge centres run along a line this far inside the area's edge.</summary>
        public const float RidgeInset = 8f;

        /// <summary>Fields and groves keep out of this band along the edges, which the ridges fill (a ridge reaches at most 58 m in).</summary>
        public const float EdgeBand = 75f;

        /// <summary>The Danube's bank: an unclimbable reed bank (collider) stands from here eastwards, 4 m wide.</summary>
        public const float BankBlockMinX = BrailaTownLayout.QuayEdgeX;
        public const float BankBlockWidth = 4f;

        /// <summary>A ridge's slope never climbs above 50 degrees until its top: the profile as (share of the radius, share of the height).</summary>
        public static readonly float[] RidgeRadii = { 1f, 0.93f, 0.78f, 0.5f, 0f };
        public static readonly float[] RidgeHeights = { 0f, 0.4f, 0.72f, 0.93f, 1f };

        const float k_CellSize = 80f;

        /// <summary>Farms beside the dirt roads: origin of the farmhouse and the yaw its front looks along (towards the road).</summary>
        static readonly float[][] s_Farms =
        {
            new[] { -200f, 56f, 180f },
            new[] { -300f, 32f, 0f },
            new[] { -368f, -120f, 270f },
            new[] { -200f, -238f, 180f },
            new[] { -58f, 250f, 270f },
            new[] { 138f, 300f, 90f },
            new[] { 30f, 432f, 180f },
            new[] { 138f, -150f, 90f },
        };

        /// <summary>The playable ground fields and groves may use: the area less the ridge band and the bank.</summary>
        public static readonly TownRect Inner = new TownRect(BrailaTownLayout.AreaMinX + EdgeBand, BrailaTownLayout.AreaMinZ + EdgeBand,
            BrailaTownLayout.QuayEdgeX - 16f, BrailaTownLayout.AreaMaxZ - EdgeBand);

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

        /// <summary>The ground the road in covers (and a verge): fields, groves and farms keep off it.</summary>
        public static TownRect RoadInCorridor => new TownRect(BrailaTownLayout.RoadInX - 60f, BrailaTownLayout.AreaMinZ - 100f, BrailaTownLayout.RoadInX + 60f, BrailaTownLayout.MinZ);

        /// <summary>Boxes that fields and groves must not touch: the town and its extra edge, every road, the road in and the farms.</summary>
        public static List<TownRect> Blockers()
        {
            var list = new List<TownRect>
            {
                new TownRect(BrailaTownLayout.MinX, BrailaTownLayout.MinZ, BrailaTownLayout.MaxX, BrailaTownLayout.MaxZ).Inflated(12f),
                BrailaTownBlocks.SuburbRing.Inflated(12f),
                RoadInCorridor,
            };
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                list.Add(BrailaTownBlocks.StreetRect(street).Inflated(6f));
            }

            foreach (var yard in FarmYards())
            {
                list.Add(yard.Inflated(6f));
            }

            return list;
        }

        /// <summary>Steep wooded ridges round the area: the edge blockers. Centre, radius and height; the profile is <see cref="RidgeRadii"/>.</summary>
        public static List<FarSite> Ridges()
        {
            var random = new Random(Seed + 5);
            var sites = new List<FarSite>();
            var east = BrailaTownLayout.QuayEdgeX + 6f;
            FillEdge(sites, random, false, BrailaTownLayout.AreaMinX + RidgeInset, BrailaTownLayout.AreaMinZ, BrailaTownLayout.AreaMaxZ);
            FillEdge(sites, random, true, BrailaTownLayout.AreaMaxZ - RidgeInset, BrailaTownLayout.AreaMinX, east);
            FillEdge(sites, random, true, BrailaTownLayout.AreaMinZ + RidgeInset, BrailaTownLayout.AreaMinX, RoadGapMinX);
            FillEdge(sites, random, true, BrailaTownLayout.AreaMinZ + RidgeInset, RoadGapMaxX, east);

            // The far bank's ridge, beyond the river: scenery for the eastern horizon, nobody can reach it.
            FillEdge(sites, random, false, BrailaTownLayout.AreaMaxX - RidgeInset, BrailaTownLayout.AreaMinZ, BrailaTownLayout.AreaMaxZ);
            return sites;
        }

        // Circles of radius 0.62 s with centres s apart cover [from, to] exactly, with 24 % overlap between neighbours.
        static void FillEdge(List<FarSite> sites, Random random, bool alongX, float fixedCoord, float from, float to)
        {
            var count = (int)Math.Ceiling((to - from) / 80f);
            var spacing = (to - from) / (count + 0.24f);
            var radius = 0.62f * spacing;
            for (var i = 0; i < count; i++)
            {
                var c = from + radius + i * spacing;
                var height = radius * (0.8f + 0.2f * (float)random.NextDouble());
                var yaw = (float)random.NextDouble() * 360f;
                sites.Add(new FarSite(alongX ? c : fixedCoord, alongX ? fixedCoord : c, radius, height, yaw));
            }
        }

        /// <summary>The ridge's height above the ground at a distance from its centre (the ridge's own profile).</summary>
        public static float RidgeHeightAt(FarSite ridge, float distance)
        {
            var share = ridge.Radius <= 0f ? 1f : distance / ridge.Radius;
            if (share >= 1f)
            {
                return 0f;
            }

            for (var k = 0; k < RidgeRadii.Length - 1; k++)
            {
                if (share <= RidgeRadii[k] && share >= RidgeRadii[k + 1])
                {
                    var t = (RidgeRadii[k] - share) / (RidgeRadii[k] - RidgeRadii[k + 1]);
                    return (RidgeHeights[k] + (RidgeHeights[k + 1] - RidgeHeights[k]) * t) * ridge.Height;
                }
            }

            return ridge.Height;
        }

        /// <summary>Willows and reeds along the Danube bank, outside the town's stretch (the quay has its own look): a few long strips.</summary>
        public static List<ForestPatch> BankTrees()
        {
            var random = new Random(Seed + 6);
            var patches = new List<ForestPatch>();
            const float chunk = 250f;
            for (var z0 = BrailaTownLayout.AreaMinZ + 10f; z0 < BrailaTownLayout.AreaMaxZ - 10f; z0 += chunk)
            {
                var z1 = Math.Min(z0 + chunk, BrailaTownLayout.AreaMaxZ - 10f);
                var patch = new ForestPatch(162f, (z0 + z1) * 0.5f, (z1 - z0) * 0.5f);
                for (var z = z0; z < z1; z += 7f)
                {
                    var tz = z + (float)random.NextDouble() * 3f;
                    if (tz > BrailaTownLayout.MinZ - 5f && tz < BrailaTownLayout.MaxZ + 5f)
                    {
                        continue;
                    }

                    patch.Trees.Add(new TownTree(158f + (float)random.NextDouble() * 6f, tz, 6f + (float)random.NextDouble() * 4f));
                }

                patches.Add(patch);
            }

            return patches;
        }

        /// <summary>Fields and groves, one candidate per grid cell, skipped where a cell meets a road, a farm, the town or the edge band.</summary>
        public static CountrysideContent Generate()
        {
            var random = new Random(Seed + 3);
            var content = new CountrysideContent();
            var blockers = Blockers();
            for (var x0 = BrailaTownLayout.AreaMinX + EdgeBandCell; x0 < Inner.MaxX; x0 += k_CellSize)
            {
                for (var z0 = BrailaTownLayout.AreaMinZ + EdgeBandCell; z0 < Inner.MaxZ; z0 += k_CellSize)
                {
                    var roll = random.NextDouble();
                    var u1 = (float)random.NextDouble();
                    var u2 = (float)random.NextDouble();
                    var u3 = (float)random.NextDouble();
                    var cell = new TownRect(x0 + 4f, z0 + 4f, x0 + k_CellSize - 4f, z0 + k_CellSize - 4f);
                    if (roll >= 0.65 || !Inside(Inner, cell) || Hits(blockers, cell))
                    {
                        continue;
                    }

                    var cx = x0 + k_CellSize * 0.5f;
                    var cz = z0 + k_CellSize * 0.5f;
                    if (roll < 0.40)
                    {
                        var w = 52f + 18f * u1;
                        var d = 52f + 18f * u2;
                        content.Fields.Add(new FieldPatch(new TownRect(cx - w * 0.5f, cz - d * 0.5f, cx + w * 0.5f, cz + d * 0.5f), (int)(u3 * 4f) % 4));
                    }
                    else
                    {
                        var radius = 26f + 8f * u1;
                        var patch = new ForestPatch(cx, cz, radius);
                        for (var gx = -radius; gx <= radius; gx += 5f)
                        {
                            for (var gz = -radius; gz <= radius; gz += 5f)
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
                    }
                }
            }

            return content;
        }

        // The grid starts at the edge band so cells line up the same everywhere.
        const float EdgeBandCell = EdgeBand;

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
