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
    /// The map renderer and its mouse handling, used by the full-screen map (M, #497) and the phone's map page (#492).
    /// Top-down IMGUI of the whole play area: water, fields, groves, farms, streets (also the radial arcs), squares, the lot,
    /// the named places, players with their facing and the police bear while someone can see it. The mouse wheel zooms,
    /// a drag pans, a click on a place sets the waypoint to it, a click on bare ground drops or removes a pin, a right click
    /// sets (or clears) a free waypoint. Labels are picked by <see cref="MapLabels"/> so they never pile up or run off the panel.
    /// Reads the world locally and changes nothing but <see cref="MapState"/>.
    /// </summary>
    public sealed class TownMapPanel
    {
        const float k_ClickRadiusPixels = 14f;
        const float k_DragPixels = 4f;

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
        static readonly Color k_Field = new Color(0.42f, 0.38f, 0.22f, 1f);
        static readonly Color k_Grove = new Color(0.22f, 0.34f, 0.20f, 0.9f);
        static readonly Color k_Yard = new Color(0.44f, 0.36f, 0.27f, 1f);
        static readonly Color k_RoadBlock = new Color(0.85f, 0.25f, 0.20f, 1f);
        static readonly Color k_Street = new Color(0.50f, 0.47f, 0.42f, 1f);
        static readonly Color k_Water = new Color(0.20f, 0.36f, 0.48f, 1f);
        static readonly Color k_Square = new Color(0.40f, 0.37f, 0.31f, 1f);
        static readonly Color k_Landmark = new Color(0.82f, 0.70f, 0.55f, 1f);
        static readonly Color k_Police = new Color(0.45f, 0.55f, 0.95f, 1f);
        static readonly Color k_District = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color k_Picked = new Color(0.98f, 0.90f, 0.30f, 1f);
        static readonly Color k_Booth = new Color(0.90f, 0.78f, 0.35f, 1f);
        static readonly Color k_Folk = new Color(0.70f, 0.85f, 0.95f, 1f);
        static readonly Color k_PosterFree = new Color(0.95f, 0.95f, 0.85f, 0.9f);
        static readonly Color k_PosterHung = new Color(0.45f, 0.75f, 0.45f, 0.9f);
        static readonly Color k_Pin = new Color(0.95f, 0.30f, 0.55f, 1f);

        static readonly Color[] k_PlayerColors =
        {
            new Color(0.40f, 0.75f, 1.00f), new Color(0.55f, 0.90f, 0.45f),
            new Color(0.95f, 0.45f, 0.85f), new Color(0.95f, 0.95f, 0.40f),
        };

        // The countryside as the rules lay it out, made once (it is deterministic), so drawing never allocates.
        static CountrysideContent s_Country;
        static List<TownRect> s_Yards;
        static GUIStyle s_Label;
        static GUIStyle s_Centered;

        readonly MapView m_View = new MapView(MapTuning.MinX, MapTuning.MaxX, MapTuning.MinZ, MapTuning.MaxZ);
        readonly float m_MetresAcross;
        readonly List<MapLabelBox> m_Boxes = new List<MapLabelBox>();
        readonly List<string> m_Texts = new List<string>();
        readonly List<Color> m_Colors = new List<Color>();
        readonly List<bool> m_Centre = new List<bool>();
        readonly Dictionary<string, float> m_Widths = new Dictionary<string, float>();
        readonly List<PlanePoint> m_PlayerPoints = new List<PlanePoint>();
        bool[] m_Visible = new bool[64];
        bool m_Placed;
        bool m_Down;
        bool m_Dragging;
        Vector2 m_DownAt;
        Vector2 m_Last;

        /// <param name="metresAcross">How many metres the panel's width shows when it centres on the player.</param>
        public TownMapPanel(float metresAcross)
        {
            m_MetresAcross = metresAcross;
        }

        static GUIStyle LabelStyle => s_Label ??= new GUIStyle(UiTheme.Small) { wordWrap = false, alignment = TextAnchor.MiddleLeft };

        static GUIStyle CenteredStyle => s_Centered ??= new GUIStyle(UiTheme.Small) { wordWrap = false, alignment = TextAnchor.MiddleCenter };

        /// <summary>Next draw starts on the player again.</summary>
        public void Reset() => m_Placed = false;

        public void CentreOnPlayer()
        {
            var player = FirstPersonPlayer.Local;
            var at = player != null ? player.transform.position : ShowArena.RingCenter;
            m_View.CentreOn(at.x, at.z, m_MetresAcross);
        }

        public void FitAll() => m_View.FitAll();

        /// <summary>Draws the map into <paramref name="area"/> (call from OnGUI after BeginScaled) and handles the mouse.</summary>
        public void Draw(Rect area)
        {
            if (area.width < 16f || area.height < 16f)
            {
                return;
            }

            m_View.Resize(area.width, area.height);
            if (!m_Placed)
            {
                m_Placed = true;
                CentreOnPlayer();
            }

            var cycle = DayNightCycle.Current;
            var isNight = cycle != null && cycle.IsRunning && cycle.State.IsNight;
            HandleMouse(area, isNight);
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            var previousColor = GUI.color;
            GUI.BeginClip(area);
            m_Boxes.Clear();
            m_Texts.Clear();
            m_Colors.Clear();
            m_Centre.Clear();
            DrawWorld(isNight);
            DrawLabels();
            GUI.EndClip();
            GUI.color = previousColor;
            LoadingPosterArt.Frame(area, 2f, new Color(1f, 1f, 1f, 0.35f));
        }

        /// <summary>Three buttons that belong under the map: centre on you, the whole town, clear pins.</summary>
        public void DrawToolbar(Rect row)
        {
            var w = (row.width - 12f) / 3f;
            if (UiTheme.Button(new Rect(row.x, row.y, w, row.height), "Centre on me"))
            {
                CentreOnPlayer();
            }

            if (UiTheme.Button(new Rect(row.x + w + 6f, row.y, w, row.height), "Whole town"))
            {
                FitAll();
            }

            if (UiTheme.Button(new Rect(row.x + (w + 6f) * 2f, row.y, w, row.height), "Clear pins"))
            {
                MapState.Pins.Clear();
            }
        }

        void HandleMouse(Rect area, bool isNight)
        {
            var e = Event.current;
            var inside = area.Contains(e.mousePosition);
            switch (e.type)
            {
                case EventType.ScrollWheel when inside:
                    var l = e.mousePosition - area.position;
                    m_View.ZoomAt(l.x, l.y, e.delta.y < 0f ? 1.25f : 0.8f);
                    e.Use();
                    break;
                case EventType.MouseDown when inside && e.button == 0:
                    m_Down = true;
                    m_Dragging = false;
                    m_DownAt = m_Last = e.mousePosition;
                    e.Use();
                    break;
                case EventType.MouseDown when inside && e.button == 1:
                    RightClick(e.mousePosition - area.position, isNight);
                    e.Use();
                    break;
                case EventType.MouseDrag when m_Down:
                    if (!m_Dragging && (e.mousePosition - m_DownAt).magnitude > k_DragPixels)
                    {
                        m_Dragging = true;
                    }

                    if (m_Dragging)
                    {
                        m_View.Pan(e.mousePosition.x - m_Last.x, e.mousePosition.y - m_Last.y);
                    }

                    m_Last = e.mousePosition;
                    e.Use();
                    break;
                case EventType.MouseUp when m_Down && e.button == 0:
                    if (!m_Dragging && inside)
                    {
                        LeftClick(e.mousePosition - area.position, isNight);
                    }

                    m_Down = false;
                    e.Use();
                    break;
            }
        }

        void LeftClick(Vector2 local, bool isNight)
        {
            var x = m_View.ToWorldX(local.x);
            var z = m_View.ToWorldZ(local.y);
            var radius = k_ClickRadiusPixels / m_View.Scale;
            var place = TownMap.PickNear(x, z, radius, isNight);
            if (place >= 0)
            {
                MapState.Nav.Tap(place);
                UiTheme.PlayConfirm();
            }
            else if (m_View.Contains(x, z) && MapState.Pins.Toggle(x, z, radius))
            {
                UiTheme.PlayClick();
            }
        }

        void RightClick(Vector2 local, bool isNight)
        {
            var x = m_View.ToWorldX(local.x);
            var z = m_View.ToWorldZ(local.y);
            var radius = k_ClickRadiusPixels / m_View.Scale;
            var place = TownMap.PickNear(x, z, radius, isNight);
            var nav = MapState.Nav;
            if (place >= 0)
            {
                nav.Tap(place);
            }
            else if (nav.HasTarget && nav.Selected < 0 && (nav.TargetX - x) * (nav.TargetX - x) + (nav.TargetZ - z) * (nav.TargetZ - z) <= radius * radius)
            {
                nav.Clear();
            }
            else if (m_View.Contains(x, z))
            {
                nav.SetPoint(x, z);
            }

            UiTheme.PlayConfirm();
        }

        void DrawWorld(bool isNight)
        {
            var width = m_View.ViewWidth;
            var height = m_View.ViewHeight;
            Fill(new Rect(0f, 0f, width, height), k_Ground);

            foreach (var body in BrailaWater.Bodies)
            {
                var r = body.Rect;
                Box(r.MinX, r.MaxX, r.MinZ, r.MaxZ, k_Water);
            }

            AddLabel("Danube", 234f, 100f, 0f, MapLabels.PriorityDistrict + 1, new Color(1f, 1f, 1f, 0.6f), true);

            s_Country ??= BrailaCountryside.Generate();
            s_Yards ??= BrailaCountryside.FarmYards();
            foreach (var field in s_Country.Fields)
            {
                Box(field.Rect.MinX, field.Rect.MaxX, field.Rect.MinZ, field.Rect.MaxZ, k_Field);
            }

            foreach (var forest in s_Country.Forests)
            {
                Dot(forest.X, forest.Z, forest.Radius * 2f * m_View.Scale, k_Grove);
            }

            foreach (var yard in s_Yards)
            {
                Box(yard.MinX, yard.MaxX, yard.MinZ, yard.MaxZ, k_Yard);
            }

            var roadLength = BrailaTownLayout.MinZ - BrailaTownLayout.AreaMinZ;
            Box(BrailaTownLayout.RoadInX - BrailaTownLayout.RoadInHalfWidth, BrailaTownLayout.RoadInX + BrailaTownLayout.RoadInHalfWidth,
                BrailaTownLayout.AreaMinZ, BrailaTownLayout.AreaMinZ + roadLength, k_Street);
            Box(BrailaCountryside.RoadGapMinX, BrailaCountryside.RoadGapMaxX, BrailaCountryside.RoadBlockZ - 3f, BrailaCountryside.RoadBlockZ + 3f, k_RoadBlock);

            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.IsAxisAligned)
                {
                    var r = BrailaTownBlocks.StreetRect(street);
                    Box(r.MinX, r.MaxX, r.MinZ, r.MaxZ, k_Street);
                }
                else
                {
                    DrawCurved(street);
                }
            }

            DrawCurved(BrailaTownLayout.PortSquare);
            foreach (var square in BrailaTownLayout.Squares)
            {
                Box(square[0], square[2], square[1], square[3], k_Square);
            }

            if (m_View.Scale <= MapLabels.DistrictMaxScale)
            {
                foreach (var district in TownMap.Districts)
                {
                    AddLabel(district.Name, district.X, district.Z, 0f, MapLabels.PriorityDistrict, k_District, true);
                }
            }

            Centred(ShowArena.RingCenter.x, ShowArena.RingCenter.z, 9f, 9f, k_Tent);
            Centred(ShowArena.PrepRoomCenter.x, ShowArena.PrepRoomCenter.z, ShowArena.PrepRoomSize.x, ShowArena.PrepRoomSize.z, k_PrepRoom);
            Centred(BackRoomLevel.Center.x, BackRoomLevel.Center.z, k_BackRoomHalfWidth * 2f, k_BackRoomNorthZ - k_BackRoomSouthZ, k_BackRoom);
            Marker(ShowArena.TicketBoothSpot.x, ShowArena.TicketBoothSpot.z, 6f, k_Booth);

            var truck = TruckController.Current;
            if (truck != null)
            {
                var p = truck.transform.position;
                Centred(p.x, p.z, 2.6f, 5.5f, k_Truck);
                Marker(p.x, p.z, 7f, k_Truck);
                AddLabel("Truck", p.x, p.z, 7f, 95, Color.white, false);
            }

            var factory = BackRoomNetwork.Current != null ? BackRoomNetwork.Current.Factory : null;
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
                if (MapState.Nav.Selected == i)
                {
                    Marker(place.X, place.Z, size + 6f, k_Picked);
                }

                Marker(place.X, place.Z, size, color);
                if (m_View.Scale >= MapLabels.MinScaleFor(place.Kind) || MapState.Nav.Selected == i)
                {
                    AddLabel(place.Name, place.X, place.Z, size, MapState.Nav.Selected == i ? 98 : MapLabels.PriorityFor(place.Kind), Color.white, false);
                }
            }

            var posters = LotSetupNetwork.Current != null ? LotSetupNetwork.Current.Posters : null;
            if (posters != null)
            {
                for (var i = 0; i < LotSpots.PosterSpots.Length; i++)
                {
                    Marker(LotSpots.PosterSpots[i].x, LotSpots.PosterSpots[i].z, 8f, posters.IsHung(i) ? k_PosterHung : k_PosterFree);
                }
            }

            var nav = MapState.Nav;
            if (nav.HasTarget && nav.Selected < 0)
            {
                Marker(nav.TargetX, nav.TargetZ, 20f, k_Picked);
                Marker(nav.TargetX, nav.TargetZ, 9f, k_Ground);
                AddLabel("Waypoint", nav.TargetX, nav.TargetZ, 20f, 98, k_Picked, false);
            }

            for (var i = 0; i < MapState.Pins.Count; i++)
            {
                Marker(MapState.Pins.X(i), MapState.Pins.Z(i), 16f, Color.white);
                Marker(MapState.Pins.X(i), MapState.Pins.Z(i), 11f, k_Pin);
            }

            m_PlayerPoints.Clear();
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player == null)
                {
                    continue;
                }

                var position = player.transform.position;
                m_PlayerPoints.Add(new PlanePoint(position.x, position.z));
                var color = k_PlayerColors[Mathf.Clamp(player.Slot, 0, k_PlayerColors.Length - 1)];
                var centre = new Vector2(m_View.ToScreenX(position.x), m_View.ToScreenY(position.z));
                // The facing: a bar from the dot, turned by the yaw (north is up, so the yaw is the clockwise angle).
                var previous = LoadingPosterArt.PushTransform(centre, player.transform.eulerAngles.y);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(centre.x - 2.5f, centre.y - 20f, 5f, 16f), Texture2D.whiteTexture);
                GUI.matrix = previous;
                if (player.IsOwner)
                {
                    Marker(position.x, position.z, 18f, Color.white);
                }

                Marker(position.x, position.z, 12f, color);
                AddLabel(player.IsOwner ? "You" : player.DisplayName, position.x, position.z, 12f, player.IsOwner ? MapLabels.PriorityYou : 90, Color.white, false);
            }

            // The bear is only on the map while someone can see it (TM-2), never from afar.
            var police = PoliceNetwork.Current;
            if (police != null && police.BearActive &&
                MapVisibility.BearVisible(police.BearPosition, m_PlayerPoints, MapTuning.BearVisibleRange))
            {
                Marker(police.BearPosition.X, police.BearPosition.Z, 14f, k_Bear);
                AddLabel("Police bear", police.BearPosition.X, police.BearPosition.Z, 14f, 99, Color.white, false);
            }
        }

        // Rings and radials of the old centre (#461): squares of the street's width along the centre line, close enough to read as a curve.
        void DrawCurved(StreetSegment street)
        {
            var step = Mathf.Clamp(street.Width * 0.6f, 3f, 8f);
            for (var d = 0f; d < street.Length + step * 0.5f; d += step)
            {
                var p = street.At(d);
                Centred(p.X, p.Z, street.Width, street.Width, k_Street);
            }
        }

        void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        void Box(float minX, float maxX, float minZ, float maxZ, Color color)
        {
            var left = m_View.ToScreenX(minX);
            var right = m_View.ToScreenX(maxX);
            var top = m_View.ToScreenY(maxZ);
            var bottom = m_View.ToScreenY(minZ);
            if (right < 0f || bottom < 0f || left > m_View.ViewWidth || top > m_View.ViewHeight)
            {
                return;
            }

            Fill(new Rect(left, top, Mathf.Max(right - left, 1f), Mathf.Max(bottom - top, 1f)), color);
        }

        void Centred(float x, float z, float width, float depth, Color color) =>
            Box(x - width * 0.5f, x + width * 0.5f, z - depth * 0.5f, z + depth * 0.5f, color);

        // A soft dot of a fixed size in pixels (or, for groves, a size already in pixels).
        void Marker(float x, float z, float size, Color color) => Dot(x, z, size, color);

        void Dot(float x, float z, float size, Color color)
        {
            var px = m_View.ToScreenX(x);
            var py = m_View.ToScreenY(z);
            if (px < -size || py < -size || px > m_View.ViewWidth + size || py > m_View.ViewHeight + size)
            {
                return;
            }

            GUI.color = color;
            GUI.DrawTexture(new Rect(px - size * 0.5f, py - size * 0.5f, size, size), UiTheme.SoftDot);
        }

        void AddLabel(string text, float x, float z, float dotSize, int priority, Color color, bool centred)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            var px = m_View.ToScreenX(x);
            var py = m_View.ToScreenY(z);
            if (!m_Widths.TryGetValue(text, out var w))
            {
                w = LabelStyle.CalcSize(new GUIContent(text)).x + 4f;
                m_Widths[text] = w;
            }

            const float h = 18f;
            var left = centred ? px - w * 0.5f : px + dotSize * 0.5f + 2f;
            m_Boxes.Add(new MapLabelBox(left, py - h * 0.5f, w, h, priority));
            m_Texts.Add(text);
            m_Colors.Add(color);
            m_Centre.Add(centred);
        }

        void DrawLabels()
        {
            if (m_Visible.Length < m_Boxes.Count)
            {
                m_Visible = new bool[m_Boxes.Count * 2];
            }

            MapLabels.Pick(m_Boxes, m_View.ViewWidth, m_View.ViewHeight, m_Visible);
            for (var i = 0; i < m_Boxes.Count; i++)
            {
                if (!m_Visible[i])
                {
                    continue;
                }

                var b = m_Boxes[i];
                GUI.color = m_Colors[i];
                GUI.Label(new Rect(b.Left, b.Top, b.Width, b.Height), m_Texts[i], m_Centre[i] ? CenteredStyle : LabelStyle);
            }
        }
    }
}
