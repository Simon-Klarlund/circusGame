using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>One far-away piece (a hill, a poplar or a rooftop): centre on the ground, half-size footprint and height.</summary>
    public readonly struct FarSite
    {
        public FarSite(float x, float z, float radius, float height, float yaw)
        {
            X = x;
            Z = z;
            Radius = radius;
            Height = height;
            Yaw = yaw;
        }

        public float X { get; }
        public float Z { get; }
        public float Radius { get; }
        public float Height { get; }
        public float Yaw { get; }
    }

    /// <summary>
    /// Where Braila's far backdrop stands (#407, CH-4): hills round the town, poplar lines, and rooftops on the far bank of
    /// the Danube and beyond the north edge. Engine-free so a test can keep every piece out of the walkable town, the
    /// river channel and the road in. The same seed gives every client the same view.
    /// </summary>
    public static class BrailaFarBackdrop
    {
        /// <summary>The Danube runs from the quay edge to here (about 130 m wide); the far bank starts at this x.</summary>
        public const float FarBankX = 300f;

        /// <summary>Nothing of the backdrop may stand this close to the play area's edge (before its own radius); the edge ridges reach 40 m out.</summary>
        public const float TownMargin = 60f;

        /// <summary>The arrival road runs along this x south of the town; its corridor stays free.</summary>
        public const float RoadX = -20f;
        public const float RoadCorridor = 60f;

        const int k_Seed = 1859;

        /// <summary>True when a piece of this radius at (x, z) overlaps neither the town, the river channel nor the road in.</summary>
        public static bool IsClear(float x, float z, float radius)
        {
            var m = TownMargin + radius;
            if (x > BrailaTownLayout.AreaMinX - m && x < BrailaTownLayout.AreaMaxX + m && z > BrailaTownLayout.AreaMinZ - m && z < BrailaTownLayout.AreaMaxZ + m)
            {
                return false;
            }

            if (x - radius < FarBankX && x + radius > BrailaTownLayout.QuayEdgeX)
            {
                return false;
            }

            return !(z < BrailaTownLayout.AreaMinZ && Math.Abs(x - RoadX) < RoadCorridor + radius);
        }

        /// <summary>Tall hills in two loops just outside the play area, behind the edge ridges; the far loop is taller so it shows over the near one.</summary>
        public static List<FarSite> Hills()
        {
            var random = new Random(k_Seed);
            var sites = new List<FarSite>();
            Loop(sites, random, 30, 250f, 330f, 90f, 150f, 50f, 90f);
            Loop(sites, random, 30, 450f, 600f, 140f, 220f, 90f, 150f);
            return sites;
        }

        // Points spread along the rectangle round the play area, pushed out by a random offset.
        static void Loop(List<FarSite> sites, Random random, int count, float minOffset, float maxOffset, float minRadius, float maxRadius,
            float minHeight, float maxHeight)
        {
            var width = BrailaTownLayout.AreaMaxX - BrailaTownLayout.AreaMinX;
            var depth = BrailaTownLayout.AreaMaxZ - BrailaTownLayout.AreaMinZ;
            for (var i = 0; i < count; i++)
            {
                var along = (i + (float)random.NextDouble() * 0.6f) / count * 2f * (width + depth);
                var offset = Lerp(minOffset, maxOffset, random.NextDouble());
                float x, z;
                if (along < width)
                {
                    x = BrailaTownLayout.AreaMinX + along;
                    z = BrailaTownLayout.AreaMinZ - offset;
                }
                else if (along < width + depth)
                {
                    x = BrailaTownLayout.AreaMaxX + offset;
                    z = BrailaTownLayout.AreaMinZ + (along - width);
                }
                else if (along < 2f * width + depth)
                {
                    x = BrailaTownLayout.AreaMaxX - (along - width - depth);
                    z = BrailaTownLayout.AreaMaxZ + offset;
                }
                else
                {
                    x = BrailaTownLayout.AreaMinX - offset;
                    z = BrailaTownLayout.AreaMaxZ - (along - 2f * width - depth);
                }

                var radius = Lerp(minRadius, maxRadius, random.NextDouble());
                var height = Lerp(minHeight, maxHeight, random.NextDouble());
                if (IsClear(x, z, radius))
                {
                    sites.Add(new FarSite(x, z, radius, height, 0f));
                }
            }
        }

        /// <summary>Poplars in lines along the two field edges beside the road in, south of the area (the road block is the last sight of it).</summary>
        public static List<FarSite> Poplars()
        {
            var random = new Random(k_Seed + 1);
            var sites = new List<FarSite>();
            Row(sites, random, -90f, -700f, -90f, -410f, 22f);
            Row(sites, random, 50f, -700f, 50f, -410f, 22f);
            return sites;
        }

        static void Row(List<FarSite> sites, Random random, float x0, float z0, float x1, float z1, float spacing)
        {
            var length = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
            for (var d = 0f; d <= length; d += spacing)
            {
                var t = length > 0f ? d / length : 0f;
                var x = x0 + (x1 - x0) * t + (float)(random.NextDouble() - 0.5) * 3f;
                var z = z0 + (z1 - z0) * t + (float)(random.NextDouble() - 0.5) * 3f;
                var height = Lerp(14f, 21f, random.NextDouble());
                if (IsClear(x, z, 3f))
                {
                    sites.Add(new FarSite(x, z, 2.4f, height, 0f));
                }
            }
        }

        /// <summary>Small clusters of house boxes: a village beyond the east edge and a fringe beyond the north edge. Radius is the half width.</summary>
        public static List<FarSite> Rooftops()
        {
            var random = new Random(k_Seed + 2);
            var sites = new List<FarSite>();
            Cluster(sites, random, 14, 480f, 100f, 560f, 260f);
            Cluster(sites, random, 12, 30f, 690f, 300f, 760f);
            return sites;
        }

        static void Cluster(List<FarSite> sites, Random random, int count, float minX, float minZ, float maxX, float maxZ)
        {
            for (var i = 0; i < count; i++)
            {
                var width = Lerp(9f, 15f, random.NextDouble());
                var x = Lerp(minX, maxX, random.NextDouble());
                var z = Lerp(minZ, maxZ, random.NextDouble());
                var yaw = random.Next(2) * 90f;
                var height = Lerp(5f, 9f, random.NextDouble());
                if (IsClear(x, z, width * 0.5f))
                {
                    sites.Add(new FarSite(x, z, width * 0.5f, height, yaw));
                }
            }
        }

        static float Lerp(float a, float b, double t) => a + (b - a) * (float)t;
    }
}
