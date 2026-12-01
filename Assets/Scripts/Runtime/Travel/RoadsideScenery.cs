using UnityEngine;
using Random = System.Random;

namespace CircusGame.Travel
{
    /// <summary>
    /// The life along the road into Braila (AR-9, POL-24): until now the drive was a grey strip with posts. This adds, in
    /// the style lock's flat low-poly (red/cream/gold accents on dusty earth tones), suburban houses with pitched roofs and
    /// lit windows, a petrol station, a bar, fenced fields, haystacks, trees, lamp posts, billboards and the AR-6
    /// landmarks (police station, kiosk, bar) that the mission points out. Houses thicken towards the town edge, so the
    /// truck drives *into* Braila. Pure decoration with no colliders, same on every machine (fixed seeds). The road trip
    /// builds it from <see cref="RoadTripLevel"/>; towns stay "empty houses for now" (LOT-8).
    /// </summary>
    static class RoadsideScenery
    {
        const float k_NearEdge = 15f;

        static readonly Color[] k_Walls =
        {
            new Color(0.93f, 0.86f, 0.70f), new Color(0.85f, 0.64f, 0.30f), new Color(0.72f, 0.45f, 0.32f),
            new Color(0.62f, 0.72f, 0.66f), new Color(0.84f, 0.74f, 0.62f),
        };

        static readonly Color[] k_Roofs =
        {
            new Color(0.70f, 0.20f, 0.14f), new Color(0.52f, 0.30f, 0.20f), new Color(0.38f, 0.45f, 0.40f),
        };

        static readonly Color k_Window = new Color(1.00f, 0.80f, 0.42f);
        static readonly Color k_Door = new Color(0.36f, 0.22f, 0.15f);
        static readonly Color k_Trunk = new Color(0.36f, 0.25f, 0.17f);
        static readonly Color[] k_Leaves = { new Color(0.28f, 0.40f, 0.22f), new Color(0.38f, 0.45f, 0.20f), new Color(0.46f, 0.40f, 0.18f) };
        static readonly Color k_Field = new Color(0.62f, 0.52f, 0.26f);
        static readonly Color k_Field2 = new Color(0.36f, 0.44f, 0.24f);
        static readonly Color k_Hay = new Color(0.88f, 0.72f, 0.36f);
        static readonly Color k_Fence = new Color(0.55f, 0.42f, 0.30f);
        static readonly Color k_Metal = new Color(0.22f, 0.22f, 0.24f);
        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);
        static readonly Color k_Blue = new Color(0.22f, 0.36f, 0.55f);

        public static void Build(Transform root, float length, Material baseMaterial, bool withTown, int seed)
        {
            var random = new Random(seed);
            var scenery = new GameObject("Roadside scenery").transform;
            scenery.SetParent(root, false);
            var parts = new Parts(scenery, baseMaterial);

            // Fields and farms in the open country, thinning out to nothing... the other way round: dense near the town.
            var townStart = withTown ? length * 0.35f : length * 0.9f;
            for (var z = 40f; z < length - 30f; z += 22f)
            {
                var towardsTown = Mathf.InverseLerp(townStart * 0.6f, length, z);
                foreach (var side in new[] { -1f, 1f })
                {
                    var pick = (float)random.NextDouble();
                    var x = side * (k_NearEdge + 4f + (float)random.NextDouble() * 6f);
                    if (withTown && z > townStart && pick < 0.35f + towardsTown * 0.55f)
                    {
                        House(parts, random, x, z, side);
                    }
                    else if (pick < 0.55f)
                    {
                        Tree(parts, random, side * (k_NearEdge + (float)random.NextDouble() * 22f), z + (float)random.NextDouble() * 18f);
                    }
                    else if (pick < 0.72f && !withTown || pick < 0.64f)
                    {
                        Field(parts, random, side * (k_NearEdge + 12f + (float)random.NextDouble() * 10f), z);
                    }
                    else if (pick < 0.85f)
                    {
                        Haystack(parts, side * (k_NearEdge + 6f + (float)random.NextDouble() * 12f), z);
                    }
                }
            }

            // Lamp posts down both sides, a little closer together in town (they are lit: the drive is at dusk).
            var lampSpacing = 48f;
            for (var z = 30f; z < length - 30f; z += lampSpacing)
            {
                var inTown = withTown && z > townStart;
                if (!inTown && ((int)(z / lampSpacing) & 1) == 1)
                {
                    continue;
                }

                LampPost(parts, -11f, z);
                if (inTown)
                {
                    LampPost(parts, 11f, z + lampSpacing * 0.5f);
                }
            }

            // Billboards early on: Peter's "greatest circus on Earth" teaser, and a cigarette ad.
            Billboard(parts, 1f, 180f, "VISIT BRAILA", k_Red, k_Cream);
            Billboard(parts, -1f, 420f, "SMOKE WITH PRIDE", k_Blue, k_Gold);

            if (withTown)
            {
                // AR-6: the police station (the bear stands outside), a kiosk and a bar, each with a sign.
                PetrolStation(parts, 1f, townStart + 80f);
                Landmark(parts, -1f, townStart + 160f, "KIOSK", k_Gold, new Vector3(5f, 3.2f, 5f));
                Landmark(parts, 1f, townStart + 260f, "BAR  CRAMA", k_Red, new Vector3(9f, 4.6f, 8f));
                PoliceStation(parts, -1f, townStart + 360f);
                Landmark(parts, -1f, length - 220f, "BRAILA  CENTRU", k_Blue, new Vector3(3f, 3f, 0.6f));
            }
        }

        static void House(Parts parts, Random random, float x, float z, float side)
        {
            var width = 7f + (float)random.NextDouble() * 4f;
            var depth = 8f + (float)random.NextDouble() * 4f;
            var floors = random.NextDouble() < 0.35 ? 2 : 1;
            var height = 3.4f * floors;
            var wall = k_Walls[random.Next(k_Walls.Length)];
            var roof = k_Roofs[random.Next(k_Roofs.Length)];
            var house = parts.Group("House");
            house.localPosition = new Vector3(x, 0f, z);

            parts.Box(house, "Walls", new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), wall);
            // Pitched roof: two slanted slabs meeting along the ridge, running along the depth.
            var rise = 1.8f;
            var half = width * 0.5f + 0.5f;
            var slope = Mathf.Rad2Deg * Mathf.Atan2(rise, width * 0.5f);
            var slab = Mathf.Sqrt(half * half + rise * rise);
            for (var s = -1; s <= 1; s += 2)
            {
                var piece = parts.Box(house, "Roof", new Vector3(s * width * 0.25f, height + rise * 0.5f, 0f), new Vector3(slab, 0.35f, depth + 1f), roof);
                piece.localRotation = Quaternion.Euler(0f, 0f, -s * slope);
            }

            // Gable ends are cream triangles stood in as a short block, so the roof doesn't look hollow from the road.
            parts.Box(house, "Gable", new Vector3(0f, height + rise * 0.35f, 0f), new Vector3(width * 0.55f, rise * 0.7f, depth + 0.1f), wall);
            parts.Box(house, "Chimney", new Vector3(width * 0.25f, height + rise + 0.6f, depth * 0.2f), new Vector3(0.8f, 1.8f, 0.8f), k_Roofs[0] * 0.8f);

            // Windows and a door on the side facing the road (towards x = 0).
            var face = -side * (width * 0.5f + 0.03f);
            for (var floor = 0; floor < floors; floor++)
            {
                for (var w = 0; w < 2; w++)
                {
                    parts.Box(house, "Window", new Vector3(face, 1.9f + floor * 3.4f, (w - 0.5f) * depth * 0.5f), new Vector3(0.08f, 1.1f, 1.2f), k_Window);
                }
            }

            parts.Box(house, "Door", new Vector3(face, 1.05f, depth * 0.34f), new Vector3(0.08f, 2.1f, 1.1f), k_Door);
            if (random.NextDouble() < 0.5)
            {
                // A low fence between the house and the road.
                parts.Box(house, "Fence", new Vector3(-side * (width * 0.5f + 3.2f), 0.45f, 0f), new Vector3(0.15f, 0.9f, depth + 2f), k_Fence);
            }
        }

        static void Tree(Parts parts, Random random, float x, float z)
        {
            var tree = parts.Group("Tree");
            tree.localPosition = new Vector3(x, 0f, z);
            var height = 3f + (float)random.NextDouble() * 2.5f;
            parts.Shape(PrimitiveType.Cylinder, tree, "Trunk", new Vector3(0f, height * 0.5f, 0f), new Vector3(0.45f, height * 0.5f, 0.45f), k_Trunk);
            var leaves = k_Leaves[random.Next(k_Leaves.Length)];
            parts.Shape(PrimitiveType.Sphere, tree, "Crown", new Vector3(0f, height + 1.2f, 0f), Vector3.one * (3f + (float)random.NextDouble() * 1.5f), leaves);
            parts.Shape(PrimitiveType.Sphere, tree, "Crown small", new Vector3(1.1f, height + 0.4f, 0.6f), Vector3.one * 2.2f, leaves * 0.9f);
        }

        static void Field(Parts parts, Random random, float x, float z)
        {
            var w = 16f + (float)random.NextDouble() * 12f;
            var d = 18f + (float)random.NextDouble() * 10f;
            parts.Box(parts.Root, "Field", new Vector3(x, 0.03f, z), new Vector3(w, 0.06f, d), random.NextDouble() < 0.5 ? k_Field : k_Field2);
            // Rows, so it reads as ploughed land rather than a flat patch.
            for (var r = 0; r < 5; r++)
            {
                parts.Box(parts.Root, "Furrow", new Vector3(x - w * 0.4f + r * w * 0.2f, 0.07f, z), new Vector3(0.25f, 0.04f, d * 0.92f), k_Field * 0.78f);
            }
        }

        static void Haystack(Parts parts, float x, float z)
        {
            var hay = parts.Group("Haystack");
            hay.localPosition = new Vector3(x, 0f, z);
            parts.Shape(PrimitiveType.Cylinder, hay, "Bale", new Vector3(0f, 0.8f, 0f), new Vector3(2.2f, 0.8f, 2.2f), k_Hay);
            parts.Shape(PrimitiveType.Sphere, hay, "Top", new Vector3(0f, 1.6f, 0f), new Vector3(2.2f, 1.2f, 2.2f), k_Hay * 0.95f);
        }

        static void LampPost(Parts parts, float x, float z)
        {
            var lamp = parts.Group("Lamp post");
            lamp.localPosition = new Vector3(x, 0f, z);
            parts.Shape(PrimitiveType.Cylinder, lamp, "Pole", new Vector3(0f, 3f, 0f), new Vector3(0.18f, 3f, 0.18f), k_Metal);
            parts.Box(lamp, "Arm", new Vector3(-Mathf.Sign(x) * 0.7f, 6f, 0f), new Vector3(1.5f, 0.12f, 0.12f), k_Metal);
            parts.Box(lamp, "Lamp", new Vector3(-Mathf.Sign(x) * 1.3f, 5.85f, 0f), new Vector3(0.6f, 0.2f, 0.4f), k_Window);
        }

        static void Billboard(Parts parts, float side, float z, string text, Color board, Color ink)
        {
            var sign = parts.Group("Billboard");
            sign.localPosition = new Vector3(side * (k_NearEdge + 6f), 0f, z);
            sign.localRotation = Quaternion.Euler(0f, side * -12f, 0f);
            parts.Box(sign, "Post", new Vector3(-2.6f, 2.5f, 0f), new Vector3(0.3f, 5f, 0.3f), k_Metal);
            parts.Box(sign, "Post", new Vector3(2.6f, 2.5f, 0f), new Vector3(0.3f, 5f, 0.3f), k_Metal);
            parts.Box(sign, "Board", new Vector3(0f, 5.6f, 0f), new Vector3(8f, 3f, 0.25f), board);
            parts.Box(sign, "Rule", new Vector3(0f, 5.6f, -0.15f), new Vector3(7.4f, 2.4f, 0.05f), ink * 0.9f);
            parts.Box(sign, "Inner", new Vector3(0f, 5.6f, -0.17f), new Vector3(7f, 2f, 0.05f), board);
            parts.Label(sign, text, new Vector3(0f, 5.6f, -0.2f), ink, 0.08f);
        }

        static void Landmark(Parts parts, float side, float z, string text, Color accent, Vector3 size)
        {
            var building = parts.Group(text);
            building.localPosition = new Vector3(side * (k_NearEdge + size.x * 0.5f + 2f), 0f, z);
            parts.Box(building, "Walls", new Vector3(0f, size.y * 0.5f, 0f), size, k_Walls[0]);
            parts.Box(building, "Roof", new Vector3(0f, size.y + 0.2f, 0f), new Vector3(size.x + 0.8f, 0.4f, size.z + 0.8f), accent);
            parts.Box(building, "Awning", new Vector3(-side * (size.x * 0.5f + 0.5f), size.y * 0.7f, 0f), new Vector3(1.2f, 0.15f, size.z * 0.9f), accent);
            parts.Box(building, "Window", new Vector3(-side * (size.x * 0.5f + 0.03f), size.y * 0.45f, 0f), new Vector3(0.08f, size.y * 0.3f, size.z * 0.5f), k_Window);
            parts.Label(building, text, new Vector3(-side * (size.x * 0.5f + 0.09f), size.y * 0.86f, 0f), k_Metal, 0.06f, Quaternion.Euler(0f, side * 90f, 0f));
        }

        static void PetrolStation(Parts parts, float side, float z)
        {
            var station = parts.Group("Petrol station");
            station.localPosition = new Vector3(side * (k_NearEdge + 8f), 0f, z);
            parts.Box(station, "Shop", new Vector3(side * 5f, 1.8f, 0f), new Vector3(5f, 3.6f, 8f), k_Walls[0]);
            parts.Box(station, "Canopy", new Vector3(-side * 1f, 4.2f, 0f), new Vector3(7f, 0.4f, 11f), k_Red);
            parts.Box(station, "Canopy trim", new Vector3(-side * 1f, 3.95f, 0f), new Vector3(7.2f, 0.15f, 11.2f), k_Cream);
            for (var i = 0; i < 4; i++)
            {
                parts.Box(station, "Canopy post", new Vector3(-side * (i < 2 ? 3.2f : -1.2f), 2.1f, i % 2 == 0 ? -4.6f : 4.6f), new Vector3(0.3f, 4.2f, 0.3f), k_Metal);
            }

            parts.Box(station, "Pump", new Vector3(-side * 1f, 0.9f, -1.6f), new Vector3(0.7f, 1.8f, 0.7f), k_Red);
            parts.Box(station, "Pump", new Vector3(-side * 1f, 0.9f, 1.6f), new Vector3(0.7f, 1.8f, 0.7f), k_Red);
            parts.Box(station, "Price sign", new Vector3(-side * 6.5f, 5f, -5.5f), new Vector3(0.3f, 10f, 0.3f), k_Metal);
            parts.Box(station, "Price board", new Vector3(-side * 6.5f, 8.8f, -5.5f), new Vector3(0.3f, 2f, 3f), k_Gold);
        }

        static void PoliceStation(Parts parts, float side, float z)
        {
            var station = parts.Group("Police station");
            station.localPosition = new Vector3(side * (k_NearEdge + 8f), 0f, z);
            parts.Box(station, "Walls", new Vector3(0f, 3.2f, 0f), new Vector3(11f, 6.4f, 9f), k_Walls[4]);
            parts.Box(station, "Roof", new Vector3(0f, 6.6f, 0f), new Vector3(12f, 0.4f, 10f), k_Blue);
            parts.Box(station, "Stripe", new Vector3(-side * 5.53f, 4.6f, 0f), new Vector3(0.08f, 0.6f, 8f), k_Blue);
            for (var i = -1; i <= 1; i++)
            {
                parts.Box(station, "Window", new Vector3(-side * 5.53f, 2.4f, i * 3f), new Vector3(0.08f, 1.2f, 1.4f), k_Window);
            }

            parts.Box(station, "Door", new Vector3(-side * 5.53f, 1.1f, 0f), new Vector3(0.08f, 2.2f, 1.4f), k_Door);
            parts.Label(station, "POLITIA", new Vector3(-side * 5.6f, 5.5f, 0f), k_Cream, 0.07f, Quaternion.Euler(0f, side * 90f, 0f));
            parts.Box(station, "Blue lamp", new Vector3(-side * 5.7f, 3.4f, 2.2f), new Vector3(0.3f, 0.3f, 0.3f), k_Blue);
        }

        /// <summary>Makes decoration parts without colliders from tinted copies of the grey-box material.</summary>
        sealed class Parts
        {
            readonly Material m_Base;

            public Parts(Transform root, Material baseMaterial)
            {
                Root = root;
                m_Base = baseMaterial;
            }

            public Transform Root { get; }

            public Transform Group(string name)
            {
                var group = new GameObject(name).transform;
                group.SetParent(Root, false);
                return group;
            }

            public Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Color color) =>
                Shape(PrimitiveType.Cube, parent, name, position, size, color);

            public Transform Shape(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 size, Color color)
            {
                var material = Show.GreyboxShapes.Tinted(m_Base, color, "Roadside " + ColorUtility.ToHtmlStringRGB(color));
                return Show.GreyboxShapes.Part(type, name, parent, position, size, material).transform;
            }

            // TextMesh text reads when seen looking along +Z, so labels that face the road are turned to look along the
            // direction of the viewer (towards the building), and billboards sit on their -Z face for the oncoming truck.
            public void Label(Transform parent, string text, Vector3 position, Color color, float size, Quaternion? rotation = null)
            {
                var mesh = Show.ShowArena.Label(parent.gameObject, text, position, size, rotation ?? Quaternion.identity);
                mesh.color = color;
            }
        }
    }
}
