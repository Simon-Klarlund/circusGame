using System;
using System.Collections.Generic;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>One stone on a dirt path: where it lies, its size in metres and its turn in degrees.</summary>
    public readonly struct PathStone
    {
        public PathStone(float x, float z, float size, float yaw)
        {
            X = x;
            Z = z;
            Size = size;
            Yaw = yaw;
        }

        public float X { get; }
        public float Z { get; }
        public float Size { get; }
        public float Yaw { get; }
    }

    /// <summary>
    /// Stones on the dirt lanes, so the paths read as worn tracks and not as flat brown strips: small pebbles across the lane and
    /// bigger stones along its edges. Never on a paved street, square or the water. Engine-free and seeded, so every machine agrees.
    /// </summary>
    public static class PathStones
    {
        public const float Step = 1.5f;
        public const float PebbleMin = 0.12f, PebbleMax = 0.28f;
        public const float BigMin = 0.4f, BigMax = 0.75f;

        /// <summary>The stones of one dirt street (none for a paved one).</summary>
        public static List<PathStone> Along(StreetSegment street)
        {
            var list = new List<PathStone>();
            if (street.Kind != StreetKind.Dirt)
            {
                return list;
            }

            var random = new Random(Seed(street.Name));
            var half = street.Width * 0.5f;
            for (var d = 0.5f; d < street.Length; d += Step)
            {
                var p = street.At(d);
                // Normal to the lane, to step across it.
                float nx = -p.TangentZ, nz = p.TangentX;
                var roll = random.NextDouble();
                // Two to three pebbles a step: one sparse pebble every few metres read as litter, not as a stony track (road tour 2, west lane).
                for (var k = roll < 0.5 ? 3 : 2; k > 0; k--)
                {
                    var offset = ((float)random.NextDouble() * 2f - 1f) * (half - 0.2f);
                    TryAdd(list, p.X + nx * offset, p.Z + nz * offset, Lerp(PebbleMin, PebbleMax, random), random);
                }

                if (roll > 0.6)
                {
                    var side = random.Next(2) == 0 ? -1f : 1f;
                    var offset = side * (half - 0.1f + (float)random.NextDouble() * 0.35f);
                    TryAdd(list, p.X + nx * offset, p.Z + nz * offset, Lerp(BigMin, BigMax, random), random);
                }
            }

            return list;
        }

        /// <summary>True on any paved street, square or the old port's square, or off the land: no stone there.</summary>
        public static bool IsPavedOrWater(float x, float z)
        {
            if (!BrailaTownLayout.IsWalkable(x, z) || BrailaTownLayout.IsInPortSquare(x, z, 0.3f))
            {
                return true;
            }

            foreach (var square in BrailaTownLayout.Squares)
            {
                if (x > square[0] - 0.3f && x < square[2] + 0.3f && z > square[1] - 0.3f && z < square[3] + 0.3f)
                {
                    return true;
                }
            }

            foreach (var other in BrailaTownLayout.AllStreets)
            {
                if (other.Kind != StreetKind.Dirt && other.DistanceTo(x, z) < other.Width * 0.5f + 0.4f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A rough faceted stone, radius 1 and height 1, base at y = 0 (about 30 triangles).</summary>
        public static MeshData Rock()
        {
            var m = new MeshData();
            var random = new Random(7);
            const int sides = 7;
            var low = new Pt[sides];
            var mid = new Pt[sides];
            for (var i = 0; i < sides; i++)
            {
                var a = Math.PI * 2 * i / sides;
                var r = 0.85f + (float)random.NextDouble() * 0.15f;
                low[i] = new Pt((float)Math.Cos(a) * r, 0f, (float)Math.Sin(a) * r);
                var b = a + Math.PI / sides;
                var q = 0.6f + (float)random.NextDouble() * 0.2f;
                mid[i] = new Pt((float)Math.Cos(b) * q, 0.55f + (float)random.NextDouble() * 0.15f, (float)Math.Sin(b) * q);
            }

            var top = new Pt(0.1f, 1f, -0.05f);
            var centre = new Pt(0f, 0.4f, 0f);
            for (var i = 0; i < sides; i++)
            {
                var j = (i + 1) % sides;
                var shade = 0.7f + 0.25f * (float)random.NextDouble();
                SolidShapes.Face(m, centre, true, shade, low[i], low[j], mid[i]);
                SolidShapes.Face(m, centre, true, shade * 0.9f, low[j], mid[j], mid[i]);
                SolidShapes.Face(m, centre, true, shade * 1.1f, mid[i], mid[j], top);
            }

            return m;
        }

        static void TryAdd(List<PathStone> list, float x, float z, float size, Random random)
        {
            if (!IsPavedOrWater(x, z))
            {
                list.Add(new PathStone(x, z, size, (float)random.NextDouble() * 360f));
            }
        }

        // string.GetHashCode differs between runtimes and runs; FNV-1a doesn't.
        static int Seed(string name)
        {
            var h = 2166136261u;
            foreach (var c in name)
            {
                h = (h ^ c) * 16777619u;
            }

            return (int)(h & 0x7fffffff);
        }

        static float Lerp(float a, float b, Random random) => a + (b - a) * (float)random.NextDouble();
    }
}
