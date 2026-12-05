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

    /// <summary>
    /// One street or alley: a straight centre line from (X0, Z0) to (X1, Z1), or an arc (see <see cref="Arc"/>) round a centre, with a width,
    /// all in world metres. For an arc (X0, Z0) and (X1, Z1) are its two ends, so code that only looks at the ends keeps working.
    /// </summary>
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
            IsArc = false;
            CentreX = 0f;
            CentreZ = 0f;
            Radius = 0f;
            StartDeg = 0f;
            EndDeg = 0f;
        }

        StreetSegment(string name, float cx, float cz, float radius, float startDeg, float endDeg, float width, StreetKind kind)
        {
            Name = name;
            CentreX = cx;
            CentreZ = cz;
            Radius = radius;
            StartDeg = startDeg;
            EndDeg = endDeg;
            Width = width;
            Kind = kind;
            IsArc = true;
            X0 = (float)(cx + radius * Math.Cos(startDeg * Math.PI / 180.0));
            Z0 = (float)(cz + radius * Math.Sin(startDeg * Math.PI / 180.0));
            X1 = (float)(cx + radius * Math.Cos(endDeg * Math.PI / 180.0));
            Z1 = (float)(cz + radius * Math.Sin(endDeg * Math.PI / 180.0));
        }

        /// <summary>
        /// A curved street: the centre line is the part of the circle (centre, radius) from <paramref name="startDeg"/> to
        /// <paramref name="endDeg"/> (end greater than start). Angles run from +x towards +z: point = centre + radius * (cos, sin).
        /// </summary>
        public static StreetSegment Arc(string name, float cx, float cz, float radius, float startDeg, float endDeg, float width, StreetKind kind) =>
            new StreetSegment(name, cx, cz, radius, startDeg, endDeg, width, kind);

        public string Name { get; }
        public float X0 { get; }
        public float Z0 { get; }
        public float X1 { get; }
        public float Z1 { get; }
        public float Width { get; }
        public StreetKind Kind { get; }
        public bool IsArc { get; }
        public float CentreX { get; }
        public float CentreZ { get; }
        public float Radius { get; }
        public float StartDeg { get; }
        public float EndDeg { get; }

        /// <summary>True for a straight street that runs exactly along x or z (the old grid).</summary>
        public bool IsAxisAligned => !IsArc && (X0 == X1 || Z0 == Z1);

        /// <summary>Length of the centre line.</summary>
        public float Length => IsArc
            ? (float)(Radius * (EndDeg - StartDeg) * Math.PI / 180.0)
            : (float)Math.Sqrt((X1 - X0) * (X1 - X0) + (Z1 - Z0) * (Z1 - Z0));

        /// <summary>The centre-line point <paramref name="distance"/> metres along the street (clamped) and the unit direction of travel there.</summary>
        public (float X, float Z, float TangentX, float TangentZ) At(float distance)
        {
            var length = Length;
            var d = Math.Max(0f, Math.Min(length, distance));
            if (IsArc)
            {
                var a = (StartDeg * Math.PI / 180.0) + d / Radius;
                return ((float)(CentreX + Radius * Math.Cos(a)), (float)(CentreZ + Radius * Math.Sin(a)), (float)-Math.Sin(a), (float)Math.Cos(a));
            }

            var t = length <= 0f ? 0f : d / length;
            return (X0 + (X1 - X0) * t, Z0 + (Z1 - Z0) * t, length <= 0f ? 0f : (X1 - X0) / length, length <= 0f ? 0f : (Z1 - Z0) / length);
        }

        /// <summary>The point on the centre line that is nearest to (x, z).</summary>
        public (float X, float Z) NearestPoint(float x, float z)
        {
            if (!IsArc)
            {
                var dx = X1 - X0;
                var dz = Z1 - Z0;
                var lengthSquared = dx * dx + dz * dz;
                var t = lengthSquared <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((x - X0) * dx + (z - Z0) * dz) / lengthSquared));
                return (X0 + t * dx, Z0 + t * dz);
            }

            var px = x - CentreX;
            var pz = z - CentreZ;
            if (px * px + pz * pz > 1e-8f)
            {
                var angle = Math.Atan2(pz, px) * 180.0 / Math.PI;
                var delta = ((angle - StartDeg) % 360.0 + 360.0) % 360.0;
                if (delta <= EndDeg - StartDeg)
                {
                    var length = Math.Sqrt(px * px + pz * pz);
                    return ((float)(CentreX + px / length * Radius), (float)(CentreZ + pz / length * Radius));
                }
            }

            var toStart = (X0 - x) * (X0 - x) + (Z0 - z) * (Z0 - z);
            var toEnd = (X1 - x) * (X1 - x) + (Z1 - z) * (Z1 - z);
            return toStart <= toEnd ? (X0, Z0) : (X1, Z1);
        }

        /// <summary>Distance from a point to the centre line (a straight segment or an arc).</summary>
        public float DistanceTo(float x, float z)
        {
            var (nx, nz) = NearestPoint(x, z);
            var px = nx - x;
            var pz = nz - z;
            return (float)Math.Sqrt(px * px + pz * pz);
        }

        /// <summary>The ground the street covers as a box: the centre line's extent plus half the width.</summary>
        public TownRect Bounds
        {
            get
            {
                var half = Width * 0.5f;
                var minX = Math.Min(X0, X1);
                var maxX = Math.Max(X0, X1);
                var minZ = Math.Min(Z0, Z1);
                var maxZ = Math.Max(Z0, Z1);
                if (IsArc)
                {
                    for (var a = StartDeg; a <= EndDeg; a += 2f)
                    {
                        var x = (float)(CentreX + Radius * Math.Cos(a * Math.PI / 180.0));
                        var z = (float)(CentreZ + Radius * Math.Sin(a * Math.PI / 180.0));
                        minX = Math.Min(minX, x);
                        maxX = Math.Max(maxX, x);
                        minZ = Math.Min(minZ, z);
                        maxZ = Math.Max(maxZ, z);
                    }
                }

                return new TownRect(minX - half, minZ - half, maxX + half, maxZ + half);
            }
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
        // The old 200 x 200 m town, reaching south over the old port's fan by the river (#496). The area round it is the Area* box below.
        public const float MinX = -30f;
        public const float MaxX = 170f;
        public const float MinZ = -260f;
        public const float MaxZ = 170f;

        /// <summary>The whole area, 2 x 2 km: the island (<see cref="BrailaWater.LandMinX"/>..), the water ring round it and the far bank. Walkable land is only the island.</summary>
        public const float AreaMinX = -1500f;
        public const float AreaMaxX = 500f;
        public const float AreaMinZ = -700f;
        public const float AreaMaxZ = 1300f;

        /// <summary>The circus lane runs north along this x to the lot's south gate (the end of the drive in, #496), and the causeway is centred on it.</summary>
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
            new StreetSegment("South-east lane", 45f, -4f, 150f, -4f, 5f, StreetKind.Dirt), // runs on to the quay road, no dead end
            new StreetSegment("South-east lane link", 96f, -4f, 96f, 14f, 5f, StreetKind.Dirt),
        };

        /// <summary>
        /// The new suburb lanes west of the lot (the town's extra edge) and the dirt roads of the countryside. Kept apart from
        /// <see cref="Streets"/> so the old town's houses generate exactly as before.
        /// </summary>
        public static readonly StreetSegment[] OuterStreets =
        {
            new StreetSegment("West lane", -70f, -100f, -70f, 120f, 5f, StreetKind.Dirt), // down to south lane A, so the west suburb joins the south one
            new StreetSegment("Lane A west", -70f, 44f, -30f, 44f, 5f, StreetKind.Dirt),
            new StreetSegment("Lane E", -70f, 100f, 45f, 100f, 5f, StreetKind.Dirt), // on to Lane B
            new StreetSegment("Lane F", -70f, 140f, 14f, 140f, 5f, StreetKind.Dirt), // stops short of the church square's west row
            new StreetSegment("Field road", -70f, 120f, -70f, 175f, 5f, StreetKind.Dirt),
            new StreetSegment("Ridge road", -70f, 175f, 96f, 175f, 5f, StreetKind.Dirt),
            new StreetSegment("West track", FarmRoadX, 44f, -70f, 44f, 5f, StreetKind.Dirt),
            // The quay road south past the fan (#496); no plots along it, the fan's rings end on it.
            new StreetSegment("Quay road south", 150f, FarmRoadZ, 150f, 14f, 8f, StreetKind.Cobble), // down to the south farm road, so the fan's rings and the farms join
        };

        /// <summary>
        /// The centre of the old centre's fan (#461): a point on the Danube quay road. The semicircular boulevards run round it on the land side
        /// (angles 90 to 270 degrees, measured from +x towards +z), and the radial streets fan out from it to the west.
        /// </summary>
        public const float FanX = 150f;
        public const float FanZ = -150f;

        /// <summary>Radii of the three semicircular boulevards (the old port's rings): the town's centre, south-east of the lot, clear of a lot of 120 x 120 m (#496).</summary>
        public static readonly float[] RingRadii = { 40f, 74f, 108f };

        /// <summary>Widths of the rings: a cobbled promenade round the old port, then two asphalt boulevards.</summary>
        public static readonly float[] RingWidths = { 10f, 8f, 8f };

        /// <summary>The rings run from the quay road in the north (90 degrees) round the west to the quay road in the south (270 degrees).</summary>
        public const float RingStartDeg = 90f;
        public const float RingEndDeg = 270f;

        /// <summary>Directions of the five radial streets in degrees; 180 is due west, the tree-lined Boulevard.</summary>
        public static readonly float[] RadialAngles = { 120f, 150f, 180f, 210f, 240f };

        /// <summary>The radials run between the first and the last ring.</summary>
        public const float RadialWidth = 7f;
        public const float BoulevardWidth = 20f;

        /// <summary>The old port's square: everything inside the first ring's inner edge is open cobble (a half disc against the quay).</summary>
        public const float PortSquareRadius = 35f;

        /// <summary>
        /// The old port's square as a thick arc (centre line radius 17.5, 35 m wide) for the ground mesh and the map. It is not in <see cref="AllStreets"/>:
        /// its round ends would reach over the quay road into the river, so <see cref="IsInPortSquare"/> is the test, and it stops at the quay road.
        /// </summary>
        public static readonly StreetSegment PortSquare = StreetSegment.Arc("Port square", FanX, FanZ, PortSquareRadius * 0.5f, RingStartDeg, RingEndDeg, PortSquareRadius, StreetKind.Cobble);

        /// <summary>True on the old port's square (west of the quay road) or within <paramref name="margin"/> of it.</summary>
        public static bool IsInPortSquare(float x, float z, float margin) =>
            x <= FanX + 0.01f && (x - FanX) * (x - FanX) + (z - FanZ) * (z - FanZ) <= (PortSquareRadius + margin) * (PortSquareRadius + margin);

        /// <summary>
        /// The old centre's extension north of the market (2 km world, #461): four semicircular boulevards round the old port's square on the quay
        /// (<see cref="RingRadii"/>) and seven radial streets fanning out west, one of them the 20 m pedestrian Boulevard along z = 340 (x 0..110).
        /// Real Braila is laid out like this round its old port. Blocks of neoclassical fronts fill the wedges.
        /// </summary>
        public static readonly StreetSegment[] CentreStreets = BuildCentre();

        static StreetSegment[] BuildCentre()
        {
            var list = new System.Collections.Generic.List<StreetSegment>();
            for (var i = 0; i < RingRadii.Length; i++)
            {
                // End each ring at the quay road's west kerb (half of its 8 m), not on its centre line: the asphalt ran 4 m over the cobbles (road tour 1).
                var trim = (float)(Math.Asin(4f / RingRadii[i]) * 180.0 / Math.PI);
                list.Add(StreetSegment.Arc($"Ring {i + 1}", FanX, FanZ, RingRadii[i], RingStartDeg + trim, RingEndDeg - trim, RingWidths[i], i == 0 ? StreetKind.Cobble : StreetKind.Asphalt));
            }

            var inner = RingRadii[0];
            var outer = RingRadii[RingRadii.Length - 1];
            foreach (var angle in RadialAngles)
            {
                if (angle == 180f)
                {
                    // Written out so it is exactly axis-aligned (the paving, trees and lamps follow it).
                    list.Add(new StreetSegment("Boulevard", FanX - inner, FanZ, FanX - outer, FanZ, BoulevardWidth, StreetKind.Boulevard));
                    continue;
                }

                var c = Math.Cos(angle * Math.PI / 180.0);
                var s = Math.Sin(angle * Math.PI / 180.0);
                // Starts at ring 1's outer kerb: drawn above it, a radial from ring 1's centre line paved half its cobbles (road tour 1, ring 1 x radial 150).
                var start = inner + RingWidths[0] * 0.5f;
                list.Add(new StreetSegment($"Radial {angle:0}", (float)(FanX + start * c), (float)(FanZ + start * s), (float)(FanX + outer * c), (float)(FanZ + outer * s),
                    RadialWidth, StreetKind.Asphalt));
            }

            return list.ToArray();
        }

        /// <summary>Where each ring crosses each radial street (the corners that get a turret building).</summary>
        public static readonly (float X, float Z)[] FanJunctions = BuildJunctions();

        static (float X, float Z)[] BuildJunctions()
        {
            var list = new System.Collections.Generic.List<(float X, float Z)>();
            foreach (var radius in RingRadii)
            {
                foreach (var angle in RadialAngles)
                {
                    list.Add(((float)(FanX + radius * Math.Cos(angle * Math.PI / 180.0)), (float)(FanZ + radius * Math.Sin(angle * Math.PI / 180.0))));
                }
            }

            return list.ToArray();
        }

        /// <summary>True when (x, z) is within <paramref name="distance"/> of a ring and radial crossing.</summary>
        public static bool IsNearFanJunction(float x, float z, float distance)
        {
            foreach (var (jx, jz) in FanJunctions)
            {
                if ((jx - x) * (jx - x) + (jz - z) * (jz - z) <= distance * distance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The Danube promenade (the quay road carried north along the river) and the port streets behind it, just north of the old town (#496).</summary>
        public static readonly StreetSegment[] PortStreets =
        {
            new StreetSegment("Quay road north", 150f, 130f, 150f, 360f, 8f, StreetKind.Cobble),
            new StreetSegment("Port cross A", 96f, 320f, 150f, 320f, 6f, StreetKind.Cobble),
            new StreetSegment("Port cross B", 96f, 350f, 150f, 350f, 6f, StreetKind.Cobble),
            new StreetSegment("Port back road", 96f, 175f, 96f, 360f, 6f, StreetKind.Asphalt),
            new StreetSegment("Port end", 96f, 360f, 150f, 360f, 6f, StreetKind.Cobble), // closes the port's grid at its north end
        };

        /// <summary>
        /// The south suburb, west of the fan and south of the lot (#496): the circus road (the drive in, west from the boulevard), two lanes beside
        /// it and two cross lanes, the circus lane up to the lot's gate among them.
        /// </summary>
        public static readonly StreetSegment[] FarSuburbStreets =
        {
            new StreetSegment("Circus road", FanX - RingRadii[2], FanZ, -150f, FanZ, 8f, StreetKind.Asphalt),
            new StreetSegment("Circus lane", RoadInX, FanZ, RoadInX, LotSouthZ - 1.5f, 8f, StreetKind.Asphalt), // almost to the lot (the lot's boards must not see it within 15 m); BrailaTown's gate-lane slab was road nothing else knew about, so a flower bed stood on it
            new StreetSegment("South lane A", -150f, -100f, 58f, -100f, 5f, StreetKind.Dirt),
            new StreetSegment("South lane B", -150f, -200f, 58f, -200f, 5f, StreetKind.Dirt),
            new StreetSegment("Suburb cross west", -150f, -230f, -150f, 44f, 5f, StreetKind.Dirt), // up to the west track
            new StreetSegment("Suburb cross east", -85f, -200f, -85f, -100f, 5f, StreetKind.Dirt),
        };

        /// <summary>The farm roads round the edge of town, beside which the farms stand (#496: moved in from the countryside).</summary>
        public static readonly StreetSegment[] CountryRoads =
        {
            new StreetSegment("West farm road", FarmRoadX, FarmRoadZ, FarmRoadX, 60f, 5f, StreetKind.Dirt),
            new StreetSegment("South farm road", FarmRoadX, FarmRoadZ, FanX, FarmRoadZ, 5f, StreetKind.Dirt),
            new StreetSegment("Farm link south", -150f, -230f, -150f, FarmRoadZ, 5f, StreetKind.Dirt),
        };

        /// <summary>The farm roads: along x = FarmRoadX west of the town and along z = FarmRoadZ south of it.</summary>
        public const float FarmRoadX = -220f;
        public const float FarmRoadZ = -290f;

        /// <summary>Where the circus lane meets the lot's south fence (<c>GreyboxLevel.SouthFenceZ</c>).</summary>
        public const float LotSouthZ = -30f;

        /// <summary>
        /// The drive in (#496): the truck starts on the old port's square facing west, drives the boulevard and the circus road west, then north
        /// up the circus lane to the lot's south gate. Corner points in order.
        /// </summary>
        public static readonly (float X, float Z)[] ArrivalRoute = { (FanX - 20f, FanZ), (RoadInX, FanZ), (RoadInX, LotSouthZ) };

        /// <summary>
        /// How far along <see cref="ArrivalRoute"/> a point is, measured on the leg it is nearest to. False when it is more than
        /// <paramref name="maxSide"/> from the route.
        /// </summary>
        public static bool TryMeasureArrival(float x, float z, float maxSide, out float meters)
        {
            meters = 0f;
            var best = maxSide;
            var found = false;
            var before = 0f;
            for (var i = 0; i + 1 < ArrivalRoute.Length; i++)
            {
                var (ax, az) = ArrivalRoute[i];
                var (bx, bz) = ArrivalRoute[i + 1];
                var length = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                var raw = ((x - ax) * (bx - ax) + (z - az) * (bz - az)) / length;
                if (i > 0 && raw < 0f)
                {
                    // Not past the corner yet: overshooting the turn must not count as progress up the next leg (#509).
                    before += length;
                    continue;
                }

                var t = Math.Max(0f, Math.Min(length, raw));
                var px = ax + (bx - ax) * t / length;
                var pz = az + (bz - az) * t / length;
                var side = (float)Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz));
                if (side <= best)
                {
                    best = side;
                    meters = before + t;
                    found = true;
                }

                before += length;
            }

            return found;
        }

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
            new TownSpot("Port square", FanX - 20f, FanZ, false),
            new TownSpot("Tavern", 110f, -10f, false),
            new TownSpot("Police station door", 90f, 18f, true),
            new TownSpot("Drop-off 1", 59f, 103f, true),
            new TownSpot("Drop-off 2", 46f, 120f, true),
            new TownSpot("Drop-off 3", 150f, 90f, true),
            new TownSpot("Vasile", 164f, FanZ - 12f, false),
            new TownSpot("Rodica", 66f, 108f, true),
            new TownSpot("Petru", 126f, FanZ + 18f, false),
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

                var (nx, nz) = street.NearestPoint(x, z);
                dirX = (nx - x) / d;
                dirZ = (nz - z) / d;
                best = d;
                found = true;
            }

            return found;
        }

        /// <summary>True when the point is on a street (within its half width plus <see cref="StreetMargin"/>) or in a square.</summary>
        /// <summary>
        /// How far a grid street's end at (<paramref name="x"/>, <paramref name="z"/>) runs on past its end point: to the far kerb of the street
        /// it joins (that street's half width), so corners have no notch and the end never pokes out beyond it. 0 for an open end.
        /// </summary>
        public static float EndCap(StreetSegment street, float x, float z)
        {
            var cap = 0f;
            foreach (var other in AllStreets)
            {
                if (other.Name != street.Name && other.DistanceTo(x, z) <= other.Width * 0.5f + 0.5f)
                {
                    cap = Math.Max(cap, other.Width * 0.5f - other.DistanceTo(x, z));
                }
            }

            return cap;
        }

        public static bool IsOnStreet(float x, float z)
        {
            if (IsInPortSquare(x, z, StreetMargin))
            {
                return true;
            }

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
