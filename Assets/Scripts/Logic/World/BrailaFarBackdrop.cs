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

        /// <summary>Nothing of the backdrop may stand this close to the town's bounds (before its own radius).</summary>
        public const float TownMargin = 40f;

        /// <summary>The arrival road runs along this x south of the town; its corridor stays free.</summary>
        public const float RoadX = -20f;
        public const float RoadCorridor = 60f;

        const int k_Seed = 1859;
        const float k_CentreX = 70f;
        const float k_CentreZ = 70f;

        /// <summary>True when a piece of this radius at (x, z) overlaps neither the town, the river channel nor the road in.</summary>
        public static bool IsClear(float x, float z, float radius)
        {
            var m = TownMargin + radius;
            if (x > BrailaTownLayout.MinX - m && x < BrailaTownLayout.MaxX + m && z > BrailaTownLayout.MinZ - m && z < BrailaTownLayout.MaxZ + m)
            {
                return false;
            }

            if (x - radius < FarBankX && x + radius > BrailaTownLayout.QuayEdgeX)
            {
                return false;
            }

            return !(z < BrailaTownLayout.MinZ && Math.Abs(x - RoadX) < RoadCorridor + radius);
        }

        /// <summary>Low hills in two rings round the town; the far ring is taller so it shows over the near one.</summary>
        public static List<FarSite> Hills()
        {
            var random = new Random(k_Seed);
            var sites = new List<FarSite>();
            Ring(sites, random, 18, 300f, 360f, 90f, 150f, 16f, 34f);
            Ring(sites, random, 18, 430f, 540f, 140f, 220f, 40f, 70f);
            return sites;
        }

        static void Ring(List<FarSite> sites, Random random, int count, float minRing, float maxRing, float minRadius, float maxRadius,
            float minHeight, float maxHeight)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = (i + (float)random.NextDouble() * 0.6f) / count * 2f * Math.PI;
                var ring = Lerp(minRing, maxRing, random.NextDouble());
                var radius = Lerp(minRadius, maxRadius, random.NextDouble());
                var x = k_CentreX + (float)Math.Cos(angle) * ring;
                var z = k_CentreZ + (float)Math.Sin(angle) * ring;
                var height = Lerp(minHeight, maxHeight, random.NextDouble());
                if (IsClear(x, z, radius))
                {
                    sites.Add(new FarSite(x, z, radius, height, 0f));
                }
            }
        }

        /// <summary>Poplars in lines: along the far bank, along two field edges beside the road in, west and north of the town.</summary>
        public static List<FarSite> Poplars()
        {
            var random = new Random(k_Seed + 1);
            var sites = new List<FarSite>();
            Row(sites, random, FarBankX + 6f, -250f, FarBankX + 6f, 520f, 16f);
            Row(sites, random, -90f, -700f, -90f, -60f, 22f);
            Row(sites, random, 50f, -700f, 50f, -60f, 22f);
            Row(sites, random, -100f, -10f, -100f, 190f, 20f);
            Row(sites, random, -20f, 215f, 200f, 215f, 18f);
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

        /// <summary>Small clusters of house boxes: two villages on the far bank and a fringe north of the town. Radius is the half width.</summary>
        public static List<FarSite> Rooftops()
        {
            var random = new Random(k_Seed + 2);
            var sites = new List<FarSite>();
            Cluster(sites, random, 14, FarBankX + 25f, 110f, FarBankX + 90f, 200f);
            Cluster(sites, random, 12, FarBankX + 25f, -210f, FarBankX + 90f, -120f);
            Cluster(sites, random, 18, 30f, 235f, 200f, 285f);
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
