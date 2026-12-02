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
    /// Where Braila's far backdrop stands (#407, CH-4): hills beyond the water ring round the island, hills on the far bank of the Danube,
    /// poplar lines on the mainland the road in comes from, and rooftops on the far banks. Engine-free so a test can keep every piece out of
    /// the island, the water and the road in. The same seed gives every client the same view.
    /// </summary>
    public static class BrailaFarBackdrop
    {
        /// <summary>The Danube runs from the quay edge to here (about 130 m wide); the far bank starts at this x.</summary>
        public const float FarBankX = BrailaWater.FarBankX;

        /// <summary>Nothing of the backdrop may stand this close to the island (before its own radius).</summary>
        public const float TownMargin = 60f;

        /// <summary>The arrival road runs along this x south of the island; its corridor stays free.</summary>
        public const float RoadX = -20f;
        public const float RoadCorridor = 60f;

        const int k_Seed = 1859;

        /// <summary>True when a piece of this radius at (x, z) overlaps neither the island, any water nor the road in.</summary>
        public static bool IsClear(float x, float z, float radius)
        {
            var m = TownMargin + radius;
            if (x > BrailaWater.LandMinX - m && x < BrailaWater.LandMaxX + m && z > BrailaWater.LandMinZ - m && z < BrailaWater.LandMaxZ + m)
            {
                return false;
            }

            foreach (var body in BrailaWater.Bodies)
            {
                if (body.Rect.Inflated(radius).Contains(x, z))
                {
                    return false;
                }
            }

            return !(z < BrailaWater.LandMinZ && Math.Abs(x - RoadX) < RoadCorridor + radius);
        }

        /// <summary>Tall hills in two loops round the area, beyond the water: the near loop is low, the far loop taller so it shows over the near one.</summary>
        public static List<FarSite> Hills()
        {
            var random = new Random(k_Seed);
            var sites = new List<FarSite>();
            Loop(sites, random, 70, 30f, 90f, 70f, 120f, 35f, 70f);
            Loop(sites, random, 60, 150f, 300f, 120f, 200f, 80f, 130f);
            return sites;
        }

        /// <summary>Low hills on the far bank of the Danube, east of the water (scenery; nobody can get there).</summary>
        public static List<FarSite> FarBankHills()
        {
            var random = new Random(k_Seed + 3);
            var sites = new List<FarSite>();
            for (var z = -600f; z < 1300f; z += 110f)
            {
                var x = Lerp(380f, 460f, random.NextDouble());
                var radius = Lerp(50f, 80f, random.NextDouble());
                var height = Lerp(18f, 35f, random.NextDouble());
                if (IsClear(x, z, radius))
                {
                    sites.Add(new FarSite(x, z, radius, height, 0f));
                }
            }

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

        /// <summary>Poplars in lines along the two field edges beside the road in, on the mainland south of the causeway.</summary>
        public static List<FarSite> Poplars()
        {
            var random = new Random(k_Seed + 1);
            var sites = new List<FarSite>();
            Row(sites, random, -90f, -900f, -90f, -655f, 22f);
            Row(sites, random, 50f, -900f, 50f, -655f, 22f);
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

        /// <summary>Small clusters of house boxes on the far banks: east of the Danube, north of the north channel and west of the salt lake. Radius is the half width.</summary>
        public static List<FarSite> Rooftops()
        {
            var random = new Random(k_Seed + 2);
            var sites = new List<FarSite>();
            Cluster(sites, random, 16, 330f, -200f, 480f, 900f);
            Cluster(sites, random, 12, -200f, 1330f, 160f, 1450f);
            Cluster(sites, random, 10, -1700f, 0f, -1560f, 800f);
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
