using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>A place the photo tour stands to take its pictures.</summary>
    public readonly struct PhotoSpot
    {
        public PhotoSpot(string name, float x, float z)
        {
            Name = name;
            X = x;
            Z = z;
        }

        public string Name { get; }
        public float X { get; }
        public float Z { get; }
    }

    /// <summary>
    /// The places the <c>-phototour</c> switch visits for playtest screenshots: the plan's named spots, every park hill and points along the
    /// streets, at least <see cref="MinSpacing"/> apart, up to <see cref="Count"/>. Engine-free and deterministic.
    /// </summary>
    public static class PhotoTourSpots
    {
        public const int Count = 150;
        public const float MinSpacing = 20f;

        public static List<PhotoSpot> All()
        {
            var list = new List<PhotoSpot>();
            var blocks = BrailaTownBlocks.Generate();
            foreach (var spot in BrailaTownLayout.Spots)
            {
                // Some plan spots (tavern, church) are the building itself: shoot from the nearest street instead of from inside its walls.
                var (x, z) = Inside(blocks, spot.X, spot.Z) ? NearestStreetPoint(spot.X, spot.Z) : StepOff(spot.X, spot.Z);
                TryAdd(list, spot.Name, x, z, blocks);
            }

            var hills = TownGreens.Generate(blocks).Hills;
            for (var i = 0; i < hills.Count; i++)
            {
                TryAdd(list, "Park hill " + (i + 1), hills[i].X, hills[i].Z, blocks);
            }

            foreach (var along in new[] { 0.5f, 0.2f, 0.8f })
            {
                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    var p = street.At(street.Length * along);
                    TryAdd(list, street.Name, p.X, p.Z, blocks);
                }
            }

            // Then every 10 m along every street, to fill the tour up to Count.
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                for (var d = 5f; d < street.Length; d += 10f)
                {
                    var p = street.At(d);
                    TryAdd(list, street.Name, p.X, p.Z, blocks);
                }
            }

            return list;
        }

        /// <summary>Road spots at least this far apart, for <see cref="Roads"/>.</summary>
        public const float RoadSpacing = 15f;

        /// <summary>
        /// The <c>-roadtour</c> spots, to check every road and path for overlaps: every crossing of two streets first, then every street end,
        /// then a point every 60 m along each street, at least <see cref="RoadSpacing"/> apart. No cap on the count.
        /// </summary>
        public static List<PhotoSpot> Roads()
        {
            var list = new List<PhotoSpot>();
            var blocks = BrailaTownBlocks.Generate();
            var streets = BrailaTownLayout.AllStreets;
            for (var i = 0; i < streets.Length; i++)
            {
                for (var j = i + 1; j < streets.Length; j++)
                {
                    for (var d = 0f; d <= streets[i].Length; d += 2f)
                    {
                        var p = streets[i].At(d);
                        if (streets[j].DistanceTo(p.X, p.Z) <= streets[j].Width * 0.5f)
                        {
                            TryAdd(list, streets[i].Name + " x " + streets[j].Name, p.X, p.Z, blocks, int.MaxValue, RoadSpacing);
                        }
                    }
                }
            }

            foreach (var street in streets)
            {
                var start = street.At(0f);
                var end = street.At(street.Length);
                TryAdd(list, street.Name + " start", start.X, start.Z, blocks, int.MaxValue, RoadSpacing);
                TryAdd(list, street.Name + " end", end.X, end.Z, blocks, int.MaxValue, RoadSpacing);
            }

            foreach (var street in streets)
            {
                for (var d = 30f; d < street.Length; d += 60f)
                {
                    var p = street.At(d);
                    TryAdd(list, $"{street.Name} {d:0} m", p.X, p.Z, blocks, int.MaxValue, RoadSpacing);
                }
            }

            return list;
        }

        // A drop-off customer or a townsperson stands on their plan spot, and the camera at the spot shot from inside them (tour 18, drop-off 3):
        // step 3 m towards the nearest street.
        static (float X, float Z) StepOff(float x, float z)
        {
            var (sx, sz) = NearestStreetPoint(x, z);
            var distance = (float)System.Math.Sqrt((sx - x) * (sx - x) + (sz - z) * (sz - z));
            if (distance < 0.01f)
            {
                return (x, z - 3f);
            }

            return (x + (sx - x) * 3f / distance, z + (sz - z) * 3f / distance);
        }

        static bool Inside(TownBlocks blocks, float x, float z)
        {
            foreach (var b in blocks.Buildings)
            {
                if (b.DistanceTo(x, z) < 1f)
                {
                    return true;
                }
            }

            return false;
        }

        static (float X, float Z) NearestStreetPoint(float x, float z)
        {
            var best = (x, z);
            var bestDistance = float.MaxValue;
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                var distance = street.DistanceTo(x, z);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = street.NearestPoint(x, z);
                }
            }

            return best;
        }

        static void TryAdd(List<PhotoSpot> list, string name, float x, float z, TownBlocks blocks, int count = Count, float spacing = MinSpacing)
        {
            if (list.Count >= count || !BrailaTownLayout.IsWalkable(x, z))
            {
                return;
            }

            foreach (var spot in list)
            {
                if ((spot.X - x) * (spot.X - x) + (spot.Z - z) * (spot.Z - z) < spacing * spacing)
                {
                    return;
                }
            }

            if (Inside(blocks, x, z))
            {
                return;
            }

            list.Add(new PhotoSpot(name, x, z));
        }
    }
}
