using System;
using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>What kind of marker a <see cref="MapPlace"/> is, which sets its colour on the phone map.</summary>
    public enum MapPlaceKind
    {
        Lot,
        DropOff,
        Landmark,
        Folk,
        Police,
    }

    /// <summary>A named place on the phone map (#411). <c>Hint</c> is the risk and pay line of a drop-off. Townsfolk are home at night.</summary>
    public readonly struct MapPlace
    {
        public MapPlace(string name, string spot, MapPlaceKind kind, string hint = "", int dropOffIndex = -1)
        {
            Name = name;
            Kind = kind;
            Hint = hint;
            DropOffIndex = dropOffIndex;
            X = 0f;
            Z = 0f;
            foreach (var s in BrailaTownLayout.Spots)
            {
                if (s.Name == spot)
                {
                    X = s.X;
                    Z = s.Z;
                    return;
                }
            }

            throw new ArgumentException("No such spot in BrailaTownLayout: " + spot);
        }

        public string Name { get; }
        public MapPlaceKind Kind { get; }
        public string Hint { get; }
        public int DropOffIndex { get; }
        public float X { get; }
        public float Z { get; }

        public bool DayOnly => Kind == MapPlaceKind.Folk;
    }

    /// <summary>A district name drawn on the map at a ground position.</summary>
    public readonly struct MapDistrict
    {
        public MapDistrict(string name, float x, float z)
        {
            Name = name;
            X = x;
            Z = z;
        }

        public string Name { get; }
        public float X { get; }
        public float Z { get; }
    }

    /// <summary>The places and districts of Braila that the phone map names, and picking one from a tap (#411, CH-4).</summary>
    public static class TownMap
    {
        /// <summary>How close a tap must land to a marker, as a share of the map's width.</summary>
        public const float PickRadius = 0.025f;

        /// <summary>How near the player must get for the waypoint to count as reached, in metres.</summary>
        public const float ReachMetres = 6f;

        // Risk and pay come from docs/braila-town.md (CH-4g); the pay multipliers are the suggested ones until #384 sets them.
        public static readonly MapPlace[] Places =
        {
            new MapPlace("Lot", "Ring centre", MapPlaceKind.Lot),
            new MapPlace("Bakery", "Drop-off 1", MapPlaceKind.DropOff, "on the bear's beat · ×1.5", 0),
            new MapPlace("Church", "Drop-off 2", MapPlaceKind.DropOff, "the beat reaches Lane B · ×1.25", 1),
            new MapPlace("Bridge", "Drop-off 3", MapPlaceKind.DropOff, "off the beat, but far · ×1.0", 2),
            new MapPlace("Police", "Police station door", MapPlaceKind.Police),
            new MapPlace("Kiosk", "Kiosk", MapPlaceKind.Landmark),
            new MapPlace("Tavern", "Tavern", MapPlaceKind.Landmark),
            new MapPlace("Church sq.", "Church square", MapPlaceKind.Landmark),
            new MapPlace("Clock tower", "Clock tower", MapPlaceKind.Landmark),
            new MapPlace("Vasile", "Vasile", MapPlaceKind.Folk),
            new MapPlace("Rodica", "Rodica", MapPlaceKind.Folk),
            new MapPlace("Petru", "Petru", MapPlaceKind.Folk),
        };

        public static readonly MapDistrict[] Districts =
        {
            new MapDistrict("SUBURB", 0f, 100f),
            new MapDistrict("OLD TOWN", 75f, 158f),
            new MapDistrict("PORT", 146f, 158f),
            new MapDistrict("WEST SUBURB", -70f, 140f),
            new MapDistrict("FARMLAND", -300f, 200f),
            new MapDistrict("ROAD BLOCK", -20f, -540f),
            new MapDistrict("OLD CENTRE", 70f, 430f),
            new MapDistrict("BOULEVARD", 45f, 352f),
            new MapDistrict("OLD PORT", 124f, 340f),
            new MapDistrict("MILL", 118f, 580f),
            new MapDistrict("PORT NORTH", 110f, 800f),
            new MapDistrict("FAR SUBURB", -250f, 265f),
            new MapDistrict("SALT LAKE", -1400f, 300f),
        };

        /// <summary>Index of the place whose marker is nearest the tap (u, v in 0..1 on the map), or -1. Night hides the townsfolk.</summary>
        public static int Pick(MapProjector map, float u, float v, bool isNight)
        {
            var best = -1;
            var bestDistance = PickRadius;
            for (var i = 0; i < Places.Length; i++)
            {
                if (isNight && Places[i].DayOnly)
                {
                    continue;
                }

                var p = map.Project(Places[i].X, Places[i].Z);
                var du = p.X - u;
                var dv = p.Y - v;
                var d = (float)Math.Sqrt(du * du + dv * dv);
                if (d <= bestDistance)
                {
                    best = i;
                    bestDistance = d;
                }
            }

            return best;
        }


        /// <summary>Index of the place nearest (x, z) within <paramref name="radius"/> metres, or -1. Night hides the townsfolk.</summary>
        public static int PickNear(float x, float z, float radius, bool isNight)
        {
            var best = -1;
            var bestSq = radius * radius;
            for (var i = 0; i < Places.Length; i++)
            {
                if (isNight && Places[i].DayOnly)
                {
                    continue;
                }

                var dx = Places[i].X - x;
                var dz = Places[i].Z - z;
                var d = dx * dx + dz * dz;
                if (d <= bestSq)
                {
                    best = i;
                    bestSq = d;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// The waypoint the player set from the map (phone or full screen): a named place or any free point. Local only:
    /// tapping the same place again, or getting there, clears it.
    /// </summary>
    public sealed class MapNavigation
    {
        /// <summary>Index into <see cref="TownMap.Places"/>, or -1 for none (a free point has no place).</summary>
        public int Selected { get; private set; } = -1;

        public bool HasTarget { get; private set; }

        public float TargetX { get; private set; }

        public float TargetZ { get; private set; }

        public void Tap(int place)
        {
            if (place == Selected)
            {
                Clear();
                return;
            }

            Selected = place;
            HasTarget = true;
            TargetX = TownMap.Places[place].X;
            TargetZ = TownMap.Places[place].Z;
        }

        /// <summary>A waypoint on bare ground.</summary>
        public void SetPoint(float x, float z)
        {
            Selected = -1;
            HasTarget = true;
            TargetX = x;
            TargetZ = z;
        }

        public void Clear()
        {
            Selected = -1;
            HasTarget = false;
        }

        /// <summary>Townsfolk go home at night, so a waypoint to one is dropped then. True when it just cleared.</summary>
        public bool ClearIfGoneHome(bool isNight)
        {
            if (!isNight || Selected < 0 || !TownMap.Places[Selected].DayOnly)
            {
                return false;
            }

            Clear();
            return true;
        }

        /// <summary>Clears the waypoint once the player stands within <see cref="TownMap.ReachMetres"/> of it. True when it just cleared.</summary>
        public bool UpdateReached(float x, float z)
        {
            if (!HasTarget)
            {
                return false;
            }

            var dx = TargetX - x;
            var dz = TargetZ - z;
            if (dx * dx + dz * dz > TownMap.ReachMetres * TownMap.ReachMetres)
            {
                return false;
            }

            Clear();
            return true;
        }
    }
}
