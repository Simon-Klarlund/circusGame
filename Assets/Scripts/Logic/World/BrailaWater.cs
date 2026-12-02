using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>One river, lake or channel as a flat rectangle of water (world metres).</summary>
    public readonly struct WaterBody
    {
        public WaterBody(string name, float minX, float minZ, float maxX, float maxZ)
        {
            Name = name;
            Rect = new TownRect(minX, minZ, maxX, maxZ);
        }

        public string Name { get; }
        public TownRect Rect { get; }
    }

    /// <summary>
    /// The water round Braila's island (K-2km, #442). The playable land is the rectangle <c>Land*</c>; the Danube runs along its east
    /// side and round the north, and a salt lake with marsh channels closes the west and the south, so the land is an island and
    /// nobody can walk out of the world. The only dry way in is the causeway over the south channel, which the road in uses; the
    /// road block stands on it. Engine-free so tests can prove the ring is closed. The level draws the water and puts an invisible
    /// wall into it a little out from every shore ("too deep to wade").
    /// </summary>
    public static class BrailaWater
    {
        /// <summary>The walkable island: from the west shore to the quay edge, from the south shore to the north shore.</summary>
        public const float LandMinX = -1300f;
        public const float LandMaxX = BrailaTownLayout.QuayEdgeX;
        public const float LandMinZ = -500f;
        public const float LandMaxZ = 1130f;

        /// <summary>The causeway (a bridge on piers) carries the road in over the south channel, from its far shore to the island's south shore.</summary>
        public const float CausewayMinZ = -640f;
        public const float CausewayMaxZ = LandMinZ;

        /// <summary>Parapet to centre line: the causeway is twice this wide, round <see cref="BrailaTownLayout.RoadInX"/>.</summary>
        public const float CausewayHalfWidth = 8f;

        /// <summary>The invisible deep-water wall starts this far out from the shore, so a walker stops at the water's edge.</summary>
        public const float WallInset = 0.5f;

        /// <summary>The Danube along the east and round the north, the salt lake in the west and the south channel: a closed ring round the land.</summary>
        public static readonly WaterBody[] Bodies =
        {
            new WaterBody("Danube", BrailaTownLayout.QuayEdgeX, -1600f, 300f, 1900f),
            new WaterBody("North channel", -1500f, LandMaxZ, BrailaTownLayout.QuayEdgeX, 1300f),
            new WaterBody("Salt lake", -1500f, -640f, LandMinX, LandMaxZ),
            new WaterBody("South channel", -1500f, CausewayMinZ, BrailaTownLayout.QuayEdgeX, LandMinZ),
        };

        /// <summary>The far bank of the Danube starts here (the water ends); it is scenery, nobody can reach it.</summary>
        public const float FarBankX = 300f;

        public static bool IsLand(float x, float z) => x >= LandMinX && x <= LandMaxX && z >= LandMinZ && z <= LandMaxZ;

        /// <summary>True on the causeway's deck strip (between its parapets).</summary>
        public static bool OnCauseway(float x, float z) =>
            Math.Abs(x - BrailaTownLayout.RoadInX) <= CausewayHalfWidth && z >= CausewayMinZ && z <= CausewayMaxZ;

        /// <summary>True when z lies in the causeway's length (the south channel).</summary>
        public static bool InBridgeBand(float z) => z >= CausewayMinZ && z <= CausewayMaxZ;

        /// <summary>True in any water body that is not carried by the causeway.</summary>
        public static bool IsOpenWater(float x, float z)
        {
            if (OnCauseway(x, z))
            {
                return false;
            }

            foreach (var body in Bodies)
            {
                if (body.Rect.Contains(x, z))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Flat ground for the backdrop: the square +-<paramref name="extent"/> less the water and the island (which has its own ground),
        /// cut along every water edge so each piece is a plain rectangle and none lies under water.
        /// </summary>
        public static List<TownRect> GroundPieces(float extent)
        {
            var xs = new List<float> { -extent, extent };
            var zs = new List<float> { -extent, extent };
            foreach (var body in Bodies)
            {
                AddCut(xs, body.Rect.MinX, extent);
                AddCut(xs, body.Rect.MaxX, extent);
                AddCut(zs, body.Rect.MinZ, extent);
                AddCut(zs, body.Rect.MaxZ, extent);
            }

            xs.Sort();
            zs.Sort();
            var pieces = new List<TownRect>();
            for (var i = 0; i < xs.Count - 1; i++)
            {
                for (var j = 0; j < zs.Count - 1; j++)
                {
                    if (xs[i + 1] - xs[i] < 0.01f || zs[j + 1] - zs[j] < 0.01f)
                    {
                        continue;
                    }

                    var cx = (xs[i] + xs[i + 1]) * 0.5f;
                    var cz = (zs[j] + zs[j + 1]) * 0.5f;
                    var covered = IsLand(cx, cz);
                    foreach (var body in Bodies)
                    {
                        covered |= body.Rect.Contains(cx, cz);
                    }

                    if (!covered)
                    {
                        pieces.Add(new TownRect(xs[i], zs[j], xs[i + 1], zs[j + 1]));
                    }
                }
            }

            return pieces;
        }

        static void AddCut(List<float> cuts, float value, float extent)
        {
            if (value > -extent && value < extent && !cuts.Contains(value))
            {
                cuts.Add(value);
            }
        }
    }
}
