using System.Collections.Generic;
using CircusGame.DayNight;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Lot;
using CircusGame.Police;
using CircusGame.Show;
using CircusGame.Townsfolk;
using CircusGame.Vehicles;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The "Kort" page of the phone (#85, TM-1, TM-2): a simple top-down map of Braila's yard in IMGUI with the tent, the back
    /// room, the truck, the drop-off points (and whether they still want packs tonight) and every player as a coloured dot.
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

        static readonly string[] k_DropOffNames = { "Bakery", "Church", "Bridge" };
        static readonly Color k_Booth = new Color(0.90f, 0.78f, 0.35f, 1f);
        static readonly Color k_Folk = new Color(0.70f, 0.85f, 0.95f, 1f);
        static readonly Color k_PosterFree = new Color(0.95f, 0.95f, 0.85f, 0.9f);
        static readonly Color k_PosterHung = new Color(0.45f, 0.75f, 0.45f, 0.9f);

        // Labels never wrap: a one-line label centred on its block or placed beside its dot.
        static GUIStyle s_Centered;
        static GUIStyle s_Side;

        static GUIStyle Centered => s_Centered ??= new GUIStyle(UiTheme.Small) { wordWrap = false, alignment = TextAnchor.MiddleCenter };

        static GUIStyle Side => s_Side ??= new GUIStyle(UiTheme.Small) { wordWrap = false, alignment = TextAnchor.MiddleLeft };

        static string ShortName(Townsperson npc)
        {
            switch (npc)
            {
                case Townsperson.Fisherman: return "Vasile";
                case Townsperson.Baker: return "Rodica";
                default: return "Petru";
            }
        }

        public void Draw()
        {
            var area = GUILayoutUtility.GetRect(k_MapSize, k_MapSize, GUILayout.ExpandWidth(false));
            var previousColor = GUI.color;

            Fill(area, k_Ground);
            DrawBlock(area, new Vector3(ShowArena.RingCenter.x, 0f, ShowArena.RingCenter.z), 9f, 9f, k_Tent, "Tent");
            DrawBlock(area, ShowArena.PrepRoomCenter, ShowArena.PrepRoomSize.x, ShowArena.PrepRoomSize.z, k_PrepRoom, "Prep");
            DrawBlock(area, BackRoomLevel.Center, k_BackRoomHalfWidth * 2f, k_BackRoomNorthZ - k_BackRoomSouthZ, k_BackRoom, "Caravan");

            DrawDot(area, ShowArena.TicketBoothSpot, 12f, k_Booth, "Tickets");

            var truck = TruckController.Current;
            if (truck != null)
            {
                var position = truck.transform.position;
                DrawBlock(area, position, 2.6f, 5.5f, k_Truck, "Truck");
            }

            var factory = BackRoomNetwork.Current != null ? BackRoomNetwork.Current.Factory : null;
            var cycle = DayNightCycle.Current;
            var isNight = cycle != null && cycle.IsRunning && cycle.State.IsNight;
            for (var i = 0; i < CustomerDefinition.All.Count && i < DropOffLevel.Spots.Count; i++)
            {
                var wants = isNight && factory != null && factory.DemandLeft(i) > 0;
                var name = i < k_DropOffNames.Length ? k_DropOffNames[i] : "Buyer";
                DrawDot(area, DropOffLevel.Spots[i], 12f, wants ? k_Wants : k_Full, name);
            }

            // Townsfolk are home at night (see TownsfolkLevel), so they leave the map too.
            if (!isNight)
            {
                foreach (var npc in TownsfolkCatalog.All)
                {
                    DrawDot(area, new Vector3(TownsfolkCatalog.X(npc), 0f, TownsfolkCatalog.Z(npc)), 10f, k_Folk, ShortName(npc));
                }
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

                GUILayout.Label($"{customer.Name}: {customer.Wish} · {status}", UiTheme.Small);
            }

            GUILayout.Label("Small pale dots are poster boards (green when hung). The dots are the players. The police bear only shows up when one of you is close to it.", UiTheme.Small);
        }

        static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        // A box of width x depth metres centred on a world position.
        static void DrawBlock(Rect area, Vector3 center, float width, float depth, Color color, string label)
        {
            var middle = s_Map.Project(center.x, center.z);
            var w = s_Map.ScaleX(width) * area.width;
            var h = s_Map.ScaleY(depth) * area.height;
            var rect = new Rect(area.x + middle.X * area.width - w * 0.5f, area.y + middle.Y * area.height - h * 0.5f, w, h);
            Fill(rect, color);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.center.x - 60f, rect.center.y - 9f, 120f, 18f), label, Centered);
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
                GUI.Label(new Rect(rect.xMax + 1f, rect.center.y - 9f, 110f, 18f), label, Side);
            }
        }
    }
}
