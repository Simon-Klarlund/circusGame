using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>What a <see cref="PortProp"/> is. Each is one generated mesh (<see cref="PortMeshes"/>).</summary>
    public enum PortPropKind
    {
        Crane,
        Boat,
        Pontoon,
        Lamp,
        SuspensionBridge,
        Roundabout,
        FlowerBed,

        /// <summary>A clay pot of flowers by a front door (<see cref="TownGreens"/>).</summary>
        FlowerPot,

        /// <summary>A wooden park bench on iron legs, facing local +z.</summary>
        Bench,

        // Town life (#479): where they stand is TownGreens.Life.cs, the look TownLifeMeshes.
        Campfire,
        Tent,
        LogBench,
        Poster,
        Billboard,
        PosterColumn,
        StreetBunting,
        CafeTable,
        Laundry,
        Swing,
        Seesaw,
        CrateStack,
        Cat,
        Pigeons,
        HayBale,
    }

    /// <summary>A static prop of the waterfront or the streets: kind, ground position, yaw in degrees, a size factor and a look variant (poster design, tent colour, bunting span).</summary>
    public readonly struct PortProp
    {
        public PortProp(PortPropKind kind, float x, float z, float yaw, float scale, int variant = 0)
        {
            Kind = kind;
            Variant = variant;
            X = x;
            Z = z;
            Yaw = yaw;
            Scale = scale;
        }

        public PortPropKind Kind { get; }
        public float X { get; }
        public float Z { get; }
        public float Yaw { get; }
        public float Scale { get; }
        public int Variant { get; }
    }

    /// <summary>One flat band of the boulevard's painted pavement. <see cref="Colour"/> indexes the level's palette.</summary>
    public readonly struct PavingStrip
    {
        public PavingStrip(TownRect rect, int colour)
        {
            Rect = rect;
            Colour = colour;
        }

        public TownRect Rect { get; }
        public int Colour { get; }
    }

    /// <summary>
    /// The growth of Braila in the 2 km world (#442), in the style of the real city: the neoclassical old centre with its tree-lined
    /// pedestrian boulevard and painted pavement, the long Danube promenade with trees and lamps, the old mill with its tall brick
    /// chimney, and the port up the river with grain silos, cranes and moored boats. Engine-free and deterministic. The neoclassical
    /// blocks and the far suburb come from <see cref="BrailaTownBlocks"/> (plots along the new streets); this class holds the
    /// hand-placed pieces, the props, the tree lines and the pavement.
    /// </summary>
    public static class BrailaExpansion
    {
        public const int Seed = 2301;

        /// <summary>Plots of neoclassical blocks stay inside this box (x min, z min, x max, z max). It reaches west past the old 26 for ring 4's outer row (#461).</summary>
        public static readonly TownRect CentreBox = new TownRect(24f, BrailaTownLayout.FanZ - 126f, 146f, -31f);

        /// <summary>Port plots and the mill stay inside this box.</summary>
        public static readonly TownRect PortBox = new TownRect(92f, 172f, 146f, 366f);

        /// <summary>The far suburb's plots stay inside this box.</summary>
        public static readonly TownRect FarSuburbBox = new TownRect(-156f, -236f, 56f, -66f);

        /// <summary>The boulevard's centre line (it runs west along this z from ring 1 to the last ring, #461, #496) and the trees' offset from it.</summary>
        public const float BoulevardZ = BrailaTownLayout.FanZ;
        public const float BoulevardMinX = BrailaTownLayout.FanX - 108f;
        public const float BoulevardMaxX = BrailaTownLayout.FanX - 40f;
        public const float BoulevardTreeOffset = 7.5f;
        public const float BoulevardLampOffset = 10.4f;

        /// <summary>The promenade between the quay road and the quay edge: trees and lamps stand on these x.</summary>
        public const float PromenadeTreeX = 158f;
        public const float PromenadeLampX = 165f;
        public const float PromenadeMinZ = 140f;
        public const float PromenadeMaxZ = 355f;

        /// <summary>The far suspension bridge: it spans the Danube here (north of the island), deck height and towers.</summary>
        public const float BridgeZ = 1450f;
        public const float BridgeX = 234f;

        /// <summary>The boulevard's roundabouts (#449) sit on its crossings with the rings after the first (x = fan centre - ring radius).</summary>
        public static readonly float[] RoundaboutX = { BrailaTownLayout.FanX - BrailaTownLayout.RingRadii[1], BrailaTownLayout.FanX - BrailaTownLayout.RingRadii[2] };

        /// <summary>The mill's brick chimney stands here; the tallest thing in Braila after the clock tower.</summary>
        public const float ChimneyX = 136f;
        public const float ChimneyZ = 201f;
        public const float ChimneyHeight = 28f;

        /// <summary>Crane z positions on the quay (their legs stand on x 158 and 166).</summary>
        public static readonly float[] CraneZ = { 262f, 300f, 340f };

        /// <summary>The hand-placed buildings: the mill complex and the port's silos and grain elevator.</summary>
        public static List<TownBuilding> UniqueBuildings()
        {
            var b = new List<TownBuilding>();
            // The mill faces the quay road (east): width runs along z.
            // Heights kept near the town's houses (#496); only the chimney and the silos stand out.
            b.Add(new TownBuilding(BuildingKind.Mill, 118f, 185f, 30f, 14f, 11f, RoofKind.Pitched, 90f, 0, false, TownDistrict.Port));
            b.Add(new TownBuilding(BuildingKind.Mill, 118f, 220f, 24f, 12f, 9f, RoofKind.Pitched, 90f, 1, false, TownDistrict.Port));
            b.Add(new TownBuilding(BuildingKind.Mill, 136f, 185f, 14f, 8f, 7f, RoofKind.Pitched, 90f, 2, false, TownDistrict.Port));
            b.Add(new TownBuilding(BuildingKind.MillChimney, ChimneyX, ChimneyZ, 3.4f, 3.4f, ChimneyHeight, RoofKind.Flat, 0f, 0, false, TownDistrict.Port));

            // Six grain silos in two rows and the elevator behind them.
            foreach (var z in new[] { 260f, 271f })
            {
                foreach (var x in new[] { 116f, 127f, 138f })
                {
                    b.Add(new TownBuilding(BuildingKind.Silo, x, z, 9f, 9f, 16f, RoofKind.Flat, 0f, 0, false, TownDistrict.Port));
                }
            }

            b.Add(new TownBuilding(BuildingKind.Mill, 127f, 292f, 26f, 11f, 14f, RoofKind.Pitched, 90f, 3, false, TownDistrict.Port));
            return b;
        }

        /// <summary>Cranes, pontoons, moored boats, street lamps and the far suspension bridge.</summary>
        public static List<PortProp> Props()
        {
            var random = new Random(Seed);
            var list = new List<PortProp>();
            foreach (var z in CraneZ)
            {
                list.Add(new PortProp(PortPropKind.Crane, 162f, z, 0f, 1f));
            }

            // Pontoons stick out from the quay into the river; boats lie against them. The big ones are the port's, the small ones the promenade's.
            foreach (var z in new[] { 255f, 280f, 318f, 352f })
            {
                list.Add(new PortProp(PortPropKind.Pontoon, 171.5f, z, 0f, 1f));
                list.Add(new PortProp(PortPropKind.Boat, 176.5f, z + (float)(random.NextDouble() - 0.5) * 6f, (float)(random.NextDouble() - 0.5) * 10f, 1.1f + 0.5f * (float)random.NextDouble()));
                if (random.NextDouble() < 0.6)
                {
                    list.Add(new PortProp(PortPropKind.Boat, 182f, z + (float)(random.NextDouble() - 0.5) * 8f, (float)(random.NextDouble() - 0.5) * 14f, 0.9f + 0.4f * (float)random.NextDouble()));
                }
            }

            foreach (var z in new[] { BrailaTownLayout.FanZ - 25f, BrailaTownLayout.FanZ + 25f, 160f })
            {
                list.Add(new PortProp(PortPropKind.Pontoon, 171.5f, z, 0f, 0.6f));
                list.Add(new PortProp(PortPropKind.Boat, 175.5f, z + 2f, (float)(random.NextDouble() - 0.5) * 10f, 0.6f));
            }

            foreach (var z in LampStations(PromenadeMinZ + 8f, PromenadeMaxZ, 24f))
            {
                list.Add(new PortProp(PortPropKind.Lamp, PromenadeLampX, z, 0f, 1f));
            }

            // The boulevard runs along x now: lamps on both kerbs, clear of the crossings.
            foreach (var x in BoulevardStations())
            {
                list.Add(new PortProp(PortPropKind.Lamp, x, BoulevardZ - BoulevardLampOffset, 0f, 1f));
                if (!NearCrossing(x - 8f, 5f))
                {
                    list.Add(new PortProp(PortPropKind.Lamp, x - 8f, BoulevardZ + BoulevardLampOffset, 0f, 1f));
                }
            }

            // Flower beds between the lamps and the trees (yaw 0: a bed runs along x), alternating sides every 8 m, clear of the crossings.
            var side = 1;
            for (var x = BoulevardMaxX - 6f; x > BoulevardMinX + 4f; x -= 8f, side = -side)
            {
                if (!NearCrossing(x, 6.5f))
                {
                    list.Add(new PortProp(PortPropKind.FlowerBed, x, BoulevardZ + side * 5.2f, 0f, 1f));
                }
            }

            foreach (var x in RoundaboutX)
            {
                list.Add(new PortProp(PortPropKind.Roundabout, x, BoulevardZ, 0f, 1f));
            }

            list.Add(new PortProp(PortPropKind.SuspensionBridge, BridgeX, BridgeZ, 0f, 1f));
            return list;
        }

        // Evenly spaced lamp stations along the promenade that keep away from the cranes.
        static List<float> LampStations(float from, float to, float spacing)
        {
            var stations = new List<float>();
            for (var z = from; z <= to; z += spacing)
            {
                if (!NearCrane(z, 8f))
                {
                    stations.Add(z);
                }
            }

            return stations;
        }

        // Lamp stations on the boulevard, west from the first ring, clear of the crossings.
        static List<float> BoulevardStations()
        {
            var stations = new List<float>();
            for (var x = BoulevardMaxX - 2f; x > BoulevardMinX + 6f; x -= 16f)
            {
                if (!NearCrossing(x, 5f))
                {
                    stations.Add(x);
                }
            }

            return stations;
        }

        static bool NearCrane(float z, float margin)
        {
            foreach (var crane in CraneZ)
            {
                if (Math.Abs(z - crane) < margin + 5f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when x on the boulevard is within a ring's width and <paramref name="margin"/> of one of the rings (a crossing).</summary>
        static bool NearCrossing(float x, float margin)
        {
            var radius = BrailaTownLayout.FanX - x;
            for (var i = 0; i < BrailaTownLayout.RingRadii.Length; i++)
            {
                if (Math.Abs(radius - BrailaTownLayout.RingRadii[i]) < BrailaTownLayout.RingWidths[i] * 0.5f + margin)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Trees along the boulevard (two rows, x 4..108) and the promenade, in patches of about 120 m so each is culled as one mesh.</summary>
        public static List<ForestPatch> TreeLines()
        {
            var random = new Random(Seed + 1);
            var patches = new List<ForestPatch>();
            const float chunk = 120f;
            for (var z0 = 148f; z0 < PromenadeMaxZ; z0 += chunk)
            {
                var z1 = Math.Min(z0 + chunk, PromenadeMaxZ);
                var patch = new ForestPatch(PromenadeTreeX, (z0 + z1) * 0.5f, 60f);
                for (var z = z0; z < z1; z += 9f)
                {
                    if (!NearCrane(z, 6f))
                    {
                        patch.Trees.Add(new TownTree(PromenadeTreeX, z + 2f, 6f + 3f * (float)random.NextDouble()));
                    }
                }

                patches.Add(patch);
            }

            // The boulevard's rows are cut into patches of 56 m along x; none grows at a crossing.
            for (var x0 = BoulevardMinX + 4f; x0 < BoulevardMaxX; x0 += 56f)
            {
                var x1 = Math.Min(x0 + 56f, BoulevardMaxX);
                var patch = new ForestPatch((x0 + x1) * 0.5f, BoulevardZ, 40f);
                for (var x = x0; x < x1; x += 9f)
                {
                    if (!NearCrossing(x, 4f))
                    {
                        patch.Trees.Add(new TownTree(x, BoulevardZ - BoulevardTreeOffset, 6f + 2f * (float)random.NextDouble()));
                    }

                    if (!NearCrossing(x + 4.5f, 4f))
                    {
                        patch.Trees.Add(new TownTree(x + 4.5f, BoulevardZ + BoulevardTreeOffset, 6f + 2f * (float)random.NextDouble()));
                    }
                }

                patches.Add(patch);
            }

            return patches;
        }

        /// <summary>Colours of the painted pavement: the level maps these indices to tints.</summary>
        public const int PavingColours = 6;

        /// <summary>
        /// The boulevard's painted pavement: six stripes along it across the 18 m in front of the trees, and a cream cross band every
        /// 24 m. Flat strips drawn over the cobble, no colliders.
        /// </summary>
        public static List<PavingStrip> BoulevardPaving()
        {
            var strips = new List<PavingStrip>();
            const float from = BoulevardMinX + 2f;
            const float to = BoulevardMaxX - 2f;
            for (var i = 0; i < 6; i++)
            {
                var z0 = BoulevardZ - 9f + i * 3f;
                strips.Add(new PavingStrip(new TownRect(from, z0, to, z0 + 3f), i % 5));
            }

            for (var x = from + 12f; x < to - 4f; x += 24f)
            {
                strips.Add(new PavingStrip(new TownRect(x, BoulevardZ - 9f, x + 1.5f, BoulevardZ + 9f), 5));
            }

            return strips;
        }
    }
}
