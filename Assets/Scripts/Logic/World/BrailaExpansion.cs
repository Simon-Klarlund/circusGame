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
    }

    /// <summary>A static prop of the waterfront or the streets: kind, ground position, yaw in degrees and a size factor.</summary>
    public readonly struct PortProp
    {
        public PortProp(PortPropKind kind, float x, float z, float yaw, float scale)
        {
            Kind = kind;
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

        /// <summary>Plots of neoclassical blocks stay inside this box (x min, z min, x max, z max).</summary>
        public static readonly TownRect CentreBox = new TownRect(26f, 145f, 146f, 534f);

        /// <summary>Port plots and the mill stay inside this box.</summary>
        public static readonly TownRect PortBox = new TownRect(92f, 534f, 146f, 912f);

        /// <summary>The far suburb's plots stay inside this box.</summary>
        public static readonly TownRect FarSuburbBox = new TownRect(-346f, 214f, -154f, 316f);

        /// <summary>The boulevard's centre line and the trees' offset from it.</summary>
        public const float BoulevardX = 100f;
        public const float BoulevardTreeOffset = 7.5f;
        public const float BoulevardLampOffset = 10.4f;

        /// <summary>The promenade between the quay road and the quay edge: trees and lamps stand on these x.</summary>
        public const float PromenadeTreeX = 158f;
        public const float PromenadeLampX = 165f;
        public const float PromenadeMinZ = 140f;
        public const float PromenadeMaxZ = 895f;

        /// <summary>The far suspension bridge: it spans the Danube here (north of the island), deck height and towers.</summary>
        public const float BridgeZ = 1450f;
        public const float BridgeX = 234f;

        /// <summary>The boulevard's roundabouts (#449) sit on the crossings with the first, third and fifth cross street.</summary>
        public static readonly float[] RoundaboutZ = { 190f, 350f, 510f };

        /// <summary>The mill's brick chimney stands here; the tallest thing in Braila after the clock tower.</summary>
        public const float ChimneyX = 136f;
        public const float ChimneyZ = 572f;
        public const float ChimneyHeight = 46f;

        /// <summary>Crane z positions on the quay (their legs stand on x 158 and 166).</summary>
        public static readonly float[] CraneZ = { 660f, 735f, 820f, 880f };

        /// <summary>The hand-placed buildings: the mill complex and the port's silos and grain elevator.</summary>
        public static List<TownBuilding> UniqueBuildings()
        {
            var b = new List<TownBuilding>();
            // The mill faces the quay road (east): width runs along z.
            b.Add(new TownBuilding(BuildingKind.Mill, 118f, 556f, 40f, 18f, 17f, RoofKind.Pitched, 90f, 0, false, TownDistrict.Port));
            b.Add(new TownBuilding(BuildingKind.Mill, 118f, 600f, 30f, 14f, 13f, RoofKind.Pitched, 90f, 1, false, TownDistrict.Port));
            b.Add(new TownBuilding(BuildingKind.Mill, 136f, 556f, 14f, 8f, 8f, RoofKind.Pitched, 90f, 2, false, TownDistrict.Port));
            b.Add(new TownBuilding(BuildingKind.MillChimney, ChimneyX, ChimneyZ, 3.4f, 3.4f, ChimneyHeight, RoofKind.Flat, 0f, 0, false, TownDistrict.Port));

            // Six grain silos in two rows and the elevator behind them.
            foreach (var z in new[] { 690f, 701f })
            {
                foreach (var x in new[] { 116f, 127f, 138f })
                {
                    b.Add(new TownBuilding(BuildingKind.Silo, x, z, 9f, 9f, 26f, RoofKind.Flat, 0f, 0, false, TownDistrict.Port));
                }
            }

            b.Add(new TownBuilding(BuildingKind.Mill, 127f, 726f, 30f, 12f, 30f, RoofKind.Pitched, 90f, 3, false, TownDistrict.Port));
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
            foreach (var z in new[] { 650f, 690f, 760f, 800f, 850f, 872f })
            {
                list.Add(new PortProp(PortPropKind.Pontoon, 171.5f, z, 0f, 1f));
                list.Add(new PortProp(PortPropKind.Boat, 176.5f, z + (float)(random.NextDouble() - 0.5) * 6f, (float)(random.NextDouble() - 0.5) * 10f, 1.1f + 0.5f * (float)random.NextDouble()));
                if (random.NextDouble() < 0.6)
                {
                    list.Add(new PortProp(PortPropKind.Boat, 182f, z + (float)(random.NextDouble() - 0.5) * 8f, (float)(random.NextDouble() - 0.5) * 14f, 0.9f + 0.4f * (float)random.NextDouble()));
                }
            }

            foreach (var z in new[] { 240f, 330f, 420f })
            {
                list.Add(new PortProp(PortPropKind.Pontoon, 171.5f, z, 0f, 0.6f));
                list.Add(new PortProp(PortPropKind.Boat, 175.5f, z + 2f, (float)(random.NextDouble() - 0.5) * 10f, 0.6f));
            }

            foreach (var z in LampStations(PromenadeMinZ + 8f, PromenadeMaxZ, 24f, true))
            {
                list.Add(new PortProp(PortPropKind.Lamp, PromenadeLampX, z, 0f, 1f));
            }

            foreach (var z in LampStations(150f, 516f, 24f, false))
            {
                list.Add(new PortProp(PortPropKind.Lamp, BoulevardX - BoulevardLampOffset, z, 0f, 1f));
                list.Add(new PortProp(PortPropKind.Lamp, BoulevardX + BoulevardLampOffset, z + 12f, 0f, 1f));
            }

            foreach (var z in RoundaboutZ)
            {
                list.Add(new PortProp(PortPropKind.Roundabout, BoulevardX, z, 0f, 1f));
            }

            // Flower beds along both rows of trees, between the lamps and clear of the crossings (yaw 90: the bed runs along z).
            foreach (var z in LampStations(150f, 516f, 24f, false))
            {
                if (!NearCrossStreet(z + 6f, 9f))
                {
                    list.Add(new PortProp(PortPropKind.FlowerBed, BoulevardX - 5.2f, z + 6f, 90f, 1f));
                }

                if (!NearCrossStreet(z + 18f, 9f))
                {
                    list.Add(new PortProp(PortPropKind.FlowerBed, BoulevardX + 5.2f, z + 18f, 90f, 1f));
                }
            }

            list.Add(new PortProp(PortPropKind.SuspensionBridge, BridgeX, BridgeZ, 0f, 1f));
            return list;
        }

        // Evenly spaced stations that keep away from the cranes (promenade) or the cross streets (boulevard).
        static List<float> LampStations(float from, float to, float spacing, bool avoidCranes)
        {
            var stations = new List<float>();
            for (var z = from; z <= to; z += spacing)
            {
                if (avoidCranes ? NearCrane(z, 8f) : NearCrossStreet(z, 5f))
                {
                    continue;
                }

                stations.Add(z);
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

        static bool NearCrossStreet(float z, float margin)
        {
            foreach (var street in BrailaTownLayout.CentreStreets)
            {
                if (street.Z0 == street.Z1 && Math.Abs(z - street.Z0) < street.Width * 0.5f + margin)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Trees along the boulevard (two rows) and the promenade, in patches of about 120 m so each is culled as one mesh.</summary>
        public static List<ForestPatch> TreeLines()
        {
            var random = new Random(Seed + 1);
            var patches = new List<ForestPatch>();
            const float chunk = 120f;
            for (var z0 = 148f; z0 < PromenadeMaxZ; z0 += chunk)
            {
                var z1 = Math.Min(z0 + chunk, PromenadeMaxZ);
                var patch = new ForestPatch(130f, (z0 + z1) * 0.5f, 60f);
                for (var z = z0; z < z1; z += 9f)
                {
                    if (z < 520f && !NearCrossStreet(z, 4f))
                    {
                        patch.Trees.Add(new TownTree(BoulevardX - BoulevardTreeOffset, z, 6f + 2f * (float)random.NextDouble()));
                        patch.Trees.Add(new TownTree(BoulevardX + BoulevardTreeOffset, z + 4.5f, 6f + 2f * (float)random.NextDouble()));
                    }

                    if (!NearCrane(z, 6f))
                    {
                        patch.Trees.Add(new TownTree(PromenadeTreeX, z + 2f, 6f + 3f * (float)random.NextDouble()));
                    }
                }

                patches.Add(patch);
            }

            return patches;
        }

        /// <summary>Colours of the painted pavement: the level maps these indices to tints.</summary>
        public const int PavingColours = 6;

        /// <summary>
        /// The boulevard's painted pavement: six lengthwise stripes across the 18 m in front of the trees, and a cream cross band every
        /// 24 m. Flat strips drawn over the cobble, no colliders.
        /// </summary>
        public static List<PavingStrip> BoulevardPaving()
        {
            var strips = new List<PavingStrip>();
            const float from = 148f;
            const float to = 518f;
            for (var i = 0; i < 6; i++)
            {
                var x0 = BoulevardX - 9f + i * 3f;
                strips.Add(new PavingStrip(new TownRect(x0, from, x0 + 3f, to), i % 5));
            }

            for (var z = from + 12f; z < to - 4f; z += 24f)
            {
                strips.Add(new PavingStrip(new TownRect(BoulevardX - 9f, z, BoulevardX + 9f, z + 1.5f), 5));
            }

            return strips;
        }
    }
}
