using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Lot;
using CircusGame.Police;
using CircusGame.Show;
using CircusGame.Vehicles;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The "Kort" page of the phone (#85, TM-1, TM-2): a top-down map of the whole 1 x 1 km play area in IMGUI (#411): streets and roads, squares, fields, groves, farms, the edge ridges and road block, the Danube, district names, the lot, the drop-offs
    /// (and whether they still want packs tonight), townsfolk by day, the landmarks and every player as a coloured dot. Tapping a place sets a
    /// local <see cref="MissionHud.Waypoint"/> to it; tapping it again, or getting there, clears it.
    /// The police bear is only drawn while a player is close enough to see it. Reads the world locally on every machine; it
    /// sends and changes nothing. Drawn by <see cref="PhoneMenu"/>.
    /// </summary>
    public sealed class PhoneMapPage
    {
        const float k_MapSize = 380f;

        // The back room's walls (BackRoomLevel): x -8 to 8, z 20 to 29.5.
        const float k_BackRoomHalfWidth = 8f;
        const float k_BackRoomSouthZ = 20f;
        const float k_BackRoomNorthZ = 29.5f;

        static readonly Color k_Ground = new Color(0.30f, 0.28f, 0.24f, 1f);
        static readonly Color k_Tent = new Color(0.78f, 0.30f, 0.26f, 0.9f);
        static readonly Color k_PrepRoom = new Color(0.55f, 0.42f, 0.30f, 0.9f);
        static readonly Color k_BackRoom = new Color(0.46f, 0.44f, 0.48f, 0.95f);
        static readonly Color k_Truck = new Color(0.85f, 0.62f, 0.20f, 1f);
        static readonly Color k_Wants = new Color(0.96f, 0.76f, 0.30f, 1f);
        static readonly Color k_Full = new Color(0.55f, 0.55f, 0.55f, 1f);
        static readonly Color k_Bear = new Color(0.90f, 0.20f, 0.15f, 1f);

        // One colour per player slot (the game has at most 4 players).
        static readonly Color[] k_PlayerColors =
        {
            new Color(0.40f, 0.75f, 1.00f), new Color(0.55f, 0.90f, 0.45f),
            new Color(0.95f, 0.45f, 0.85f), new Color(0.95f, 0.95f, 0.40f),
        };

        static readonly MapProjector s_Map = MapProjector.Braila();
        static readonly List<PlanePoint> s_PlayerPoints = new List<PlanePoint>();

        static readonly Color k_Field = new Color(0.42f, 0.38f, 0.22f, 1f);
        static readonly Color k_Grove = new Color(0.22f, 0.34f, 0.20f, 0.9f);
        static readonly Color k_Ridge = new Color(0.18f, 0.26f, 0.16f, 1f);
        static readonly Color k_Yard = new Color(0.44f, 0.36f, 0.27f, 1f);
        static readonly Color k_RoadBlock = new Color(0.85f, 0.25f, 0.20f, 1f);

        // The countryside as the rules lay it out, made once (it is deterministic), so drawing never allocates.
        static CountrysideContent s_Country;
        static List<TownRect> s_Yards;

        static readonly Color k_Street = new Color(0.50f, 0.47f, 0.42f, 1f);
        static readonly Color k_Water = new Color(0.20f, 0.36f, 0.48f, 1f);
        static readonly Color k_Square = new Color(0.40f, 0.37f, 0.31f, 1f);
        static readonly Color k_Landmark = new Color(0.82f, 0.70f, 0.55f, 1f);
        static readonly Color k_Police = new Color(0.45f, 0.55f, 0.95f, 1f);
        static readonly Color k_District = new Color(1f, 1f, 1f, 0.28f);
        static readonly Color k_Picked = new Color(0.98f, 0.90f, 0.30f, 1f);

        // Local only: the place the player tapped (#411). Static so the waypoint also draws while the phone is away.
        static readonly MapNavigation s_Nav = new MapNavigation();
        static readonly Color k_Booth = new Color(0.90f, 0.78f, 0.35f, 1f);
        static readonly Color k_Folk = new Color(0.70f, 0.85f, 0.95f, 1f);
        static readonly Color k_PosterFree = new Color(0.95f, 0.95f, 0.85f, 0.9f);
        static readonly Color k_PosterHung = new Color(0.45f, 0.75f, 0.45f, 0.9f);

        // Labels never wrap: a one-line label centred on its block or placed beside its dot.
        static GUIStyle s_Centered;
        static GUIStyle s_Side;
        static GUIStyle s_SideLeft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Nav.Clear();
        }

        static GUIStyle Centered => s_Centered ??= new GUIStyle(UiTheme.Small) { wordWrap = false, alignment = TextAnchor.MiddleCenter };

        static GUIStyle Side => s_Side ??= new GUIStyle(UiTheme.Small) { wordWrap = false, alignment = TextAnchor.MiddleLeft };

        static GUIStyle SideLeft => s_SideLeft ??= new GUIStyle(UiTheme.Small) { wordWrap = false, alignment = TextAnchor.MiddleRight };

        public void Draw()
        {
            var area = GUILayoutUtility.GetRect(k_MapSize, k_MapSize, GUILayout.ExpandWidth(false));
            var previousColor = GUI.color;

            Fill(area, k_Ground);
            DrawRiver(area);
            DrawCountryside(area);
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                var r = BrailaTownBlocks.StreetRect(street);
                DrawRect(area, (r.MinX + r.MaxX) * 0.5f, (r.MinZ + r.MaxZ) * 0.5f, r.MaxX - r.MinX, r.MaxZ - r.MinZ, k_Street);
            }

            foreach (var square in BrailaTownLayout.Squares)
            {
                DrawRect(area, (square[0] + square[2]) * 0.5f, (square[1] + square[3]) * 0.5f, square[2] - square[0], square[3] - square[1], k_Square);
            }

            foreach (var district in TownMap.Districts)
            {
                GUI.color = k_District;
                var at = s_Map.Project(district.X, district.Z);
                GUI.Label(new Rect(area.x + at.X * area.width - 60f, area.y + at.Y * area.height - 9f, 120f, 18f), district.Name, Centered);
            }

            DrawRect(area, ShowArena.RingCenter.x, ShowArena.RingCenter.z, 9f, 9f, k_Tent);
            DrawRect(area, ShowArena.PrepRoomCenter.x, ShowArena.PrepRoomCenter.z, ShowArena.PrepRoomSize.x, ShowArena.PrepRoomSize.z, k_PrepRoom);
            DrawRect(area, BackRoomLevel.Center.x, BackRoomLevel.Center.z, k_BackRoomHalfWidth * 2f, k_BackRoomNorthZ - k_BackRoomSouthZ, k_BackRoom);
            DrawDot(area, ShowArena.TicketBoothSpot, 6f, k_Booth, null);

            var truck = TruckController.Current;
            if (truck != null)
            {
                var position = truck.transform.position;
                DrawRect(area, position.x, position.z, 2.6f, 5.5f, k_Truck);
                DrawDot(area, position, 7f, k_Truck, "Truck");
            }

            var factory = BackRoomNetwork.Current != null ? BackRoomNetwork.Current.Factory : null;
            var cycle = DayNightCycle.Current;
            var isNight = cycle != null && cycle.IsRunning && cycle.State.IsNight;

            // Townsfolk are home at night (see TownsfolkLevel), so they leave the map too.
            for (var i = 0; i < TownMap.Places.Length; i++)
            {
                var place = TownMap.Places[i];
                if (isNight && place.DayOnly)
                {
                    continue;
                }

                var color = place.Kind == MapPlaceKind.Folk ? k_Folk
                    : place.Kind == MapPlaceKind.Police ? k_Police
                    : place.Kind == MapPlaceKind.Landmark ? k_Landmark
                    : place.Kind == MapPlaceKind.Lot ? k_Booth
                    : factory != null && isNight && factory.DemandLeft(place.DropOffIndex) > 0 ? k_Wants : k_Full;
                var size = place.Kind == MapPlaceKind.DropOff ? 12f : 10f;
                if (s_Nav.Selected == i)
                {
                    DrawDot(area, new Vector3(place.X, 0f, place.Z), size + 6f, k_Picked, null);
                }

                DrawDot(area, new Vector3(place.X, 0f, place.Z), size, color, place.Name);
            }

            var posters = LotSetupNetwork.Current != null ? LotSetupNetwork.Current.Posters : null;
            if (posters != null)
            {
                for (var i = 0; i < LotSpots.PosterSpots.Length; i++)
                {
                    DrawDot(area, LotSpots.PosterSpots[i], 8f, posters.IsHung(i) ? k_PosterHung : k_PosterFree, null);
                }
            }

            s_PlayerPoints.Clear();
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player == null)
                {
                    continue;
                }

                var position = player.transform.position;
                s_PlayerPoints.Add(new PlanePoint(position.x, position.z));
                var slot = Mathf.Clamp(player.Slot, 0, k_PlayerColors.Length - 1);
                if (player.IsOwner)
                {
                    DrawDot(area, position, 16f, Color.white, null);
                }

                DrawDot(area, position, 11f, k_PlayerColors[slot], player.IsOwner ? "You" : player.DisplayName);
            }

            // The bear is only on the map while someone can see it (TM-2), never from afar.
            var police = PoliceNetwork.Current;
            if (police != null && police.BearActive &&
                MapVisibility.BearVisible(police.BearPosition, s_PlayerPoints, MapTuning.BearVisibleRange))
            {
                DrawDot(area, new Vector3(police.BearPosition.X, 0f, police.BearPosition.Z), 14f, k_Bear, "Police bear");
            }

            GUI.color = previousColor;
            HandleTap(area, isNight);
            DrawLegend(factory, isNight);
        }

        static void DrawLegend(BackRoomFactory factory, bool isNight)
        {
            GUILayout.Space(6f);
            GUILayout.Label("Buyers", UiTheme.Heading);
            for (var i = 0; i < CustomerDefinition.All.Count; i++)
            {
                var customer = CustomerDefinition.All[i];
                string status;
                if (!isNight)
                {
                    status = "opens tonight";
                }
                else if (factory == null)
                {
                    status = "unknown";
                }
                else
                {
                    var left = factory.DemandLeft(i);
                    status = left > 0 ? $"wants {left} more packs" : "has had enough tonight";
                }

                var place = System.Array.Find(TownMap.Places, p => p.DropOffIndex == i);
                GUILayout.Label($"{place.Name} · {place.Hint} — {customer.Wish} · {status}", UiTheme.Small);
            }

            GUILayout.Label("Tap a place on the map to set a waypoint; tap it again to clear it. Small pale dots are poster boards (green when hung). The dots are the players. The police bear only shows up when one of you is close to it.", UiTheme.Small);
        }

        static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        // A box of width x depth metres centred on a world position (x, z).
        static void DrawRect(Rect area, float x, float z, float width, float depth, Color color)
        {
            var middle = s_Map.Project(x, z);
            var w = s_Map.ScaleX(width) * area.width;
            var h = s_Map.ScaleY(depth) * area.height;
            Fill(new Rect(area.x + middle.X * area.width - w * 0.5f, area.y + middle.Y * area.height - h * 0.5f, w, h), color);
        }

        // The Danube between the quay edge and the far bank.
        static void DrawRiver(Rect area)
        {
            var west = s_Map.Project(BrailaTownLayout.QuayEdgeX, BrailaTownLayout.AreaMaxZ);
            var east = s_Map.Project(BrailaFarBackdrop.FarBankX, BrailaTownLayout.AreaMaxZ);
            var left = area.x + west.X * area.width;
            var width = (east.X - west.X) * area.width;
            Fill(new Rect(left, area.y, width, area.height), k_Water);
            GUI.color = Color.white;
            GUI.Label(new Rect(left + width * 0.5f - 36f, area.y + area.height * 0.5f - 9f, 72f, 18f), "Danube", Centered);
        }

        // Fields, groves, farm yards, the road in, the wooded edge bands (open at the road block) and the road block itself.
        static void DrawCountryside(Rect area)
        {
            s_Country ??= BrailaCountryside.Generate();
            s_Yards ??= BrailaCountryside.FarmYards();
            foreach (var field in s_Country.Fields)
            {
                var r = field.Rect;
                DrawRect(area, (r.MinX + r.MaxX) * 0.5f, (r.MinZ + r.MaxZ) * 0.5f, r.MaxX - r.MinX, r.MaxZ - r.MinZ, k_Field);
            }

            foreach (var forest in s_Country.Forests)
            {
                DrawDot(area, new Vector3(forest.X, 0f, forest.Z), s_Map.ScaleX(forest.Radius * 2f) * area.width, k_Grove, null);
            }

            foreach (var yard in s_Yards)
            {
                DrawRect(area, (yard.MinX + yard.MaxX) * 0.5f, (yard.MinZ + yard.MaxZ) * 0.5f, yard.MaxX - yard.MinX, yard.MaxZ - yard.MinZ, k_Yard);
            }

            var roadLength = BrailaTownLayout.MinZ - BrailaTownLayout.AreaMinZ;
            DrawRect(area, BrailaTownLayout.RoadInX, BrailaTownLayout.AreaMinZ + roadLength * 0.5f, BrailaTownLayout.RoadInHalfWidth * 2f, roadLength, k_Street);

            const float band = 55f;
            var width = BrailaTownLayout.AreaMaxX - BrailaTownLayout.AreaMinX;
            var depth = BrailaTownLayout.AreaMaxZ - BrailaTownLayout.AreaMinZ;
            DrawRect(area, BrailaTownLayout.AreaMinX + band * 0.5f, BrailaTownLayout.AreaMinZ + depth * 0.5f, band, depth, k_Ridge);
            DrawRect(area, BrailaTownLayout.AreaMinX + width * 0.5f, BrailaTownLayout.AreaMaxZ - band * 0.5f, width, band, k_Ridge);
            DrawRect(area, BrailaTownLayout.AreaMaxX - band * 0.5f, BrailaTownLayout.AreaMinZ + depth * 0.5f, band, depth, k_Ridge);
            var west = BrailaCountryside.RoadGapMinX - BrailaTownLayout.AreaMinX;
            var east = BrailaTownLayout.QuayEdgeX - BrailaCountryside.RoadGapMaxX;
            DrawRect(area, BrailaTownLayout.AreaMinX + west * 0.5f, BrailaTownLayout.AreaMinZ + band * 0.5f, west, band, k_Ridge);
            DrawRect(area, BrailaCountryside.RoadGapMaxX + east * 0.5f, BrailaTownLayout.AreaMinZ + band * 0.5f, east, band, k_Ridge);
            DrawRect(area, BrailaTownLayout.RoadInX, BrailaCountryside.RoadBlockZ, BrailaCountryside.RoadGapMaxX - BrailaCountryside.RoadGapMinX, 6f, k_RoadBlock);
        }

        // A tap on the map sends the waypoint to the nearest marker, or clears it when that marker is already picked.
        static void HandleTap(Rect area, bool isNight)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !area.Contains(e.mousePosition))
            {
                return;
            }

            var pick = TownMap.Pick(s_Map, (e.mousePosition.x - area.x) / area.width, (e.mousePosition.y - area.y) / area.height, isNight);
            if (pick >= 0)
            {
                s_Nav.Tap(pick);
                UiTheme.PlayConfirm();
                e.Use();
            }
        }

        /// <summary>Draws the waypoint to the tapped place (even with the phone away) and clears it on arrival. Call from OnGUI.</summary>
        public static void DrawWaypoint()
        {
            if (s_Nav.Selected < 0)
            {
                return;
            }

            var cycle = DayNightCycle.Current;
            if (s_Nav.ClearIfGoneHome(cycle != null && cycle.IsRunning && cycle.State.IsNight))
            {
                return;
            }

            var player = FirstPersonPlayer.Local;
            if (player != null && s_Nav.UpdateReached(player.transform.position.x, player.transform.position.z))
            {
                return;
            }

            var place = TownMap.Places[s_Nav.Selected];
            UiTheme.Apply();
            UiTheme.BeginScaled();
            MissionHud.Waypoint("map", new Vector3(place.X, 3f, place.Z));
        }

        static void DrawDot(Rect area, Vector3 position, float size, Color color, string label)
        {
            var point = s_Map.Project(position.x, position.z);
            var rect = new Rect(area.x + point.X * area.width - size * 0.5f, area.y + point.Y * area.height - size * 0.5f, size, size);
            GUI.color = color;
            GUI.DrawTexture(rect, UiTheme.SoftDot);
            if (!string.IsNullOrEmpty(label))
            {
                GUI.color = Color.white;
                if (point.X > 0.8f)
                {
                    GUI.Label(new Rect(rect.xMin - 111f, rect.center.y - 9f, 110f, 18f), label, SideLeft);
                }
                else
                {
                    GUI.Label(new Rect(rect.xMax + 1f, rect.center.y - 9f, 110f, 18f), label, Side);
                }
            }
        }
    }
}
