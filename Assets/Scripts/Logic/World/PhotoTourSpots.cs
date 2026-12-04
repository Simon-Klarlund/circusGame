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
        public const int Count = 50;
        public const float MinSpacing = 25f;

        public static List<PhotoSpot> All()
        {
            var list = new List<PhotoSpot>();
            foreach (var spot in BrailaTownLayout.Spots)
            {
                TryAdd(list, spot.Name, spot.X, spot.Z);
            }

            var blocks = BrailaTownBlocks.Generate();
            var hills = TownGreens.Generate(blocks).Hills;
            for (var i = 0; i < hills.Count; i++)
            {
                TryAdd(list, "Park hill " + (i + 1), hills[i].X, hills[i].Z);
            }

            foreach (var along in new[] { 0.5f, 0.2f, 0.8f })
            {
                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    var p = street.At(street.Length * along);
                    TryAdd(list, street.Name, p.X, p.Z, blocks);
                }
            }

            return list;
        }

        static void TryAdd(List<PhotoSpot> list, string name, float x, float z, TownBlocks blocks = null)
        {
            if (list.Count >= Count || !BrailaTownLayout.IsWalkable(x, z))
            {
                return;
            }

            foreach (var spot in list)
            {
                if ((spot.X - x) * (spot.X - x) + (spot.Z - z) * (spot.Z - z) < MinSpacing * MinSpacing)
                {
                    return;
                }
            }

            if (blocks != null)
            {
                foreach (var b in blocks.Buildings)
                {
                    if (b.DistanceTo(x, z) < 1f)
                    {
                        return;
                    }
                }
            }

            list.Add(new PhotoSpot(name, x, z));
        }
    }
}
