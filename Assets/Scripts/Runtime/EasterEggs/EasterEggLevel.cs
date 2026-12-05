using System.Collections.Generic;
using CircusGame.Art;
using CircusGame.Night;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// Builds the three grey-box easter-egg houses (Q31). Every machine builds them locally, like the drop-off points.
    /// The houses are solid boxes (nobody walks in; the reward is the ability), with a few named parts that
    /// <see cref="EasterEggView"/> swaps to show the puzzle state: the night door's leaf and lit opening, and the
    /// hatch's lid and hole.
    /// </summary>
    public static class EasterEggLevel
    {
        public const string DoorLeaf = "Night door leaf";
        public const string DoorOpening = "Night door opening";
        public const string HatchLid = "Hatch lid";
        public const string HatchHole = "Hatch hole";

        static readonly Color k_Wall = new Color(0.52f, 0.44f, 0.38f);
        static readonly Color k_Roof = new Color(0.40f, 0.20f, 0.16f);
        static readonly Color k_Door = new Color(0.32f, 0.20f, 0.12f);
        static readonly Color k_Lit = new Color(1f, 0.74f, 0.40f);
        static readonly Color k_Dark = new Color(0.05f, 0.05f, 0.06f);
        static readonly Color k_Floor = new Color(0.46f, 0.46f, 0.44f);
        static readonly Color k_Plate = new Color(0.50f, 0.50f, 0.47f);
        static readonly Color k_Scarf = new Color(0.62f, 0.16f, 0.30f);
        static readonly Color k_Skin = new Color(0.80f, 0.62f, 0.50f);
        static readonly Color k_Crystal = new Color(0.55f, 0.75f, 0.95f);
        static readonly Color k_Owl = new Color(0.70f, 0.60f, 0.42f);

        // The grey-box body is 5 x 6 m; the town-house wrap stands 0.15 m outside it, and the door-side decor just outside the wrap.
        const float k_WrapWidth = 6.3f, k_WrapDepth = 5.3f, k_WrapHeight = 3.4f;
        const float k_DoorX = k_WrapDepth * 0.5f + 0.05f;
        static readonly Color k_WrapWall = new Color(0.78f, 0.52f, 0.32f); // town ochre: the pale grey-box beige read as a white block in the sun
        static readonly Color k_WrapTrim = new Color(0.90f, 0.86f, 0.76f);

        public static GameObject Build(Material baseMaterial)
        {
            var root = new GameObject("Easter egg houses");
            var materials = new Dictionary<Color, Material>();
            Material Get(Color color) => BackRoomLevel.GetMaterial(baseMaterial, materials, color);
            GameObject House(string name, Vector3 center, float doorSide, int style)
            {
                var house = HouseBody(root, name, center, doorSide, Get);
                // A grey-box box among the painted houses read as unfinished (photo tour 9): wrap it like a town house, front to the door.
                TownFacade.Wrap(house.transform, baseMaterial, BuildingKind.House, k_WrapWidth, k_WrapDepth, k_WrapHeight, doorSide > 0f ? 90f : 270f, style,
                    k_WrapWall, k_Roof, k_WrapTrim);
                house.transform.Find("Roof").GetComponent<Renderer>().enabled = false; // its edge stuck out under the wrap's eaves; the collider stays
                return house;
            }

            // Uglehuset: a tall narrow house with an owl sign; the door is a leaf that is gone at night.
            var night = House("Uglehuset", EasterEggLocations.NightHouse, 1f, 0);
            Decor(night, DoorLeaf, new Vector3(k_DoorX, 1.1f, 0f), new Vector3(0.12f, 2.2f, 1.3f), Get(k_Door));
            var opening = Decor(night, DoorOpening, new Vector3(k_DoorX - 0.01f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 1.3f), Get(k_Lit));
            opening.SetActive(false);
            Decor(night, "Owl sign", new Vector3(k_DoorX, 2.6f, 1.8f), new Vector3(0.1f, 0.7f, 0.7f), Get(k_Owl));

            // Knirkehuset: a leaning house with a cellar hatch by the door and a hidden plate round the side.
            var plateHouse = House("Knirkehuset", EasterEggLocations.PlateHouse, -1f, 1);
            var hatchPosition = EasterEggLocations.DoorOf(EasterEggHouse.HiddenPlate) - EasterEggLocations.PlateHouse + new Vector3(-0.8f, 0.04f, 0f);
            Decor(plateHouse, HatchLid, hatchPosition, new Vector3(1.6f, 0.08f, 1.6f), Get(k_Door));
            var hole = Decor(plateHouse, HatchHole, hatchPosition + new Vector3(0f, -0.03f, 0f), new Vector3(1.6f, 0.04f, 1.6f), Get(k_Dark));
            hole.SetActive(false);
            Decor(plateHouse, "Door", new Vector3(-k_DoorX, 1.1f, 0f), new Vector3(0.12f, 2.2f, 1.3f), Get(k_Door));

            // The plate is only a slightly lighter tile in the ground. No collider, so nobody trips on it.
            var plate = BackRoomLevel.Box(root, "Hidden plate", EasterEggLocations.PlateSpot + new Vector3(0f, 0.025f, 0f), new Vector3(1.4f, 0.05f, 1.4f), Get(k_Plate));
            Object.Destroy(plate.GetComponent<Collider>());
            var floor = BackRoomLevel.Box(root, "Old floor", EasterEggLocations.PlateSpot + new Vector3(0f, 0.015f, 0f), new Vector3(2.4f, 0.03f, 2.4f), Get(k_Floor));
            Object.Destroy(floor.GetComponent<Collider>());

            // Spåkonens hus: a small house with a crystal ball and the fortune teller by the door.
            var teller = House("Spåkonens hus", EasterEggLocations.TellerHouse, 1f, 2);
            Decor(teller, "Door", new Vector3(k_DoorX, 1.1f, 0f), new Vector3(0.12f, 2.2f, 1.3f), Get(k_Door));
            var figure = new GameObject("Fortune teller");
            figure.transform.SetParent(teller.transform, false);
            figure.transform.localPosition = new Vector3(3.9f, 0f, -1.4f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(figure.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
            Paint(body, Get(k_Scarf));
            BackRoomLevel.Box(figure, "Scarf", new Vector3(0f, 1.95f, 0f), new Vector3(0.55f, 0.3f, 0.55f), Get(k_Scarf));
            BackRoomLevel.Box(figure, "Face", new Vector3(0f, 1.65f, 0f), new Vector3(0.4f, 0.35f, 0.4f), Get(k_Skin));
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Crystal ball";
            ball.transform.SetParent(figure.transform, false);
            ball.transform.localPosition = new Vector3(0.9f, 0.95f, 0.3f);
            ball.transform.localScale = Vector3.one * 0.45f;
            Paint(ball, Get(k_Crystal));
            Object.Destroy(ball.GetComponent<Collider>());
            BackRoomLevel.Box(figure, "Table", new Vector3(0.9f, 0.4f, 0.3f), new Vector3(0.7f, 0.8f, 0.7f), Get(k_Door));

            // A warm lamp at each door, so the houses can be found at night.
            foreach (EasterEggHouse house in System.Enum.GetValues(typeof(EasterEggHouse)))
            {
                var lamp = new GameObject($"Lamp {house}");
                lamp.transform.SetParent(root.transform, false);
                lamp.transform.position = EasterEggLocations.DoorOf(house) + new Vector3(0f, 2.6f, 0f);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = k_Lit;
                light.range = 7f;
                light.intensity = 1.2f;
            }

            return root;
        }

        /// <summary>A solid house body with a roof and a chimney. <paramref name="doorSide"/> 1 faces east, -1 west.</summary>
        static GameObject HouseBody(GameObject root, string name, Vector3 center, float doorSide, System.Func<Color, Material> get)
        {
            var house = new GameObject(name);
            house.transform.SetParent(root.transform, false);
            house.transform.localPosition = center;
            BackRoomLevel.Box(house, "Walls", new Vector3(0f, 1.6f, 0f), new Vector3(5f, 3.2f, 6f), get(k_Wall));
            BackRoomLevel.Box(house, "Roof", new Vector3(0f, 3.45f, 0f), new Vector3(5.6f, 0.5f, 6.6f), get(k_Roof));
            BackRoomLevel.Box(house, "Chimney", new Vector3(-doorSide * 1.3f, 4.2f, -1.6f), new Vector3(0.7f, 1.4f, 0.7f), get(k_Roof));
            return house;
        }

        static GameObject Decor(GameObject house, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = BackRoomLevel.Box(house, name, position, size, material);
            Object.Destroy(part.GetComponent<Collider>());
            return part;
        }

        static void Paint(GameObject primitive, Material material)
        {
            if (material != null)
            {
                primitive.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
    }
}
