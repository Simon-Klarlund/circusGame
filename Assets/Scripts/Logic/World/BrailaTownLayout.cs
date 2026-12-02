using System;

namespace CircusGame.World
{
    /// <summary>What a street surface is made of, which sets how it looks.</summary>
    public enum StreetKind
    {
        Asphalt,
        Cobble,
        Dirt,

        /// <summary>The pedestrian boulevard: cobble with a painted colourful pavement on top.</summary>
        Boulevard,
    }

    /// <summary>One straight street or alley: a centre line from (X0, Z0) to (X1, Z1) and a width, all in world metres.</summary>
    public readonly struct StreetSegment
    {
        public StreetSegment(string name, float x0, float z0, float x1, float z1, float width, StreetKind kind)
        {
            Name = name;
            X0 = x0;
            Z0 = z0;
            X1 = x1;
            Z1 = z1;
            Width = width;
            Kind = kind;
        }

        public string Name { get; }
        public float X0 { get; }
        public float Z0 { get; }
        public float X1 { get; }
        public float Z1 { get; }
        public float Width { get; }
        public StreetKind Kind { get; }

        /// <summary>Distance from a point to the centre line (a straight segment).</summary>
        public float DistanceTo(float x, float z)
        {
            var dx = X1 - X0;
            var dz = Z1 - Z0;
            var lengthSquared = dx * dx + dz * dz;
            var t = lengthSquared <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((x - X0) * dx + (z - Z0) * dz) / lengthSquared));
            var px = X0 + t * dx - x;
            var pz = Z0 + t * dz - z;
            return (float)Math.Sqrt(px * px + pz * pz);
        }
    }

    /// <summary>A named place from <c>docs/braila-town.md</c>. <c>OnStreet</c> spots must stand on a street or square.</summary>
    public readonly struct TownSpot
    {
        public TownSpot(string name, float x, float z, bool onStreet)
        {
            Name = name;
            X = x;
            Z = z;
            OnStreet = onStreet;
        }

        public string Name { get; }
        public float X { get; }
        public float Z { get; }
        public bool OnStreet { get; }
    }

    /// <summary>
    /// The walkable town of Braila as data (CH-4a to CH-4h, #405): bounds, the Danube quay, streets, squares and the
    /// plan's spots. The ground is flat at y = 0 everywhere a player may walk, so every spot is walkable. Houses, the
    /// police beat and the phone map read the streets from here.
    /// </summary>
    public static class BrailaTownLayout
    {
        // The old 200 x 200 m town. The area round it is the Area* box below (open world, 2 x 2 km, land plus the water ring).
        public const float MinX = -30f;
        public const float MaxX = 170f;
        public const float MinZ = -30f;
        public const float MaxZ = 170f;

        /// <summary>The whole area, 2 x 2 km: the island (<see cref="BrailaWater.LandMinX"/>..), the water ring round it and the far bank. Walkable land is only the island.</summary>
        public const float AreaMinX = -1500f;
        public const float AreaMaxX = 500f;
        public const float AreaMinZ = -700f;
        public const float AreaMaxZ = 1300f;

        /// <summary>The arrival road runs north along this x, 14 m wide, from the south edge to the lot's south gate.</summary>
        public const float RoadInX = -20f;
        public const float RoadInHalfWidth = 7f;

        /// <summary>Where the ground ends at the Danube. Water lies beyond; an invisible wall keeps players on the quay.</summary>
        public const float QuayEdgeX = 168f;

        /// <summary>The lot's east gate, the town's only entrance on foot (CH-4h).</summary>
        public const float EastGateX = 30f;
        public const float EastGateZ = 14f;
        public const float EastGateHalfWidth = 4f;

        /// <summary>The back yard where the truck sleeps at night (CH-4h).</summary>
        public const float TruckNightX = 14f;
        public const float TruckNightZ = 24f;

        /// <summary>How far a street spot may stand from a street's centre line, beyond half its width.</summary>
        public const float StreetMargin = 3f;

        public static readonly StreetSegment[] Streets =
        {
            new StreetSegment("Strada Mare", 30f, 14f, 150f, 14f, 8f, StreetKind.Asphalt),
            new StreetSegment("Quay road", 150f, 14f, 150f, 130f, 8f, StreetKind.Cobble),
            new StreetSegment("Lane A", -30f, 44f, 45f, 44f, 5f, StreetKind.Dirt),
            new StreetSegment("Lane B", 45f, 14f, 45f, 112f, 5f, StreetKind.Dirt),
            new StreetSegment("Alley A1 (east)", 45f, 44f, 60f, 44f, 3f, StreetKind.Dirt),
            new StreetSegment("Alley A1 (north)", 60f, 44f, 60f, 86f, 3f, StreetKind.Dirt),
            new StreetSegment("Alley A2", 130f, 14f, 130f, 80f, 3f, StreetKind.Dirt),
            new StreetSegment("Bakery street", 45f, 104f, 80f, 104f, 5f, StreetKind.Cobble),
            new StreetSegment("South-east lane", 45f, -4f, 120f, -4f, 5f, StreetKind.Dirt),
            new StreetSegment("South-east lane link", 96f, -4f, 96f, 14f, 5f, StreetKind.Dirt),
        };

        /// <summary>
        /// The new suburb lanes west of the lot (the town's extra edge) and the dirt roads of the countryside. Kept apart from
        /// <see cref="Streets"/> so the old town's houses generate exactly as before.
        /// </summary>
        public static readonly StreetSegment[] OuterStreets =
        {
            new StreetSegment("West lane", -70f, -20f, -70f, 120f, 5f, StreetKind.Dirt),
            new StreetSegment("Lane A west", -70f, 44f, -30f, 44f, 5f, StreetKind.Dirt),
            new StreetSegment("Lane E", -70f, 100f, -30f, 100f, 5f, StreetKind.Dirt),
            new StreetSegment("Field road", -70f, 120f, -70f, 430f, 5f, StreetKind.Dirt),
            new StreetSegment("Ridge road", -70f, 430f, 30f, 430f, 5f, StreetKind.Dirt),
            new StreetSegment("West track", -380f, 44f, -70f, 44f, 5f, StreetKind.Dirt),
            new StreetSegment("Mill road", -380f, -250f, -380f, 44f, 5f, StreetKind.Dirt),
            new StreetSegment("Bridle road west", -380f, -250f, -28f, -250f, 5f, StreetKind.Dirt),
            new StreetSegment("Bridle road east", -12f, -250f, 150f, -250f, 5f, StreetKind.Dirt),
            new StreetSegment("Danube track south", 150f, -250f, 150f, -34f, 5f, StreetKind.Dirt),
        };

        /// <summary>
        /// The old centre's extension north of the market (2 km world): a pedestrian boulevard, a west street and five cross streets,
        /// laid out as a grid of neoclassical blocks (x 30..150, z 145..520).
        /// </summary>
        public static readonly StreetSegment[] CentreStreets =
        {
            new StreetSegment("Boulevard", 100f, 145f, 100f, 520f, 20f, StreetKind.Boulevard),
            new StreetSegment("Centre west street", 30f, 170f, 30f, 520f, 7f, StreetKind.Asphalt),
            new StreetSegment("Centre cross 1", 30f, 190f, 150f, 190f, 7f, StreetKind.Asphalt),
            new StreetSegment("Centre cross 2", 30f, 270f, 150f, 270f, 7f, StreetKind.Asphalt),
            new StreetSegment("Centre cross 3", 30f, 350f, 150f, 350f, 7f, StreetKind.Asphalt),
            new StreetSegment("Centre cross 4", 30f, 430f, 150f, 430f, 7f, StreetKind.Asphalt),
            new StreetSegment("Centre cross 5", 30f, 510f, 150f, 510f, 7f, StreetKind.Asphalt),
        };

        /// <summary>The Danube promenade (the quay road carried north along the river) and the port streets behind it.</summary>
        public static readonly StreetSegment[] PortStreets =
        {
            new StreetSegment("Quay road north", 150f, 130f, 150f, 900f, 8f, StreetKind.Cobble),
            new StreetSegment("Port cross A", 96f, 780f, 150f, 780f, 6f, StreetKind.Cobble),
            new StreetSegment("Port cross B", 96f, 860f, 150f, 860f, 6f, StreetKind.Cobble),
            new StreetSegment("Port back road", 96f, 640f, 96f, 900f, 6f, StreetKind.Asphalt),
        };

        /// <summary>The far suburb north-west of the town: three lanes with plots, and the link road down to the west track.</summary>
        public static readonly StreetSegment[] FarSuburbStreets =
        {
            new StreetSegment("Far lane A", -340f, 230f, -160f, 230f, 5f, StreetKind.Dirt),
            new StreetSegment("Far lane B", -340f, 300f, -160f, 300f, 5f, StreetKind.Dirt),
            new StreetSegment("Far lane C", -250f, 230f, -250f, 300f, 5f, StreetKind.Dirt),
        };

        /// <summary>More dirt roads of the wider countryside, beside which the new farms stand.</summary>
        public static readonly StreetSegment[] CountryRoads =
        {
            new StreetSegment("Suburb link", -160f, 44f, -160f, 300f, 5f, StreetKind.Dirt),
            new StreetSegment("Far west track", -1000f, 44f, -380f, 44f, 5f, StreetKind.Dirt),
            new StreetSegment("West bridle road", -1000f, -250f, -380f, -250f, 5f, StreetKind.Dirt),
            new StreetSegment("Salt lake road", -1000f, -250f, -1000f, 800f, 5f, StreetKind.Dirt),
            new StreetSegment("North ring road", -1000f, 800f, 96f, 800f, 5f, StreetKind.Dirt),
            new StreetSegment("Field road north", -70f, 430f, -70f, 800f, 5f, StreetKind.Dirt),
            new StreetSegment("North track", -500f, 800f, -500f, 1050f, 5f, StreetKind.Dirt),
        };

        /// <summary>Every street and road: the town's, the suburb lanes and countryside roads, the new centre, the port and the far suburb.</summary>
        public static readonly StreetSegment[] AllStreets = Combine(Combine(Combine(Combine(Combine(Streets, OuterStreets), CentreStreets), PortStreets), FarSuburbStreets), CountryRoads);

        static StreetSegment[] Combine(StreetSegment[] a, StreetSegment[] b)
        {
            var all = new StreetSegment[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        /// <summary>Open squares as (minX, minZ, maxX, maxZ): the market square and the church square.</summary>
        public static readonly float[][] Squares =
        {
            new[] { 80f, 90f, 120f, 130f },
            new[] { 30f, 112f, 62f, 148f },
        };

        /// <summary>The plan's coordinate table: lot spots (unchanged by #405) and the town's final spots.</summary>
        public static readonly TownSpot[] Spots =
        {
            new TownSpot("Ring centre", 0f, 12f, false),
            new TownSpot("Ticket booth", -0.6f, -5f, false),
            new TownSpot("Prep room centre", -11.5f, 12f, false),
            new TownSpot("Back room centre", 0f, 24.75f, false),
            new TownSpot("Caravan parked", -14f, 25f, false),
            new TownSpot("Truck on arrival", -12f, -4f, false),
            new TownSpot("Parking field", -21f, 5f, false),
            new TownSpot("Stefan entrance", -26f, -22f, false),
            new TownSpot("Truck night parking", TruckNightX, TruckNightZ, false),
            new TownSpot("East gate", EastGateX, EastGateZ, true),
            new TownSpot("Kiosk", 50f, 8f, false),
            new TownSpot("Tavern", 110f, -10f, false),
            new TownSpot("Police station door", 90f, 18f, true),
            new TownSpot("Drop-off 1", 59f, 103f, true),
            new TownSpot("Drop-off 2", 46f, 120f, true),
            new TownSpot("Drop-off 3", 150f, 90f, true),
            new TownSpot("Vasile", 166f, 52f, false),
            new TownSpot("Rodica", 66f, 108f, true),
            new TownSpot("Petru", 108f, 98f, true),
            new TownSpot("Fortune teller", 58f, 88f, true),
            new TownSpot("Clock tower", 100f, 128f, false),
            new TownSpot("Church", 46f, 138f, false),
            new TownSpot("Church square", 53f, 125f, true),
        };

        /// <summary>True on the island: the walkable ground, bounded by the water ring (<see cref="BrailaWater"/>).</summary>
        public static bool IsWalkable(float x, float z) => BrailaWater.IsLand(x, z);

        /// <summary>
        /// Direction (unit, in x/z) from a point towards the nearest street centre line, if one is within <paramref name="maxDistance"/>.
        /// A poster board that faces this way reads from the street. False when no street is near (boards on the lot).
        /// </summary>
        public static bool TryFaceNearestStreet(float x, float z, float maxDistance, out float dirX, out float dirZ)
        {
            dirX = 0f;
            dirZ = 0f;
            var best = maxDistance;
            var found = false;
            foreach (var street in AllStreets)
            {
                var d = street.DistanceTo(x, z);
                if (d <= 0f || d > best)
                {
                    continue;
                }

                var dx = street.X1 - street.X0;
                var dz = street.Z1 - street.Z0;
                var lengthSquared = dx * dx + dz * dz;
                var t = lengthSquared <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((x - street.X0) * dx + (z - street.Z0) * dz) / lengthSquared));
                dirX = (street.X0 + t * dx - x) / d;
                dirZ = (street.Z0 + t * dz - z) / d;
                best = d;
                found = true;
            }

            return found;
        }

        /// <summary>True when the point is on a street (within its half width plus <see cref="StreetMargin"/>) or in a square.</summary>
        public static bool IsOnStreet(float x, float z)
        {
            foreach (var street in AllStreets)
            {
                if (street.DistanceTo(x, z) <= street.Width * 0.5f + StreetMargin)
                {
                    return true;
                }
            }

            foreach (var square in Squares)
            {
                if (x >= square[0] && x <= square[2] && z >= square[1] && z <= square[3])
                {
                    return true;
                }
            }

            return false;
        }
    }
}
