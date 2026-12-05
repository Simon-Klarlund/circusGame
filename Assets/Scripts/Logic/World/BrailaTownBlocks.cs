using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    public enum TownDistrict
    {
        Suburb,
        OldTown,
        Port,

        /// <summary>The neoclassical old centre north of the market (#442).</summary>
        Centre,
    }

    public enum BuildingKind
    {
        House,
        Row,
        Warehouse,
        Shed,
        Kiosk,
        Tavern,
        Bakery,
        Church,
        Tower,
        ClockTower,
        Pier,

        /// <summary>A 3 to 4 storey neoclassical block of the old centre: arcade, cornice, hipped grey metal roof (#442).</summary>
        Neoclassical,

        /// <summary>A big multi-storey brick mill or grain elevator with a rusty roof (#442).</summary>
        Mill,

        /// <summary>The mill's tall brick chimney (#442).</summary>
        MillChimney,

        /// <summary>A round concrete grain silo (#442).</summary>
        Silo,
    }

    public enum RoofKind
    {
        Flat,
        Pitched,
    }

    public enum WallKind
    {
        Fence,
        Wall,
    }

    /// <summary>An axis-aligned rectangle on the ground, in world metres.</summary>
    public readonly struct TownRect
    {
        public TownRect(float minX, float minZ, float maxX, float maxZ)
        {
            MinX = minX;
            MinZ = minZ;
            MaxX = maxX;
            MaxZ = maxZ;
        }

        public float MinX { get; }
        public float MinZ { get; }
        public float MaxX { get; }
        public float MaxZ { get; }

        public TownRect Inflated(float margin) => new TownRect(MinX - margin, MinZ - margin, MaxX + margin, MaxZ + margin);

        /// <summary>True when the two rectangles share area (touching edges do not count).</summary>
        public bool Overlaps(TownRect other) => MinX < other.MaxX && MaxX > other.MinX && MinZ < other.MaxZ && MaxZ > other.MinZ;

        public bool Contains(float x, float z) => x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;
    }

    /// <summary>
    /// One solid building: a box body (the collider) with a roof, centred at (X, Z). Local +Z is the front and faces the
    /// street. <see cref="Yaw"/> is 0, 90, 180 or 270 degrees along the old grid, and any angle for plots along the curved streets
    /// of the old centre (#461); <see cref="Rect"/> is then the box round the turned footprint, and <see cref="Overlaps"/> and
    /// <see cref="DistanceTo"/> are exact.
    /// </summary>
    public readonly struct TownBuilding
    {
        public TownBuilding(BuildingKind kind, float x, float z, float width, float depth, float height, RoofKind roof, float yaw,
            int style, bool awning, TownDistrict district)
        {
            Kind = kind;
            X = x;
            Z = z;
            Width = width;
            Depth = depth;
            Height = height;
            Roof = roof;
            Yaw = yaw;
            Style = style;
            Awning = awning;
            District = district;
        }

        public BuildingKind Kind { get; }
        public float X { get; }
        public float Z { get; }

        /// <summary>Across the front (local X).</summary>
        public float Width { get; }

        /// <summary>Front to back (local Z).</summary>
        public float Depth { get; }

        public float Height { get; }
        public RoofKind Roof { get; }
        public float Yaw { get; }

        /// <summary>A seeded number the view turns into a facade colour (modulo the palette).</summary>
        public int Style { get; }

        /// <summary>A shop awning over the front door (old town).</summary>
        public bool Awning { get; }

        public TownDistrict District { get; }

        public int Floors => Math.Max(1, (int)Math.Round(Height / 3f));

        /// <summary>The unit vector the front looks along, as (x, z).</summary>
        public (float X, float Z) Forward => ((float)Math.Sin(Yaw * Math.PI / 180.0), (float)Math.Cos(Yaw * Math.PI / 180.0));

        /// <summary>The ground box round the footprint (exactly the footprint when the yaw is a multiple of 90).</summary>
        public TownRect Rect
        {
            get
            {
                var quarter = Yaw / 90f;
                if (Math.Abs(quarter - Math.Round(quarter)) < 1e-3f)
                {
                    var sideways = ((int)Math.Round(quarter) & 1) == 1;
                    var halfX = (sideways ? Depth : Width) * 0.5f;
                    var halfZ = (sideways ? Width : Depth) * 0.5f;
                    return new TownRect(X - halfX, Z - halfZ, X + halfX, Z + halfZ);
                }

                var fx = Math.Sin(Yaw * Math.PI / 180.0);
                var fz = Math.Cos(Yaw * Math.PI / 180.0);
                var hx = (float)(Math.Abs(Width * 0.5 * fz) + Math.Abs(Depth * 0.5 * fx));
                var hz = (float)(Math.Abs(Width * 0.5 * fx) + Math.Abs(Depth * 0.5 * fz));
                return new TownRect(X - hx, Z - hz, X + hx, Z + hz);
            }
        }

        // How far the turned footprint reaches along the axis (ax, az), measured from the centre.
        double HalfAlong(double ax, double az)
        {
            var fx = Math.Sin(Yaw * Math.PI / 180.0);
            var fz = Math.Cos(Yaw * Math.PI / 180.0);
            return Math.Abs(Width * 0.5 * (fz * ax - fx * az)) + Math.Abs(Depth * 0.5 * (fx * ax + fz * az));
        }

        /// <summary>True when the two (turned) footprints share area; touching edges do not count. Separating axis test.</summary>
        public bool Overlaps(TownBuilding other)
        {
            var fx = Math.Sin(Yaw * Math.PI / 180.0);
            var fz = Math.Cos(Yaw * Math.PI / 180.0);
            var gx = Math.Sin(other.Yaw * Math.PI / 180.0);
            var gz = Math.Cos(other.Yaw * Math.PI / 180.0);
            return !SeparatedOn(other, fx, fz) && !SeparatedOn(other, fz, -fx) && !SeparatedOn(other, gx, gz) && !SeparatedOn(other, gz, -gx);
        }

        bool SeparatedOn(TownBuilding other, double ax, double az) =>
            Math.Abs((other.X - X) * ax + (other.Z - Z) * az) >= HalfAlong(ax, az) + other.HalfAlong(ax, az);

        /// <summary>Distance from a point to the turned footprint; 0 inside it.</summary>
        public float DistanceTo(float x, float z)
        {
            var fx = Math.Sin(Yaw * Math.PI / 180.0);
            var fz = Math.Cos(Yaw * Math.PI / 180.0);
            var dx = x - X;
            var dz = z - Z;
            var across = Math.Max(0.0, Math.Abs(dx * fz - dz * fx) - Width * 0.5);
            var along = Math.Max(0.0, Math.Abs(dx * fx + dz * fz) - Depth * 0.5);
            return (float)Math.Sqrt(across * across + along * along);
        }
    }

    /// <summary>A low garden fence or wall: a thin box. Solid, so walkers stay on the streets (CH-4f).</summary>
    public readonly struct TownWall
    {
        public TownWall(WallKind kind, TownRect rect, float height)
        {
            Kind = kind;
            Rect = rect;
            Height = height;
        }

        public WallKind Kind { get; }
        public TownRect Rect { get; }
        public float Height { get; }
    }

    public readonly struct TownTree
    {
        public TownTree(float x, float z, float height)
        {
            X = x;
            Z = z;
            Height = height;
        }

        public float X { get; }
        public float Z { get; }
        public float Height { get; }
    }

    /// <summary>What <see cref="BrailaTownBlocks.Generate"/> makes.</summary>
    public sealed class TownBlocks
    {
        public List<TownBuilding> Buildings { get; } = new List<TownBuilding>();
        public List<TownWall> Walls { get; } = new List<TownWall>();
        public List<TownTree> Trees { get; } = new List<TownTree>();
    }

    /// <summary>
    /// The houses of Braila (#406, CH-4b, CH-4e, CH-4f), generated from <see cref="BrailaTownLayout"/>. The plan's unique
    /// pieces (kiosk, tavern, bakery, church, clock tower, warehouses, bridge piers) are placed first at their plan
    /// spots; then plots are laid along both sides of every street and around both squares, with the character of the
    /// district: suburb lanes get low houses with fenced gardens, sheds and trees, the old town gets dense 2 to 3 storey
    /// rows with shop awnings, the port gets big flat-roofed blocks. A plot that would sit on a street, a square, the lot,
    /// a plan spot or another building is skipped, so streets and alleys stay open corridors. Deterministic for a seed.
    /// </summary>
    public static class BrailaTownBlocks
    {
        public const int Seed = 1859;

        /// <summary>Buildings and walls keep this far inside the town's edge.</summary>
        public const float EdgeInset = 1.5f;

        /// <summary>The quay side stays open: nothing generic east of this.</summary>
        public const float PortMaxX = 160f;

        /// <summary>A generic building keeps this far from every plan spot.</summary>
        public const float SpotClearance = 2.5f;

        /// <summary>The bridge over the quay road (z 88..96). The deck is drawn by the view; its piers are <see cref="BuildingKind.Pier"/>.</summary>
        public const float BridgeMinZ = 88f;
        public const float BridgeMaxZ = 96f;
        public const float BridgeMinX = 138f;
        public const float BridgeMaxX = 168f;
        public const float BridgeDeckBottom = 4.4f;

        /// <summary>The new suburb lanes west of the lot (the town's extra edge): plots stay inside this box (x min, z min, x max, z max).</summary>
        public static readonly TownRect SuburbRing = new TownRect(-106f, -24f, 30f, 192f);

        /// <summary>How many of <see cref="BrailaTownLayout.OuterStreets"/> are suburb lanes with plots (the rest are countryside roads).</summary>
        public const int SuburbLaneCount = 6;

        // How near a crossing of the old centre's rings and radials a plot must start to be laid wide, and how near a front's turret must be to get the dome.
        const float k_CornerReach = 14f;
        const float k_TurretReach = 12f;

        const float k_FenceThickness = 0.15f;
        const float k_FrontFenceOffset = 0.6f;
        const float k_BackYard = 3f;

        /// <summary>The lot, with a little room for its fence.</summary>
        static readonly TownRect s_Lot = new TownRect(-32f, -32f, 32f, 32f);

        /// <summary>Ground that later issues build on (police station #409, easter-egg houses and poster boards #408) or the quay keeps free.</summary>
        static readonly TownRect[] s_Reserved =
        {
            new TownRect(83f, 18f, 97f, 29f),
            new TownRect(34f, 18f, 38f, 22f),
            new TownRect(48f, 36f, 52f, 40f),
            new TownRect(-24f, 48f, -8f, 64f),
            new TownRect(64f, -22f, 80f, -7f),
            new TownRect(53.5f, 83f, 62.5f, 93f), // the fortune teller's house, x 55.5..60.5, z 85..91
            new TownRect(BridgeMinX - 2f, BridgeMinZ - 2f, BridgeMaxX, BridgeMaxZ + 2f),
            new TownRect(160f, 44f, 168f, 60f),
        };

        /// <summary>True when the box touches ground that a plan piece keeps free (police station, easter-egg houses, poster boards, bridge, quay).</summary>
        public static bool IsReserved(TownRect rect)
        {
            foreach (var reserved in s_Reserved)
            {
                if (reserved.Overlaps(rect))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Spots that belong to a building the plan puts there, so a unique piece may stand on them.</summary>
        public static bool IsBuildingSpot(string spotName) => spotName == "Kiosk" || spotName == "Tavern" || spotName == "Church" || spotName == "Clock tower";

        public static TownDistrict DistrictAt(float x, float z)
        {
            var centre = BrailaExpansion.CentreBox;
            if (z >= centre.MinZ && z < centre.MaxZ && x >= centre.MinX && x <= 152f)
            {
                return TownDistrict.Centre;
            }

            if (x >= 126f || (z >= BrailaExpansion.PortBox.MinZ && x >= 60f))
            {
                return TownDistrict.Port;
            }

            return z >= 85f && x >= 25f ? TownDistrict.OldTown : TownDistrict.Suburb;
        }

        /// <summary>The ground box of a straight street along x or z; any other street (a radial or an arc) gets its whole bounding box, so use <see cref="StreetRects"/> for those.</summary>
        public static TownRect StreetRect(StreetSegment street)
        {
            if (!street.IsAxisAligned)
            {
                return street.Bounds;
            }

            var half = street.Width * 0.5f;
            var horizontal = street.Z0 == street.Z1;
            return horizontal
                ? new TownRect(Math.Min(street.X0, street.X1), street.Z0 - half, Math.Max(street.X0, street.X1), street.Z0 + half)
                : new TownRect(street.X0 - half, Math.Min(street.Z0, street.Z1), street.X0 + half, Math.Max(street.Z0, street.Z1));
        }

        /// <summary>
        /// Boxes that together cover a street: one for the old grid, a chain of boxes about 8 m long for a radial or an arc. A little bigger
        /// than the street, never smaller, so fields, groves and axis-aligned plots keep off it.
        /// </summary>
        public static List<TownRect> StreetRects(StreetSegment street)
        {
            var list = new List<TownRect>();
            if (street.IsAxisAligned)
            {
                list.Add(StreetRect(street));
                return list;
            }

            var half = street.Width * 0.5f + 0.5f;
            var length = street.Length;
            var pieces = Math.Max(1, (int)Math.Ceiling(length / 8f));
            var previous = street.At(0f);
            for (var i = 1; i <= pieces; i++)
            {
                var current = street.At(length * i / pieces);
                list.Add(new TownRect(Math.Min(previous.X, current.X) - half, Math.Min(previous.Z, current.Z) - half,
                    Math.Max(previous.X, current.X) + half, Math.Max(previous.Z, current.Z) + half));
                previous = current;
            }

            return list;
        }

        /// <summary>
        /// Clearance between a (turned) building and one street's edge, measured from points every metre along the centre line, so it is never too
        /// big by more than half a metre (it is reduced by that). Negative or near zero means the building is on the street.
        /// </summary>
        public static float ClearanceTo(TownBuilding b, StreetSegment street)
        {
            var half = street.Width * 0.5f;
            var length = street.Length;
            var best = float.MaxValue;
            for (var d = 0f; d < length + 1f; d += 1f)
            {
                var p = street.At(d);
                best = Math.Min(best, b.DistanceTo(p.X, p.Z) - half);
            }

            return best - 0.5f;
        }

        public static TownBlocks Generate(int seed = Seed)
        {
            var builder = new Builder(seed);
            builder.PlaceUniquePieces();
            builder.PlaceFrontages();

            // Everything below comes after the old town and uses its own random stream, so the old town stays as it was.
            builder.PlaceSuburbRing(seed + 1);
            builder.PlaceCentre(seed + 2);
            builder.PlacePort(seed + 3);
            builder.PlaceFarSuburb(seed + 4);
            builder.Result.Buildings.AddRange(BrailaCountryside.FarmBuildings());
            return builder.Result;
        }

        /// <summary>One side of a street (or the outside of a square edge) that plots are laid along.</summary>
        readonly struct Frontage
        {
            public Frontage(bool horizontal, float fixedCoord, float from, float to, int sign, float halfWidth, float setback)
            {
                Horizontal = horizontal;
                Fixed = fixedCoord;
                From = from;
                To = to;
                Sign = sign;
                HalfWidth = halfWidth;
                Setback = setback;
            }

            /// <summary>True when the street runs along X (its centre line is at z = Fixed).</summary>
            public bool Horizontal { get; }

            public float Fixed { get; }
            public float From { get; }
            public float To { get; }

            /// <summary>+1 = the north or east side, -1 = the south or west side.</summary>
            public int Sign { get; }

            public float HalfWidth { get; }

            /// <summary>Gap from the street edge to the front wall; 0 means "use the district's".</summary>
            public float Setback { get; }

            public bool IsSquareEdge => HalfWidth == 0f;

            public TownRect Local(float along0, float along1, float across0, float across1) => Horizontal
                ? new TownRect(Math.Min(along0, along1), Math.Min(across0, across1), Math.Max(along0, along1), Math.Max(across0, across1))
                : new TownRect(Math.Min(across0, across1), Math.Min(along0, along1), Math.Max(across0, across1), Math.Max(along0, along1));

            public float YawToStreet => Horizontal ? (Sign > 0 ? 180f : 0f) : (Sign > 0 ? 270f : 90f);
        }

        sealed class Builder
        {
            Random m_Random;
            readonly List<TownRect> m_Streets = new List<TownRect>();
            TownRect m_Bounds = new TownRect(BrailaTownLayout.MinX + EdgeInset, BrailaTownLayout.MinZ + EdgeInset, PortMaxX, BrailaTownLayout.MaxZ - EdgeInset);

            public Builder(int seed)
            {
                m_Random = new Random(seed);
                foreach (var street in BrailaTownLayout.Streets)
                {
                    m_Streets.Add(StreetRect(street));
                }

                // The outer lanes and the quay road south (#496) run up to the old town: keep its plots off them too.
                foreach (var street in BrailaTownLayout.OuterStreets)
                {
                    m_Streets.Add(StreetRect(street));
                }
            }

            /// <summary>Plots along the suburb lanes of the extra edge, with the same district rules as the old suburb.</summary>
            public void PlaceSuburbRing(int seed)
            {
                m_Random = new Random(seed);
                m_Bounds = SuburbRing;
                foreach (var street in BrailaTownLayout.OuterStreets)
                {
                    m_Streets.Add(StreetRect(street));
                }

                for (var i = 0; i < SuburbLaneCount; i++)
                {
                    var street = BrailaTownLayout.OuterStreets[i];
                    var horizontal = street.Z0 == street.Z1;
                    var fixedCoord = horizontal ? street.Z0 : street.X0;
                    var from = horizontal ? Math.Min(street.X0, street.X1) : Math.Min(street.Z0, street.Z1);
                    var to = horizontal ? Math.Max(street.X0, street.X1) : Math.Max(street.Z0, street.Z1);
                    foreach (var sign in new[] { -1, 1 })
                    {
                        LayPlots(new Frontage(horizontal, fixedCoord, from, to, sign, street.Width * 0.5f, 0f));
                    }
                }
            }

            /// <summary>
            /// The old centre (#461): neoclassical fronts along the four rings (both sides, except the old port's square inside ring 1), then along the
            /// radial streets, turned to face the street they stand on; then the promenade's west side up to the mill. Fronts at the crossings are wide
            /// enough for the corner turret.
            /// </summary>
            public void PlaceCentre(int seed)
            {
                StartPhase(seed, BrailaExpansion.CentreBox);
                foreach (var street in BrailaTownLayout.CentreStreets)
                {
                    // Left of travel is towards the fan's centre on a ring.
                    LayCurved(street, -1);
                    if (street.Name != "Ring 1")
                    {
                        LayCurved(street, 1);
                    }
                }

                MarkCornerTurrets();
            }

            /// <summary>The mill, the silos and the grain elevator first, then port blocks along the quay road and the port streets.</summary>
            public void PlacePort(int seed)
            {
                StartPhase(seed, BrailaExpansion.PortBox);
                Result.Buildings.AddRange(BrailaExpansion.UniqueBuildings());
                for (var i = 0; i < BrailaTownLayout.PortStreets.Length; i++)
                {
                    LayStreet(BrailaTownLayout.PortStreets[i], i == 0 ? new[] { -1 } : new[] { -1, 1 });
                }
            }

            /// <summary>Plots on the far suburb's three lanes, like the suburb ring (low houses with fenced gardens).</summary>
            public void PlaceFarSuburb(int seed)
            {
                StartPhase(seed, BrailaExpansion.FarSuburbBox);
                foreach (var street in BrailaTownLayout.FarSuburbStreets)
                {
                    LayStreet(street, -1, 1);
                }
            }

            void StartPhase(int seed, TownRect bounds)
            {
                m_Random = new Random(seed);
                m_Bounds = bounds;
                m_Streets.Clear();
                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    m_Streets.AddRange(StreetRects(street));
                }
            }

            void LayStreet(StreetSegment street, params int[] signs)
            {
                var horizontal = street.Z0 == street.Z1;
                var fixedCoord = horizontal ? street.Z0 : street.X0;
                var from = horizontal ? Math.Min(street.X0, street.X1) : Math.Min(street.Z0, street.Z1);
                var to = horizontal ? Math.Max(street.X0, street.X1) : Math.Max(street.Z0, street.Z1);
                foreach (var sign in signs)
                {
                    LayPlots(new Frontage(horizontal, fixedCoord, from, to, sign, street.Width * 0.5f, 0f));
                }
            }

            /// <summary>
            /// Plots along one side of a curved or diagonal street (side +1 = left of the travel direction, -1 = right). Each front is turned to look
            /// back at the street. Same rhythm as <see cref="LayPlots"/>: a plot that does not fit is skipped by 2 m.
            /// </summary>
            void LayCurved(StreetSegment street, int side)
            {
                var length = street.Length;
                var s = 0f;
                while (s < length - 5f)
                {
                    var start = street.At(s);
                    var corner = BrailaTownLayout.IsNearFanJunction(start.X, start.Z, k_CornerReach);
                    var width = corner ? Range(15.5f, 17f) : Range(11f, 16f);
                    var depth = Range(9f, 11f);
                    var end = Math.Min(s + width, length);
                    if (end - s < 5f || !TryPlaceCurved(street, side, s, end, depth))
                    {
                        s += 2f;
                        continue;
                    }

                    s = end;
                }
            }

            bool TryPlaceCurved(StreetSegment street, int side, float s, float end, float depth)
            {
                const float setback = 1f;
                var mid = street.At((s + end) * 0.5f);
                var nx = -mid.TangentZ * side;
                var nz = mid.TangentX * side;
                var half = street.Width * 0.5f;
                var houseWidth = end - s - 0.2f;

                // On the inside of a bend the straight front edge bulges towards the street at its corners; leave room for that.
                var bulge = 0f;
                if (street.IsArc && side > 0)
                {
                    var frontRadius = Math.Max(1f, street.Radius - half - setback);
                    bulge = houseWidth * houseWidth / (8f * frontRadius);
                }

                var across = half + setback + bulge + depth * 0.5f;
                var yaw = (float)(Math.Atan2(-nx, -nz) * 180.0 / Math.PI);
                if (yaw < 0f)
                {
                    yaw += 360f;
                }

                var x = mid.X + nx * across;
                var z = mid.Z + nz * across;
                if (!TurnedFits(new TownBuilding(BuildingKind.Neoclassical, x, z, houseWidth, depth, 10.8f, RoofKind.Pitched, yaw, 0, false, TownDistrict.Centre), 0.4f))
                {
                    return false;
                }

                Result.Buildings.Add(new TownBuilding(BuildingKind.Neoclassical, x, z, houseWidth, depth, 3 * 3.6f, RoofKind.Pitched, yaw,
                    m_Random.Next(0, 1000), false, TownDistrict.Centre));
                return true;
            }

            /// <summary>Like <see cref="BuildingFits"/> for a building turned to any angle: exact against streets and buildings, the box round it against the rest.</summary>
            bool TurnedFits(TownBuilding b, float streetGap)
            {
                var box = b.Rect;
                if (!InBounds(box) || box.Overlaps(s_Lot) || HitsSquare(box.Inflated(1f)) || HitsReserved(box) || HitsSpot(box.Inflated(SpotClearance)) ||
                    StreetClearance(b) < streetGap)
                {
                    return false;
                }

                // A hair of air between neighbours.
                var padded = new TownBuilding(b.Kind, b.X, b.Z, b.Width + 0.1f, b.Depth + 0.1f, b.Height, b.Roof, b.Yaw, b.Style, b.Awning, b.District);
                foreach (var other in Result.Buildings)
                {
                    if (padded.Overlaps(other))
                    {
                        return false;
                    }
                }

                foreach (var wall in Result.Walls)
                {
                    if (box.Overlaps(wall.Rect))
                    {
                        return false;
                    }
                }

                return true;
            }

            /// <summary>
            /// Clearance between a building and the nearest street edge, from points every metre along each street's centre line (the true clearance is
            /// at least this much). Streets that are clearly far away are skipped.
            /// </summary>
            static float StreetClearance(TownBuilding b)
            {
                var reach = (float)Math.Sqrt(b.Width * b.Width + b.Depth * b.Depth) * 0.5f;
                var best = float.MaxValue;
                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    var half = street.Width * 0.5f;
                    if (street.DistanceTo(b.X, b.Z) - half - reach > 6f)
                    {
                        continue;
                    }

                    best = Math.Min(best, ClearanceTo(b, street));
                }

                return best;
            }

            /// <summary>
            /// Corner buildings (#458 style): a wide front whose front-right corner stands at a crossing of a ring and a radial gets the turret and dome
            /// (style 7 of 8). Only the front-right corner carries one, so about half of the corners match.
            /// </summary>
            void MarkCornerTurrets()
            {
                var list = Result.Buildings;
                for (var i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b.Kind != BuildingKind.Neoclassical || b.Width < 15f || b.Style % 8 == 7)
                    {
                        continue;
                    }

                    var (fx, fz) = b.Forward;
                    var turretX = b.X + fz * (b.Width * 0.5f - 1.7f) + fx * (b.Depth * 0.5f);
                    var turretZ = b.Z - fx * (b.Width * 0.5f - 1.7f) + fz * (b.Depth * 0.5f);
                    if (BrailaTownLayout.IsNearFanJunction(turretX, turretZ, k_TurretReach))
                    {
                        list[i] = new TownBuilding(b.Kind, b.X, b.Z, b.Width, b.Depth, b.Height, b.Roof, b.Yaw, b.Style - b.Style % 8 + 7, b.Awning, b.District);
                    }
                }
            }

            public TownBlocks Result { get; } = new TownBlocks();

            float Range(float low, float high) => low + (float)m_Random.NextDouble() * (high - low);

            public void PlaceUniquePieces()
            {
                var b = Result.Buildings;
                b.Add(new TownBuilding(BuildingKind.Kiosk, 50f, 8f, 3f, 3f, 2.7f, RoofKind.Flat, 0f, 3, true, TownDistrict.Suburb));
                b.Add(new TownBuilding(BuildingKind.Tavern, 110f, -11f, 12f, 8f, 6.4f, RoofKind.Pitched, 0f, 4, false, TownDistrict.Suburb));
                b.Add(new TownBuilding(BuildingKind.Bakery, 66f, 97.5f, 9f, 7f, 6.4f, RoofKind.Pitched, 0f, 1, true, TownDistrict.OldTown));
                b.Add(new TownBuilding(BuildingKind.Church, 46f, 139f, 10f, 18f, 9f, RoofKind.Pitched, 180f, 0, false, TownDistrict.OldTown));
                b.Add(new TownBuilding(BuildingKind.Tower, 46f, 127f, 5f, 5f, 15f, RoofKind.Pitched, 180f, 0, false, TownDistrict.OldTown));
                b.Add(new TownBuilding(BuildingKind.ClockTower, 100f, 128f, 6f, 6f, 36f, RoofKind.Flat, 180f, 0, false, TownDistrict.OldTown));

                // Warehouses face the quay road (east) with a 0.5 m crack between them; alley A2 runs behind.
                b.Add(new TownBuilding(BuildingKind.Warehouse, 139f, 34.5f, 17f, 12f, 6.5f, RoofKind.Pitched, 90f, 2, false, TownDistrict.Port));
                b.Add(new TownBuilding(BuildingKind.Warehouse, 139f, 52f, 17f, 12f, 6.5f, RoofKind.Pitched, 90f, 5, false, TownDistrict.Port));
                b.Add(new TownBuilding(BuildingKind.Warehouse, 139f, 70.5f, 19f, 12f, 6.5f, RoofKind.Pitched, 90f, 0, false, TownDistrict.Port));

                // The bridge piers stand beside the quay road; the drop-off 3 spot lies between them.
                const float pierZ = (BridgeMinZ + BridgeMaxZ) * 0.5f;
                b.Add(new TownBuilding(BuildingKind.Pier, 144f, pierZ, 1.5f, 8f, BridgeDeckBottom, RoofKind.Flat, 0f, 0, false, TownDistrict.Port));
                b.Add(new TownBuilding(BuildingKind.Pier, 156f, pierZ, 1.5f, 8f, BridgeDeckBottom, RoofKind.Flat, 0f, 0, false, TownDistrict.Port));
            }

            public void PlaceFrontages()
            {
                var frontages = new List<Frontage>();
                foreach (var square in BrailaTownLayout.Squares)
                {
                    // Rows around the open squares, facing in.
                    frontages.Add(new Frontage(true, square[1], square[0], square[2], -1, 0f, 1.5f));
                    frontages.Add(new Frontage(true, square[3], square[0], square[2], 1, 0f, 1.5f));
                    frontages.Add(new Frontage(false, square[0], square[1], square[3], -1, 0f, 1.5f));
                    frontages.Add(new Frontage(false, square[2], square[1], square[3], 1, 0f, 1.5f));
                }

                foreach (var street in BrailaTownLayout.Streets)
                {
                    var horizontal = street.Z0 == street.Z1;
                    var fixedCoord = horizontal ? street.Z0 : street.X0;
                    var from = horizontal ? Math.Min(street.X0, street.X1) : Math.Min(street.Z0, street.Z1);
                    var to = horizontal ? Math.Max(street.X0, street.X1) : Math.Max(street.Z0, street.Z1);
                    foreach (var sign in new[] { -1, 1 })
                    {
                        if (street.Name == "Quay road" && sign > 0)
                        {
                            continue; // the quay side stays open
                        }

                        frontages.Add(new Frontage(horizontal, fixedCoord, from, to, sign, street.Width * 0.5f, 0f));
                    }
                }

                foreach (var frontage in frontages)
                {
                    LayPlots(frontage);
                }
            }

            void LayPlots(Frontage f)
            {
                var t = f.From;
                while (t < f.To - 5f)
                {
                    var probeX = f.Horizontal ? t + 4f : f.Fixed + f.Sign * 6f;
                    var probeZ = f.Horizontal ? f.Fixed + f.Sign * 6f : t + 4f;
                    var district = DistrictAt(probeX, probeZ);
                    // One family of sizes (#496): 2-3 storey town houses everywhere, the neoclassical fronts only a little bigger.
                    var width = district == TownDistrict.Centre ? Range(11f, 16f) : district == TownDistrict.Port ? Range(8f, 11f) : district == TownDistrict.OldTown ? Range(6f, 9f) : Range(7f, 10f);
                    var depth = district == TownDistrict.Centre ? Range(9f, 11f) : district == TownDistrict.Port ? Range(8f, 10f) : district == TownDistrict.OldTown ? Range(7f, 9f) : Range(7f, 8.5f);
                    var gap = district == TownDistrict.Centre ? 0.2f : district == TownDistrict.OldTown ? 0.15f : district == TownDistrict.Port ? 0.3f : 0.8f;
                    var setback = f.Setback > 0f ? f.Setback : district == TownDistrict.Suburb ? 2f : 1f;
                    var plotEnd = Math.Min(t + width, f.To);

                    if (plotEnd - t < 5f || !TryPlace(f, t, plotEnd, depth, gap, setback, district))
                    {
                        t += 2f;
                        continue;
                    }

                    t = plotEnd;
                }
            }

            bool TryPlace(Frontage f, float t, float plotEnd, float depth, float gap, float setback, TownDistrict district)
            {
                var along = (t + plotEnd) * 0.5f;
                var houseWidth = plotEnd - t - gap;
                var across = f.Fixed + f.Sign * (f.HalfWidth + setback + depth * 0.5f);
                var rect = f.Local(along - houseWidth * 0.5f, along + houseWidth * 0.5f, across - depth * 0.5f, across + depth * 0.5f);
                if (!BuildingFits(rect, 0.5f))
                {
                    return false;
                }

                int floors;
                float height;
                RoofKind roof;
                var kind = BuildingKind.House;
                var awning = false;
                switch (district)
                {
                    case TownDistrict.Centre:
                        floors = 3;
                        height = floors * 3.6f;
                        roof = RoofKind.Pitched;
                        kind = BuildingKind.Neoclassical;
                        break;
                    case TownDistrict.OldTown:
                        floors = m_Random.NextDouble() < 0.6 ? 2 : 3;
                        height = floors * 3.2f;
                        roof = m_Random.NextDouble() < 0.5 ? RoofKind.Pitched : RoofKind.Flat;
                        kind = BuildingKind.Row;
                        awning = m_Random.NextDouble() < 0.55;
                        break;
                    case TownDistrict.Port:
                        floors = m_Random.NextDouble() < 0.6 ? 2 : 3;
                        height = floors * 3.2f;
                        roof = m_Random.NextDouble() < 0.4 ? RoofKind.Pitched : RoofKind.Flat;
                        break;
                    default:
                        floors = m_Random.NextDouble() < 0.4 ? 1 : 2;
                        height = floors * 3.2f + (floors == 1 ? 0.5f : 0f);
                        roof = m_Random.NextDouble() < 0.75 ? RoofKind.Pitched : RoofKind.Flat;
                        break;
                }

                var x = f.Horizontal ? along : across;
                var z = f.Horizontal ? across : along;
                Result.Buildings.Add(new TownBuilding(kind, x, z, houseWidth, depth, height, roof, f.YawToStreet, m_Random.Next(0, 1000), awning, district));

                if (district == TownDistrict.Suburb && !f.IsSquareEdge)
                {
                    AddGarden(f, t, plotEnd, depth, setback, across);
                }

                return true;
            }

            /// <summary>Front fence, side fences and a back wall round the plot, plus a shed and a tree behind the house.</summary>
            void AddGarden(Frontage f, float t, float plotEnd, float depth, float setback, float houseAcross)
            {
                var half = k_FenceThickness * 0.5f;
                var frontLine = f.Fixed + f.Sign * (f.HalfWidth + k_FrontFenceOffset);
                var houseRear = f.Fixed + f.Sign * (f.HalfWidth + setback + depth);
                var rear = houseRear + f.Sign * k_BackYard;

                // Fronts differ so a lane isn't one long picket fence (#530): a fence, a low garden wall, or an open front yard. Picked from the
                // plot's position, not m_Random, so every other plot and house stays where it was.
                var front = (int)Math.Abs(Math.Floor(t * 0.37f + f.Fixed * 0.11f)) % 3;
                if (front < 2)
                {
                    TryAddWall(front == 0 ? WallKind.Fence : WallKind.Wall, f.Local(t + half, plotEnd - half, frontLine - half, frontLine + half), front == 0 ? 1f : 0.8f);
                }

                TryAddWall(WallKind.Wall, f.Local(t + half, plotEnd - half, rear - half, rear + half), 1.3f);
                foreach (var boundary in new[] { t, plotEnd })
                {
                    TryAddWall(WallKind.Fence, f.Local(boundary - half, boundary + half, frontLine - half, rear + f.Sign * half), 1f);
                }

                if (m_Random.NextDouble() < 0.5)
                {
                    var shedAlong = t + 2f;
                    var shedAcross = houseRear + f.Sign * 1.5f;
                    var shedRect = f.Local(shedAlong - 1.1f, shedAlong + 1.1f, shedAcross - 1.1f, shedAcross + 1.1f);
                    if (BuildingFits(shedRect, 0.1f))
                    {
                        var x = f.Horizontal ? shedAlong : shedAcross;
                        var z = f.Horizontal ? shedAcross : shedAlong;
                        Result.Buildings.Add(new TownBuilding(BuildingKind.Shed, x, z, 2.2f, 2.2f, 2.2f, RoofKind.Flat, f.YawToStreet, m_Random.Next(0, 1000), false, TownDistrict.Suburb));
                    }
                }

                if (m_Random.NextDouble() < 0.5)
                {
                    var treeAlong = plotEnd - 2.5f;
                    var treeAcross = houseRear + f.Sign * 1.6f;
                    var tx = f.Horizontal ? treeAlong : treeAcross;
                    var tz = f.Horizontal ? treeAcross : treeAlong;
                    if (BuildingFits(new TownRect(tx - 0.5f, tz - 0.5f, tx + 0.5f, tz + 0.5f), 0.1f))
                    {
                        Result.Trees.Add(new TownTree(tx, tz, Range(5f, 7f)));
                    }
                }
            }

            void TryAddWall(WallKind kind, TownRect rect, float height)
            {
                if (WallFits(rect))
                {
                    Result.Walls.Add(new TownWall(kind, rect, height));
                }
            }

            bool InBounds(TownRect r) => r.MinX >= m_Bounds.MinX && r.MaxX <= m_Bounds.MaxX && r.MinZ >= m_Bounds.MinZ && r.MaxZ <= m_Bounds.MaxZ;

            bool HitsStreet(TownRect r)
            {
                foreach (var street in m_Streets)
                {
                    if (r.Overlaps(street))
                    {
                        return true;
                    }
                }

                return false;
            }

            static bool HitsSquare(TownRect r)
            {
                // The old port's square (a half disc on the quay): the box's nearest point to the fan's centre is inside it.
                var nearX = Math.Max(r.MinX, Math.Min(BrailaTownLayout.FanX, r.MaxX));
                var nearZ = Math.Max(r.MinZ, Math.Min(BrailaTownLayout.FanZ, r.MaxZ));
                if ((nearX - BrailaTownLayout.FanX) * (nearX - BrailaTownLayout.FanX) + (nearZ - BrailaTownLayout.FanZ) * (nearZ - BrailaTownLayout.FanZ)
                    < BrailaTownLayout.PortSquareRadius * BrailaTownLayout.PortSquareRadius)
                {
                    return true;
                }

                foreach (var square in BrailaTownLayout.Squares)
                {
                    if (r.Overlaps(new TownRect(square[0], square[1], square[2], square[3])))
                    {
                        return true;
                    }
                }

                return false;
            }

            static bool HitsReserved(TownRect r)
            {
                foreach (var reserved in s_Reserved)
                {
                    if (r.Overlaps(reserved))
                    {
                        return true;
                    }
                }

                return false;
            }

            static bool HitsSpot(TownRect r)
            {
                foreach (var spot in BrailaTownLayout.Spots)
                {
                    if (r.Contains(spot.X, spot.Z))
                    {
                        return true;
                    }
                }

                return false;
            }

            bool BuildingFits(TownRect rect, float streetGap)
            {
                if (!InBounds(rect) || rect.Overlaps(s_Lot) || HitsStreet(rect.Inflated(streetGap)) || HitsSquare(rect.Inflated(1f)) ||
                    HitsReserved(rect) || HitsSpot(rect.Inflated(SpotClearance)))
                {
                    return false;
                }

                var apart = rect.Inflated(0.1f);
                foreach (var other in Result.Buildings)
                {
                    if (apart.Overlaps(other.Rect))
                    {
                        return false;
                    }
                }

                foreach (var wall in Result.Walls)
                {
                    if (rect.Overlaps(wall.Rect))
                    {
                        return false;
                    }
                }

                return true;
            }

            bool WallFits(TownRect rect)
            {
                if (!InBounds(rect) || rect.Overlaps(s_Lot) || HitsStreet(rect.Inflated(0.2f)) || HitsSquare(rect.Inflated(0.2f)) ||
                    HitsReserved(rect) || HitsSpot(rect.Inflated(1.5f)))
                {
                    return false;
                }

                var apart = rect.Inflated(0.05f);
                foreach (var building in Result.Buildings)
                {
                    if (apart.Overlaps(building.Rect))
                    {
                        return false;
                    }
                }

                foreach (var wall in Result.Walls)
                {
                    if (rect.Overlaps(wall.Rect))
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }
}
