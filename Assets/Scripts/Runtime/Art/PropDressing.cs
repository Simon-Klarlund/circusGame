using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Clutter that makes the lot look lived in: the crew's camp by the truck, barrels and crates in the corners, a
    /// dressing-room look in the prep room, bottles and real tomatoes on the judges' table, a brick-and-plank back room
    /// with boxes and barrels, and old cars parked in the street. Positions are picked to stay clear of stations, spawn
    /// points and paths. None of it collides, and the grey-box stand-ins it replaces are only hidden, never removed.
    /// </summary>
    public static class PropDressing
    {
        static readonly Color k_Wood = new Color(0.95f, 0.85f, 0.72f);
        static readonly Color k_Brick = new Color(0.85f, 0.72f, 0.65f);

        /// <summary>Places everything it can find art for. Returns the root of the free-standing props.</summary>
        public static GameObject Apply(ArtLibrary art, CityPalette palette)
        {
            if (art == null)
            {
                return null;
            }

            var root = new GameObject("Props").transform;
            var dust = palette.Dust;

            Camp(art, root, dust);
            Corners(art, root, dust);
            PrepRoom(art, root, dust);
            JudgesTable(art, dust);
            BackRoom(art, root, dust);
            StreetCars(art, root, dust);
            return root.gameObject;
        }

        static GameObject Put(ArtLibrary art, string prop, Transform parent, Vector3 position, float yaw, float height, Color tint)
        {
            var placed = ModelPlacer.Place(art.Prop(prop), parent, prop, position, yaw, height);
            ModelPlacer.Tint(placed, tint);
            return placed;
        }

        /// <summary>The crew camps south of the truck (-12, -4), east of the arrival lane (x -24..-16) so the truck never drives through the fire (#494).</summary>
        static void Camp(ArtLibrary art, Transform root, Color dust)
        {
            var fire = new Vector3(-10f, 0f, -15f);
            Put(art, PropNames.Campfire, root, fire, 0f, 0.5f, dust);
            for (var i = 0; i < 3; i++)
            {
                var angle = (40f + i * 110f) * Mathf.Deg2Rad;
                var seat = fire + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 1.9f;
                var yaw = Mathf.Atan2(fire.x - seat.x, fire.z - seat.z) * Mathf.Rad2Deg;
                Put(art, PropNames.Chair, root, seat, yaw, 0.95f, dust);
            }

            Put(art, PropNames.LogStack, root, new Vector3(-23.5f, 0f, -12f), 80f, 1.1f, dust);
            Put(art, PropNames.CanvasTent, root, new Vector3(-24f, 0f, -21f), 35f, 2.4f, dust);
            Put(art, PropNames.CanvasTent, root, new Vector3(-11f, 0f, -23.5f), -10f, 2.2f, dust);
            Put(art, PropNames.Bucket, root, new Vector3(-12.2f, 0f, -16.8f), 0f, 0.4f, dust);
            Put(art, PropNames.Radio, root, new Vector3(-7.8f, 0f, -14.2f), 200f, 0.35f, dust);
            Put(art, PropNames.Signpost, root, new Vector3(-6f, 0f, -26f), 15f, 2.2f, dust);
        }

        static void Corners(ArtLibrary art, Transform root, Color dust)
        {
            // South-east: a dump of barrels and crates.
            Put(art, PropNames.Barrel, root, new Vector3(23f, 0f, -21f), 0f, 1.0f, dust);
            Put(art, PropNames.Barrel, root, new Vector3(24.1f, 0f, -20.2f), 50f, 1.0f, dust);
            Put(art, PropNames.BarrelOpen, root, new Vector3(23.6f, 0f, -22.3f), 20f, 1.0f, dust);
            Put(art, PropNames.Crate, root, new Vector3(26f, 0f, -17f), 90f, 1.0f, dust);
            Put(art, PropNames.Crate, root, new Vector3(26f, 1.0f, -17.2f), 84f, 1.0f, dust);
            Put(art, PropNames.CrateOpen, root, new Vector3(24.4f, 0f, -16f), 10f, 0.9f, dust);

            // East: a workbench where the crew mends props.
            Put(art, PropNames.Workbench, root, new Vector3(24f, 0f, 2f), -90f, 1.0f, dust);
            Put(art, PropNames.CrateSmall, root, new Vector3(24.3f, 0f, 4.2f), 30f, 0.6f, dust);
            Put(art, PropNames.Bucket, root, new Vector3(23.2f, 0f, -0.3f), 0f, 0.4f, dust);

            // Outside the back room door (east wall, z 22.5 to 25).
            Put(art, PropNames.Crate, root, new Vector3(11.5f, 0f, 28f), 15f, 1.0f, dust);
            Put(art, PropNames.CrateSmall, root, new Vector3(12.6f, 0f, 27.1f), 40f, 0.6f, dust);
            Put(art, PropNames.Barrel, root, new Vector3(10.8f, 0f, 19.2f), 0f, 1.0f, dust);
        }

        /// <summary>The prep room is a dressing room: mirror, coat rack, a chair, a lamp and boxes.</summary>
        static void PrepRoom(ArtLibrary art, Transform root, Color dust)
        {
            var arena = GameObject.Find("Show Arena");
            if (arena == null || arena.transform.Find("Prep room") == null)
            {
                return;
            }

            // Room centre (-11.5, 12), 6 x 6 m. Ladder rack on the west wall, cigarette table on the north wall,
            // door in the east wall, spawns at (-11, 11) and (-11, 13), Stefan waits at (-10.5, 10).
            // Children of the prep room, named like the models, so LotSetupView keeps them on the truck until the gear is set down (#354).
            var room = arena.transform.Find("Prep room");
            var o = -ShowArena.PrepRoomCenter;
            Put(art, PropNames.Mirror, room, o + new Vector3(-12.6f, 1.1f, 9.15f), 0f, 0.9f, Color.white);
            Put(art, PropNames.CoatRack, room, o + new Vector3(-14f, 0f, 9.5f), 30f, 1.8f, dust);
            Put(art, PropNames.Chair, room, o + new Vector3(-12.6f, 0f, 9.8f), 180f, 0.95f, dust);
            Put(art, PropNames.FloorLamp, room, o + new Vector3(-9.2f, 0f, 14.4f), 0f, 1.6f, Color.white);
            Put(art, PropNames.CardboardBox, room, o + new Vector3(-14f, 0f, 14.3f), 10f, 0.5f, dust);
            Put(art, PropNames.CardboardBoxOpen, room, o + new Vector3(-13.9f, 0.5f, 14.25f), 35f, 0.4f, dust);
        }

        /// <summary>Swaps the cylinder beers and sphere tomatoes for bottles and tomato models.</summary>
        static void JudgesTable(ArtLibrary art, Color dust)
        {
            var arena = GameObject.Find("Show Arena");
            var table = arena != null ? arena.transform.Find("Judges' table") : null;
            if (table == null)
            {
                return;
            }

            foreach (Transform child in table)
            {
                if (child.name.StartsWith("Beer ", System.StringComparison.Ordinal) && art.Prop(PropNames.Bottle) != null)
                {
                    var top = new Vector3(child.localPosition.x, 0.9f, child.localPosition.z);
                    if (Put(art, PropNames.Bottle, table, top, 0f, 0.32f, dust) != null)
                    {
                        Hide(child);
                    }
                }
                else if (child.name.StartsWith("Tomatoes ", System.StringComparison.Ordinal) && art.Prop(PropNames.Tomato) != null)
                {
                    var basket = child.localPosition;
                    for (var i = 0; i < 4; i++)
                    {
                        var offset = new Vector3((i % 2 - 0.5f) * 0.14f, (i / 2) * 0.06f, (i / 2 - 0.5f) * 0.1f);
                        Put(art, PropNames.Tomato, table, new Vector3(basket.x, 1.02f, basket.z) + offset, i * 70f, 0.1f, Color.white);
                    }

                    Hide(child);
                }
            }
        }

        /// <summary>Brick walls, a plank floor and plank tables in the back room, plus boxes and barrels in free corners.</summary>
        static void BackRoom(ArtLibrary art, Transform root, Color dust)
        {
            var room = GameObject.Find("Back room (night factory)");
            if (room == null)
            {
                return;
            }

            var r = room.transform;
            SurfaceSkin.ApplyByName(r, "Floor", art.Planks, k_Wood * 0.85f, 1.5f);
            SurfaceSkin.ApplyByName(r, "Wall", art.Brick, k_Brick, 2f);
            SurfaceSkin.ApplyByName(r, "Door lintel", art.Brick, k_Brick, 2f);
            SurfaceSkin.ApplyByName(r, "Blending table", art.Planks, k_Wood, 1.2f);
            SurfaceSkin.ApplyByName(r, "Workbench", art.Planks, k_Wood, 1.2f);
            SurfaceSkin.ApplyByName(r, "Rolling table", art.Planks, k_Wood, 1.2f);
            SurfaceSkin.ApplyByName(r, "Tobacco shelf", art.WeatheredPlanks, k_Wood, 1f);
            SurfaceSkin.ApplyByName(r, "Pack holder", art.WeatheredPlanks, k_Wood, 1f);

            // Room: x -8..8, z 20..29.5. Stations sit along the north and south walls; the west wall middle and the
            // north-east corner are free.
            Put(art, PropNames.Barrel, root, new Vector3(-7.2f, 0f, 24.2f), 0f, 1.0f, dust);
            Put(art, PropNames.BarrelOpen, root, new Vector3(-7.1f, 0f, 25.5f), 40f, 1.0f, dust);
            Put(art, PropNames.CardboardBox, root, new Vector3(7f, 0f, 28.9f), 15f, 0.55f, dust);
            Put(art, PropNames.CardboardBox, root, new Vector3(7.1f, 0.55f, 28.8f), 40f, 0.55f, dust);
            Put(art, PropNames.CardboardBoxOpen, root, new Vector3(6.6f, 0f, 27.8f), -20f, 0.5f, dust);
            Put(art, PropNames.Radio, root, new Vector3(5.2f, 0.9f, 28.6f), 160f, 0.3f, dust);
        }

        /// <summary>Old cars parked along the street, between the fence (30 m) and the houses.</summary>
        static void StreetCars(ArtLibrary art, Transform root, Color dust)
        {
            if (art.StreetCars == null || art.StreetCars.Length == 0)
            {
                return;
            }

            var random = new System.Random(4242);
            var index = 0;
            for (var side = 0; side < 4; side++)
            {
                var rotation = Quaternion.Euler(0f, side * 90f, 0f);
                for (var along = -24f; along <= 24f; along += 16f)
                {
                    if (random.NextDouble() < 0.35)
                    {
                        continue;
                    }

                    var local = new Vector3(along + (float)(random.NextDouble() - 0.5) * 4f, 0f, -33.5f);
                    var car = art.StreetCars[index++ % art.StreetCars.Length];
                    var spot = rotation * local;
                    if (World.GreyboxLevel.InGateLane(spot, 2.5f) || World.BrailaTownLayout.IsWalkable(spot.x, spot.z))
                    {
                        continue; // the road in comes through the gate here (CH-4c), or the ring street is now the town (#405)
                    }

                    var placed = ModelPlacer.Place(car, root, "Parked car", rotation * local, side * 90f + 90f, 1.5f);
                    ModelPlacer.Tint(placed, dust * 0.9f);
                }
            }
        }

        static void Hide(Transform part)
        {
            if (part.TryGetComponent<Renderer>(out var renderer))
            {
                renderer.enabled = false;
            }
        }
    }
}
