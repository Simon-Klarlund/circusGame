using CircusGame.Show;
using UnityEngine;
using Random = System.Random;

namespace CircusGame.Travel
{
    /// <summary>
    /// Life on the road into Braila (POL-24): Dacias, vans, a tractor and a horse cart that drive towards the truck in
    /// the oncoming lane, plus people and a dog waiting by the road. Decoration only, built from tinted grey-box
    /// primitives with no colliders; the traffic moves on the clock (<see cref="TrafficVehicle"/>).
    /// </summary>
    static class RoadTraffic
    {
        const float k_Lane = -3.6f;

        static readonly Color[] k_CarColors =
        {
            new Color(0.70f, 0.15f, 0.13f), new Color(0.88f, 0.84f, 0.74f), new Color(0.30f, 0.42f, 0.52f),
            new Color(0.55f, 0.52f, 0.20f), new Color(0.82f, 0.62f, 0.22f),
        };

        static readonly Color k_Glass = new Color(0.20f, 0.22f, 0.26f);
        static readonly Color k_Tyre = new Color(0.14f, 0.14f, 0.15f);
        static readonly Color k_Head = new Color(1.00f, 0.88f, 0.55f);
        static readonly Color k_Tail = new Color(0.85f, 0.10f, 0.08f);
        static readonly Color[] k_Clothes =
        {
            new Color(0.70f, 0.20f, 0.16f), new Color(0.25f, 0.38f, 0.55f), new Color(0.80f, 0.70f, 0.40f), new Color(0.35f, 0.42f, 0.30f),
        };

        public static void Build(Transform root, float length, Material baseMaterial, int seed)
        {
            var random = new Random(seed + 101);
            var traffic = new GameObject("Traffic").transform;
            traffic.SetParent(root, false);

            // Mostly cars, now and then something slow, spread out over the stretch so the road is never empty.
            var count = Mathf.Clamp((int)(length / 170f), 4, 18);
            for (var i = 0; i < count; i++)
            {
                var kind = i % 5;
                var vehicle = kind switch
                {
                    3 => Van(traffic, baseMaterial, k_CarColors[random.Next(k_CarColors.Length)]),
                    4 => i % 10 == 4 ? Tractor(traffic, baseMaterial) : HorseCart(traffic, baseMaterial),
                    _ => Car(traffic, baseMaterial, k_CarColors[random.Next(k_CarColors.Length)]),
                };

                var speed = kind == 4 ? 3f + (float)random.NextDouble() * 2f : 10f + (float)random.NextDouble() * 6f;
                var mover = vehicle.gameObject.AddComponent<TrafficVehicle>();
                mover.Setup(speed, 20f, length, (float)random.NextDouble() * (length - 20f), k_Lane + (float)random.NextDouble() * 0.6f);
            }

            // People waiting by the road and a dog, in the built-up part.
            var people = new GameObject("Roadside people").transform;
            people.SetParent(root, false);
            for (var z = length * 0.4f; z < length - 60f; z += 85f)
            {
                var side = random.NextDouble() < 0.5 ? -1f : 1f;
                Person(people, baseMaterial, new Vector3(side * 8.2f, 0f, z), k_Clothes[random.Next(k_Clothes.Length)], 1.7f);
                if (random.NextDouble() < 0.6)
                {
                    Person(people, baseMaterial, new Vector3(side * 8.9f, 0f, z + 0.8f), k_Clothes[random.Next(k_Clothes.Length)], 1.55f);
                }

                if (random.NextDouble() < 0.4)
                {
                    Dog(people, baseMaterial, new Vector3(side * 8.0f, 0f, z - 1.2f));
                }
            }
        }

        static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        static void Box(Material baseMaterial, Transform parent, string name, Vector3 position, Vector3 size, Color color)
        {
            var material = GreyboxShapes.Tinted(baseMaterial, color, "Traffic " + ColorUtility.ToHtmlStringRGB(color));
            GreyboxShapes.Part(PrimitiveType.Cube, name, parent, position, size, material);
        }

        static void Wheel(Material baseMaterial, Transform parent, Vector3 position, float diameter)
        {
            var material = GreyboxShapes.Tinted(baseMaterial, k_Tyre, "Traffic tyre");
            GreyboxShapes.Part(PrimitiveType.Cylinder, "Wheel", parent, position, new Vector3(diameter, 0.12f, diameter), material).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        static Transform Car(Transform parent, Material baseMaterial, Color color)
        {
            var car = Group(parent, "Oncoming car");
            Box(baseMaterial, car, "Body", new Vector3(0f, 0.75f, 0f), new Vector3(1.7f, 0.8f, 4f), color);
            Box(baseMaterial, car, "Cabin", new Vector3(0f, 1.45f, -0.2f), new Vector3(1.5f, 0.65f, 2.1f), color * 0.95f);
            Box(baseMaterial, car, "Glass", new Vector3(0f, 1.5f, -0.2f), new Vector3(1.56f, 0.4f, 1.8f), k_Glass);
            Lights(baseMaterial, car, 0.7f, 2.01f, -2.01f, 0.85f);
            foreach (var wx in new[] { -0.85f, 0.85f })
            {
                Wheel(baseMaterial, car, new Vector3(wx, 0.35f, -1.3f), 0.7f);
                Wheel(baseMaterial, car, new Vector3(wx, 0.35f, 1.3f), 0.7f);
            }

            return car;
        }

        static Transform Van(Transform parent, Material baseMaterial, Color color)
        {
            var van = Group(parent, "Oncoming van");
            Box(baseMaterial, van, "Body", new Vector3(0f, 1.3f, -0.2f), new Vector3(2f, 1.9f, 4.8f), color);
            Box(baseMaterial, van, "Nose", new Vector3(0f, 0.85f, 2.4f), new Vector3(1.9f, 1f, 1.1f), color * 0.92f);
            Box(baseMaterial, van, "Windscreen", new Vector3(0f, 1.7f, 2.25f), new Vector3(1.8f, 0.6f, 0.1f), k_Glass);
            Box(baseMaterial, van, "Stripe", new Vector3(0f, 1.25f, -0.2f), new Vector3(2.04f, 0.25f, 4.6f), new Color(0.93f, 0.86f, 0.72f));
            Lights(baseMaterial, van, 0.75f, 2.96f, -2.62f, 0.8f);
            foreach (var wx in new[] { -0.95f, 0.95f })
            {
                Wheel(baseMaterial, van, new Vector3(wx, 0.4f, -1.6f), 0.8f);
                Wheel(baseMaterial, van, new Vector3(wx, 0.4f, 1.7f), 0.8f);
            }

            return van;
        }

        static Transform Tractor(Transform parent, Material baseMaterial)
        {
            var tractor = Group(parent, "Tractor");
            var green = new Color(0.30f, 0.50f, 0.28f);
            Box(baseMaterial, tractor, "Engine", new Vector3(0f, 1.2f, 0.9f), new Vector3(1.2f, 1.1f, 2.2f), green);
            Box(baseMaterial, tractor, "Cab", new Vector3(0f, 2.1f, -0.6f), new Vector3(1.5f, 1.5f, 1.4f), green * 0.9f);
            Box(baseMaterial, tractor, "Cab glass", new Vector3(0f, 2.2f, -0.6f), new Vector3(1.56f, 0.8f, 1.2f), k_Glass);
            Box(baseMaterial, tractor, "Exhaust", new Vector3(0.4f, 2.2f, 1.7f), new Vector3(0.12f, 1.2f, 0.12f), k_Tyre);
            Wheel(baseMaterial, tractor, new Vector3(-0.95f, 0.8f, -0.8f), 1.6f);
            Wheel(baseMaterial, tractor, new Vector3(0.95f, 0.8f, -0.8f), 1.6f);
            Wheel(baseMaterial, tractor, new Vector3(-0.8f, 0.5f, 1.4f), 1f);
            Wheel(baseMaterial, tractor, new Vector3(0.8f, 0.5f, 1.4f), 1f);
            // A trailer piled with hay, trailing behind.
            Box(baseMaterial, tractor, "Trailer", new Vector3(0f, 0.9f, -3.6f), new Vector3(1.9f, 0.3f, 3.4f), new Color(0.55f, 0.42f, 0.30f));
            Box(baseMaterial, tractor, "Hay", new Vector3(0f, 1.7f, -3.6f), new Vector3(1.8f, 1.4f, 3.1f), new Color(0.88f, 0.72f, 0.36f));
            Wheel(baseMaterial, tractor, new Vector3(-0.95f, 0.5f, -3.9f), 1f);
            Wheel(baseMaterial, tractor, new Vector3(0.95f, 0.5f, -3.9f), 1f);
            return tractor;
        }

        static Transform HorseCart(Transform parent, Material baseMaterial)
        {
            var cart = Group(parent, "Horse cart");
            var wood = new Color(0.55f, 0.42f, 0.30f);
            var horse = new Color(0.45f, 0.30f, 0.20f);
            Box(baseMaterial, cart, "Bed", new Vector3(0f, 1f, -1.2f), new Vector3(1.7f, 0.2f, 2.8f), wood);
            Box(baseMaterial, cart, "Side", new Vector3(-0.85f, 1.4f, -1.2f), new Vector3(0.08f, 0.6f, 2.8f), wood * 0.9f);
            Box(baseMaterial, cart, "Side", new Vector3(0.85f, 1.4f, -1.2f), new Vector3(0.08f, 0.6f, 2.8f), wood * 0.9f);
            Box(baseMaterial, cart, "Load", new Vector3(0f, 1.6f, -1.4f), new Vector3(1.4f, 0.7f, 2f), new Color(0.88f, 0.72f, 0.36f));
            Wheel(baseMaterial, cart, new Vector3(-0.95f, 0.65f, -1.2f), 1.3f);
            Wheel(baseMaterial, cart, new Vector3(0.95f, 0.65f, -1.2f), 1.3f);
            // Horse: body, neck, head, four legs.
            Box(baseMaterial, cart, "Horse body", new Vector3(0f, 1.5f, 1.8f), new Vector3(0.7f, 0.8f, 1.8f), horse);
            Box(baseMaterial, cart, "Horse neck", new Vector3(0f, 2.1f, 2.7f), new Vector3(0.35f, 0.9f, 0.4f), horse);
            Box(baseMaterial, cart, "Horse head", new Vector3(0f, 2.45f, 3.05f), new Vector3(0.3f, 0.35f, 0.7f), horse * 0.9f);
            foreach (var lx in new[] { -0.22f, 0.22f })
            {
                Box(baseMaterial, cart, "Leg", new Vector3(lx, 0.55f, 1.15f), new Vector3(0.15f, 1.1f, 0.15f), horse * 0.8f);
                Box(baseMaterial, cart, "Leg", new Vector3(lx, 0.55f, 2.45f), new Vector3(0.15f, 1.1f, 0.15f), horse * 0.8f);
            }

            Box(baseMaterial, cart, "Shaft", new Vector3(0f, 1.1f, 0.3f), new Vector3(1f, 0.08f, 2.2f), wood);
            return cart;
        }

        static void Lights(Material baseMaterial, Transform vehicle, float y, float frontZ, float backZ, float spread)
        {
            foreach (var x in new[] { -spread * 0.5f, spread * 0.5f })
            {
                Box(baseMaterial, vehicle, "Headlight", new Vector3(x, y, frontZ), new Vector3(0.3f, 0.2f, 0.08f), k_Head);
                Box(baseMaterial, vehicle, "Tail light", new Vector3(x, y, backZ), new Vector3(0.3f, 0.2f, 0.08f), k_Tail);
            }
        }

        static void Person(Transform parent, Material baseMaterial, Vector3 position, Color clothes, float height)
        {
            var person = Group(parent, "Person");
            person.localPosition = position;
            person.localRotation = Quaternion.Euler(0f, position.x < 0f ? 90f : -90f, 0f);
            Box(baseMaterial, person, "Legs", new Vector3(0f, height * 0.25f, 0f), new Vector3(0.4f, height * 0.5f, 0.25f), new Color(0.25f, 0.25f, 0.30f));
            Box(baseMaterial, person, "Coat", new Vector3(0f, height * 0.65f, 0f), new Vector3(0.5f, height * 0.38f, 0.3f), clothes);
            Box(baseMaterial, person, "Head", new Vector3(0f, height * 0.93f, 0f), new Vector3(0.24f, 0.26f, 0.24f), new Color(0.85f, 0.68f, 0.55f));
        }

        static void Dog(Transform parent, Material baseMaterial, Vector3 position)
        {
            var dog = Group(parent, "Dog");
            dog.localPosition = position;
            var fur = new Color(0.55f, 0.40f, 0.25f);
            Box(baseMaterial, dog, "Body", new Vector3(0f, 0.4f, 0f), new Vector3(0.3f, 0.3f, 0.7f), fur);
            Box(baseMaterial, dog, "Head", new Vector3(0f, 0.55f, 0.45f), new Vector3(0.22f, 0.22f, 0.28f), fur * 0.9f);
            Box(baseMaterial, dog, "Tail", new Vector3(0f, 0.5f, -0.45f), new Vector3(0.06f, 0.06f, 0.3f), fur * 0.8f);
        }
    }
}
