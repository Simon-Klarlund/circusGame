using System.Collections.Generic;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The show ring for milestone 2, built in code in the Greybox scene (M2-5): an open big top with a ring,
    /// audience benches, a judges' table, a shared prep room with the tool racks, role signs and the start button.
    /// Every client builds the same static geometry; positions other code needs are exposed as constants.
    /// </summary>
    public static class ShowArena
    {
        public static readonly Vector3 RingCenter = new Vector3(0f, 0f, 12f);
        public const float RingRadius = 4.5f;

        /// <summary>Where the ladder should stand (the spotlight's spot).</summary>
        public static readonly Vector3 LadderSpot = RingCenter;
        public const float LadderSpotRadius = 2.5f;

        public static readonly Vector3 StartButton = new Vector3(0f, 0f, 4.5f);
        public static readonly Vector3 PerformerSign = new Vector3(-3.5f, 0f, 3.5f);
        public static readonly Vector3 JudgeSign = new Vector3(3.5f, 0f, 3.5f);

        /// <summary>The ticket booth, just outside the big top's entrance (LOT-6, SH-1), a few metres east of the entrance arch.</summary>
        public static readonly Vector3 TicketBoothSpot = RingCenter + new Vector3(Mathf.Cos(268f * Mathf.Deg2Rad), 0f, Mathf.Sin(268f * Mathf.Deg2Rad)) * 17f;

        public static readonly Vector3 PrepRoomCenter = new Vector3(-11.5f, 0f, 12f);
        public static readonly Vector3 PrepRoomSize = new Vector3(6f, 2.8f, 6f);
        public static readonly Vector3 LadderRack = new Vector3(-13.9f, 0f, 12f);
        public static readonly Vector3 CigaretteRack = new Vector3(-11.5f, 0f, 14.4f);

        /// <summary>The changing room corner's mirror (south-west corner of the prep room); E here opens the face paint and costume wardrobe (Q29, FP-4).</summary>
        public static readonly Vector3 ChangingMirror = PrepRoomCenter + new Vector3(-1.8f, 0f, -2.7f);

        public static readonly Vector3 PrepDoorOutside = new Vector3(-7.2f, 0f, 12f);

        /// <summary>Where Stefan waits backstage and where she stands in the ring.</summary>
        public static readonly Vector3 StefanBackstage = new Vector3(-10.5f, 0f, 10f);
        public static readonly Vector3 StefanRingSpot = RingCenter + new Vector3(-1.4f, 0f, 1.2f);

        public static readonly Vector3 JudgeTable = new Vector3(8.5f, 0f, 7.5f);

        /// <summary>The middle of the audience benches; performers bow towards it.</summary>
        public static readonly Vector3 AudienceCenter = RingCenter + new Vector3(0f, 0f, 6.5f);

        public static readonly Vector3[] PrepRoomSpawns =
        {
            new Vector3(-11f, 0.05f, 11f),
            new Vector3(-11f, 0.05f, 13f),
        };

        /// <summary>A seat behind the judges' table (0 to 3), facing the ring.</summary>
        public static Vector3 JudgeSeat(int index)
        {
            var forward = RingCenter - JudgeTable;
            forward.y = 0f;
            forward.Normalize();
            var right = new Vector3(forward.z, 0f, -forward.x);
            return JudgeTable - forward * 1.1f + right * (-1.5f + (index % 4) * 1.0f) + Vector3.up * 0.05f;
        }

        /// <summary>Yaw in degrees that looks from a point towards the ring centre.</summary>
        public static float YawTowardsRing(Vector3 from)
        {
            var direction = RingCenter - from;
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        static readonly Color k_Sawdust = new Color(0.80f, 0.68f, 0.48f);
        static readonly Color k_Curb = new Color(0.78f, 0.30f, 0.26f);
        static readonly Color k_CurbAlt = new Color(0.93f, 0.88f, 0.78f);
        static readonly Color k_Pole = new Color(0.70f, 0.70f, 0.68f);
        static readonly Color k_Bench = new Color(0.55f, 0.42f, 0.30f);
        static readonly Color k_Wall = new Color(0.46f, 0.44f, 0.48f);
        static readonly Color k_Table = new Color(0.45f, 0.32f, 0.22f);
        static readonly Color k_Button = new Color(0.85f, 0.15f, 0.15f);
        static readonly Color k_PerformerPad = new Color(0.90f, 0.62f, 0.20f);
        static readonly Color k_JudgePad = new Color(0.30f, 0.50f, 0.80f);
        static readonly Color k_Beer = new Color(0.55f, 0.33f, 0.10f);
        static readonly Color k_Tomato = new Color(0.85f, 0.18f, 0.12f);
        static readonly Color k_MirrorGlass = new Color(0.72f, 0.85f, 0.90f);
        static readonly Color k_Pack = new Color(0.92f, 0.92f, 0.88f);

        /// <summary>Seat positions for the grey audience capsules, filled by <see cref="Build"/>.</summary>
        public static readonly List<Vector3> AudienceSeats = new List<Vector3>();

        public static GameObject Build(Material baseMaterial)
        {
            var palette = new GreyboxLevel.Palette(baseMaterial);
            var root = new GameObject("Show Arena");
            AudienceSeats.Clear();

            BuildRing(root, palette);
            BuildBigTop(root, palette);
            BuildBenches(root, palette);
            BuildJudgeTable(root, palette);
            BuildPrepRoom(root, palette);
            BuildLobbyProps(root, palette);
            BuildTicketBooth(root, palette);

            return root;
        }

        /// <summary>True when the point is inside the prep room's walls.</summary>
        public static bool IsInPrepRoom(Vector3 position)
        {
            var local = position - PrepRoomCenter;
            return Mathf.Abs(local.x) < PrepRoomSize.x * 0.5f && Mathf.Abs(local.z) < PrepRoomSize.z * 0.5f && local.y < PrepRoomSize.y;
        }

        public static bool IsInRing(Vector3 position)
        {
            var flat = position - RingCenter;
            flat.y = 0f;
            return flat.magnitude <= RingRadius + 0.5f;
        }

        static void BuildRing(GameObject root, GreyboxLevel.Palette palette)
        {
            GreyboxLevel.Cylinder(root, "Ring floor", RingCenter + new Vector3(0f, 0.02f, 0f),
                new Vector3(RingRadius * 2f, 0.02f, RingRadius * 2f), palette.Get(k_Sawdust));

            const int segments = 24;
            for (var i = 0; i < segments; i++)
            {
                var angle = (i + 0.5f) / segments * Mathf.PI * 2f;

                // Leave gaps for the entrance (south) and the prep room door (west).
                var degrees = angle * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(degrees, 270f)) < 12f || Mathf.Abs(Mathf.DeltaAngle(degrees, 180f)) < 12f)
                {
                    continue;
                }

                var position = RingCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (RingRadius + 0.2f);
                var curb = GreyboxLevel.Box(root, $"Curb {i}", position + Vector3.up * 0.15f,
                    new Vector3(0.35f, 0.3f, RingRadius * 2f * Mathf.PI / segments), palette.Get(i % 2 == 0 ? k_Curb : k_CurbAlt));
                curb.transform.localRotation = Quaternion.Euler(0f, -degrees, 0f);
            }
        }

        static void BuildBigTop(GameObject root, GreyboxLevel.Palette palette)
        {
            const int poles = 12;
            var crown = RingCenter + new Vector3(0f, 9.6f, 0f);
            for (var i = 0; i < poles; i++)
            {
                var degrees = i * 360f / poles;

                var angle = degrees * Mathf.Deg2Rad;
                var position = RingCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 14f;

                // No poles inside the prep room or the night back room (north of z = 19).
                if (Mathf.Abs(Mathf.DeltaAngle(degrees, 180f)) < 20f || position.z > 19f)
                {
                    continue;
                }
                GreyboxLevel.Cylinder(root, $"Tent pole {i}", position + Vector3.up * 4.5f, new Vector3(0.3f, 4.5f, 0.3f),
                    palette.Get(k_Pole));
                GreyboxLevel.Box(root, $"Tent flag {i}", position + Vector3.up * 9.2f, new Vector3(0.05f, 0.5f, 0.8f),
                    palette.Get(i % 2 == 0 ? k_Curb : k_CurbAlt));
                Rope(root, $"Tent rope {i}", position + Vector3.up * 8.9f, crown, palette.Get(k_Pole));
            }

            // The centre mast used to hang alone in mid-air above the ring (playtest: "floating poles"). It can't
            // reach the ground because the act happens there, so it now hangs from ropes running to every pole.
            var mast = GreyboxLevel.Cylinder(root, "Centre crown", crown, new Vector3(0.5f, 0.15f, 0.5f), palette.Get(k_Pole));
            Object.DestroyImmediate(mast.GetComponent<Collider>());
        }

        static void Rope(GameObject root, string name, Vector3 from, Vector3 to, Material material)
        {
            var rope = GreyboxLevel.Box(root, name, (from + to) * 0.5f, new Vector3(0.05f, 0.05f, Vector3.Distance(from, to)), material);
            rope.transform.localRotation = Quaternion.LookRotation(to - from);

            // Looks only: nobody should be able to stand on a rope 9 m up.
            Object.DestroyImmediate(rope.GetComponent<Collider>());
        }

        static void BuildTicketBooth(GameObject root, GreyboxLevel.Palette palette)
        {
            // Every part's name starts with "Ticket booth", so the lot setup can hide it until it is unpacked (LOT-6).
            var wood = palette.Get(k_Bench);
            var spot = TicketBoothSpot;
            // A walk-in booth (#499): floor, back and east wall, a counter with a window toward the queue (south), and an open west
            // side as the door. Every part has a collider, so players stand inside and can't walk through the walls. The seller's place
            // is inside, behind the counter (PreShowSpots.TicketSeller).
            var dark = palette.Get(new Color(0.12f, 0.09f, 0.07f));
            GreyboxLevel.Box(root, "Ticket booth floor", spot + new Vector3(0f, 0.025f, 0f), new Vector3(2f, 0.05f, 1.8f), dark);
            GreyboxLevel.Box(root, "Ticket booth back wall", spot + new Vector3(0f, 1.1f, 0.85f), new Vector3(2.1f, 2.2f, 0.1f), wood);
            GreyboxLevel.Box(root, "Ticket booth east wall", spot + new Vector3(0.95f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 1.8f), wood);
            GreyboxLevel.Box(root, "Ticket booth counter", spot + new Vector3(0f, 0.5f, -0.85f), new Vector3(2.1f, 1f, 0.1f), wood);
            GreyboxLevel.Box(root, "Ticket booth window frame", spot + new Vector3(0f, 2f, -0.85f), new Vector3(2.1f, 0.4f, 0.1f), wood);
            GreyboxLevel.Box(root, "Ticket booth door beam", spot + new Vector3(-0.95f, 2.05f, 0f), new Vector3(0.1f, 0.3f, 1.8f), wood);
            GreyboxLevel.Box(root, "Ticket booth shelf", spot + new Vector3(0f, 1.03f, -1.0f), new Vector3(1.2f, 0.06f, 0.3f), palette.Get(k_CurbAlt));
            GreyboxLevel.Box(root, "Ticket booth roof", spot + Vector3.up * 2.35f, new Vector3(2.4f, 0.2f, 2.2f), palette.Get(k_Curb));
            GreyboxLevel.Box(root, "Ticket booth sign", spot + new Vector3(0f, 2.75f, -0.95f), new Vector3(1.5f, 0.5f, 0.08f), palette.Get(k_CurbAlt));
            var sign = Label(root, "TICKETS", spot + new Vector3(0f, 2.75f, -1.0f), 0.045f, Quaternion.identity);
            sign.color = new Color(0.55f, 0.1f, 0.08f);
            sign.gameObject.name = "Ticket booth label";
        }

        static void BuildBenches(GameObject root, GreyboxLevel.Palette palette)
        {
            // Three tiers in an arc on the north side, facing the ring.
            const float startDegrees = 35f;
            const float endDegrees = 145f;
            const int segments = 9;
            var bench = palette.Get(k_Bench);

            for (var tier = 0; tier < 3; tier++)
            {
                // Kept tight so the top tier ends before the night back room's south wall (z = 20).
                var radius = 5.7f + tier * 0.8f;
                var height = 0.45f + tier * 0.45f;
                for (var i = 0; i < segments; i++)
                {
                    var t = (i + 0.5f) / segments;
                    var degrees = Mathf.Lerp(startDegrees, endDegrees, t);
                    var angle = degrees * Mathf.Deg2Rad;
                    var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var position = RingCenter + direction * radius;
                    var length = radius * (endDegrees - startDegrees) * Mathf.Deg2Rad / segments + 0.05f;
                    var box = GreyboxLevel.Box(root, $"Bench {tier}-{i}", position + Vector3.up * (height * 0.5f),
                        new Vector3(0.8f, height, length), bench);
                    box.transform.localRotation = Quaternion.Euler(0f, -degrees, 0f);
                    AudienceSeats.Add(position + Vector3.up * height);
                }
            }
        }

        static void BuildJudgeTable(GameObject root, GreyboxLevel.Palette palette)
        {
            var table = new GameObject("Judges' table");
            table.transform.SetParent(root.transform, false);
            table.transform.localPosition = JudgeTable;
            var toRing = RingCenter - JudgeTable;
            table.transform.localRotation = Quaternion.LookRotation(new Vector3(toRing.x, 0f, toRing.z));

            GreyboxLevel.Box(table, "Top", new Vector3(0f, 0.85f, 0f), new Vector3(4f, 0.1f, 1f), palette.Get(k_Table));
            GreyboxLevel.Box(table, "Front", new Vector3(0f, 0.4f, 0.45f), new Vector3(4f, 0.8f, 0.08f), palette.Get(k_Table));

            for (var i = 0; i < 6; i++)
            {
                GreyboxLevel.Cylinder(table, $"Beer {i}", new Vector3(-1.6f + i * 0.18f, 1.05f, -0.2f), new Vector3(0.08f, 0.15f, 0.08f),
                    palette.Get(k_Beer));
            }

            for (var i = 0; i < 3; i++)
            {
                GreyboxLevel.Box(table, $"Tomato basket {i}", new Vector3(-0.4f + i * 0.9f, 0.98f, -0.1f), new Vector3(0.35f, 0.18f, 0.3f),
                    palette.Get(k_Table));
                var tomato = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(tomato.GetComponent<Collider>());
                tomato.name = $"Tomatoes {i}";
                tomato.transform.SetParent(table.transform, false);
                tomato.transform.localPosition = new Vector3(-0.4f + i * 0.9f, 1.1f, -0.1f);
                tomato.transform.localScale = new Vector3(0.28f, 0.14f, 0.24f);
                tomato.GetComponent<Renderer>().sharedMaterial = palette.Get(k_Tomato);
            }

            // High on the front like a banner: the big letters are ~0.6 m tall and used to cover the small hint labels below (#456).
            Label(table, "JUDGE'S TABLE", new Vector3(0f, 2.5f, 0.5f), 0.12f, Quaternion.Euler(0f, 180f, 0f));

            // Playtest 2: the red tomato baskets read as buttons. Name the props, and say when they work.
            Label(table, "TOMATOES (right click)", new Vector3(0.5f, 1.32f, -0.1f), 0.035f, Quaternion.Euler(0f, 180f, 0f));
            Label(table, "BEER (hold R)", new Vector3(-1.0f, 1.32f, -0.2f), 0.035f, Quaternion.Euler(0f, 180f, 0f));
            Label(table, "only works during the show", new Vector3(0f, 1.45f, 0.5f), 0.04f, Quaternion.Euler(0f, 180f, 0f));
        }

        static void BuildPrepRoom(GameObject root, GreyboxLevel.Palette palette)
        {
            var room = new GameObject("Prep room");
            room.transform.SetParent(root.transform, false);
            room.transform.localPosition = PrepRoomCenter;
            var wall = palette.Get(k_Wall);
            var size = PrepRoomSize;
            var h = size.y;

            GreyboxLevel.Box(room, "Wall west", new Vector3(-size.x * 0.5f, h * 0.5f, 0f), new Vector3(0.2f, h, size.z), wall);
            GreyboxLevel.Box(room, "Wall north", new Vector3(0f, h * 0.5f, size.z * 0.5f), new Vector3(size.x, h, 0.2f), wall);
            GreyboxLevel.Box(room, "Wall south", new Vector3(0f, h * 0.5f, -size.z * 0.5f), new Vector3(size.x, h, 0.2f), wall);

            // East wall with a door opening towards the ring.
            const float door = 1.8f;
            var side = (size.z - door) * 0.5f;
            GreyboxLevel.Box(room, "Wall east A", new Vector3(size.x * 0.5f, h * 0.5f, door * 0.5f + side * 0.5f), new Vector3(0.2f, h, side), wall);
            GreyboxLevel.Box(room, "Wall east B", new Vector3(size.x * 0.5f, h * 0.5f, -door * 0.5f - side * 0.5f), new Vector3(0.2f, h, side), wall);
            GreyboxLevel.Box(room, "Door lintel", new Vector3(size.x * 0.5f, h - 0.3f, 0f), new Vector3(0.2f, 0.6f, door), wall);
            GreyboxLevel.Box(room, "Roof", new Vector3(0f, h + 0.05f, 0f), new Vector3(size.x + 0.2f, 0.1f, size.z + 0.2f), wall);

            Label(room, "PREP ROOM", new Vector3(size.x * 0.5f + 0.15f, h - 0.3f, 0f), 0.1f, Quaternion.Euler(0f, -90f, 0f));
            // On the lintel's inner face, not floating in the doorway where the frame cut it in half (#369). Small enough
            // to sit between the door posts (the opening is 1.8 m wide, #400).
            Label(room, "TO THE RING →", new Vector3(size.x * 0.5f - 0.14f, h - 0.3f, 0f), 0.034f, Quaternion.Euler(0f, 90f, 0f));

            // Ladder rack against the west wall; the ladder itself is drawn by LadderView.
            var rackLocal = LadderRack - PrepRoomCenter;
            GreyboxLevel.Box(room, "Ladder rack", rackLocal + new Vector3(0.3f, 0.1f, 0f), new Vector3(0.4f, 0.2f, 1.4f), palette.Get(k_Table));
            Label(room, "LADDER", rackLocal + new Vector3(0.25f, 2.6f, 0f), 0.07f, Quaternion.Euler(0f, -90f, 0f));

            // Cigarette table against the north wall.
            var cigLocal = CigaretteRack - PrepRoomCenter;
            GreyboxLevel.Box(room, "Cigarette table", cigLocal + new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 0.6f), palette.Get(k_Table));
            for (var i = 0; i < 4; i++)
            {
                GreyboxLevel.Box(room, $"Cigarette pack {i}", cigLocal + new Vector3(-0.4f + i * 0.27f, 0.97f, 0f),
                    new Vector3(0.12f, 0.14f, 0.06f), palette.Get(k_Pack));
            }

            Label(room, "CIGARETTES", cigLocal + new Vector3(0f, 1.7f, 0.15f), 0.07f, Quaternion.identity);

            // Changing room corner (Q29): a rug, a mirror on the south wall and a sign.
            var mirrorLocal = ChangingMirror - PrepRoomCenter;
            GreyboxLevel.Box(room, "Changing rug", mirrorLocal + new Vector3(0f, 0.02f, 0.8f), new Vector3(1.6f, 0.04f, 1.2f), palette.Get(k_Curb));
            GreyboxLevel.Box(room, "Mirror frame", mirrorLocal + new Vector3(0f, 1.3f, -0.17f), new Vector3(1.1f, 1.7f, 0.04f), palette.Get(k_Table));
            GreyboxLevel.Box(room, "Mirror glass", mirrorLocal + new Vector3(0f, 1.3f, -0.14f), new Vector3(0.9f, 1.5f, 0.02f), palette.Get(k_MirrorGlass));
            Label(room, "CHANGING", mirrorLocal + new Vector3(0f, 2.35f, -0.17f), 0.06f, Quaternion.Euler(0f, 180f, 0f));
        }

        static void BuildLobbyProps(GameObject root, GreyboxLevel.Palette palette)
        {
            GreyboxLevel.Cylinder(root, "Start pedestal", StartButton + new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.5f, 0.6f), palette.Get(k_Pole));
            GreyboxLevel.Cylinder(root, "Start button", StartButton + new Vector3(0f, 1.05f, 0f), new Vector3(0.45f, 0.06f, 0.45f), palette.Get(k_Button));

            Pad(root, palette, "Performer sign", PerformerSign, k_PerformerPad, "PERFORMER");
            Pad(root, palette, "Judge sign", JudgeSign, k_JudgePad, "JUDGE");
        }

        static void Pad(GameObject root, GreyboxLevel.Palette palette, string name, Vector3 position, Color color, string text)
        {
            GreyboxLevel.Box(root, name + " pad", position + new Vector3(0f, 0.03f, 0f), new Vector3(1.6f, 0.06f, 1.6f), palette.Get(color));
            GreyboxLevel.Box(root, name + " post", position + new Vector3(0f, 1f, 0.9f), new Vector3(0.1f, 2f, 0.1f), palette.Get(k_Pole));
            GreyboxLevel.Box(root, name + " board", position + new Vector3(0f, 2f, 0.9f), new Vector3(1.6f, 0.5f, 0.06f), palette.Get(color));
            Label(root, text, position + new Vector3(0f, 2f, 0.85f), 0.07f, Quaternion.identity);
            // TextMesh is blank from behind, so the board's back gets its own copy (#456).
            Label(root, text, position + new Vector3(0f, 2f, 0.95f), 0.07f, Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>World-space text for signs, using the built-in font so no font asset is needed.</summary>
        internal static TextMesh Label(GameObject parent, string text, Vector3 localPosition, float size, Quaternion localRotation)
        {
            var go = new GameObject($"Label {text}");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;

            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.characterSize = size;
            mesh.fontSize = 48;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(0.1f, 0.08f, 0.06f);

            var font = BuiltinFont;
            if (font != null)
            {
                mesh.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }

            go.AddComponent<WorldLabelGuard>(); // after the MeshRenderer exists

            return mesh;
        }

        static Font s_Font;

        static Font BuiltinFont
        {
            get
            {
                if (s_Font == null)
                {
                    // Signs use the poster heading font from the UI theme (UI-1), with Unity's font as fallback.
                    var theme = CircusGame.UI.UiTheme.Assets;
                    s_Font = theme != null && theme.HeadingFont != null
                        ? theme.HeadingFont
                        : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return s_Font;
            }
        }
    }
}
