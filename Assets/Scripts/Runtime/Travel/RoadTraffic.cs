using CircusGame.Art;
using CircusGame.Show;
using UnityEngine;
using Random = System.Random;

namespace CircusGame.Travel
{
    /// <summary>
    /// Life on the road into Braila (POL-24): Cerbul cars, vans, a tractor and a horse cart that drive towards the truck in
    /// the oncoming lane, plus people and a dog waiting by the road. Decoration only, with no colliders: the cars and vans are generated
    /// meshes with logos (#450), the rest tinted grey-box primitives; the traffic moves on the clock (<see cref="TrafficVehicle"/>).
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
                    3 => Van(traffic, baseMaterial, k_CarColors[random.Next(k_CarColors.Length)], i),
                    4 => i % 10 == 4 ? Tractor(traffic, baseMaterial) : HorseCart(traffic, baseMaterial),
                    _ => Car(traffic, baseMaterial, k_CarColors[random.Next(k_CarColors.Length)], i),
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

        // Fictional plates, a few of them, so the cars on the road are not all the same.
        static readonly string[] k_Plates = { "BR 21 DAN", "GL 90 MIH", "IF 43 BUC" };

        // The Cerbul saloon and van (#450): generated meshes shared between all cars, the paint in the car's own colour.
        static Transform Car(Transform parent, Material baseMaterial, Color color, int index)
        {
            var car = Group(parent, "Oncoming car");
            var plate = k_Plates[index % k_Plates.Length];
            Vehicle(car, baseMaterial, color, "sedan " + plate, () => CarMeshes.Sedan(plate));
            return car;
        }

        static Transform Van(Transform parent, Material baseMaterial, Color color, int index)
        {
            var van = Group(parent, "Oncoming van");
            var plate = k_Plates[index % k_Plates.Length];
            Vehicle(van, baseMaterial, color, "van " + plate, () => CarMeshes.Van(plate));
            return van;
        }

        static void Vehicle(Transform vehicle, Material baseMaterial, Color color, string key, System.Func<VehicleParts> build)
        {
            if (baseMaterial == null)
            {
                return;
            }

            GeneratedMeshes.AddVehicle(key, vehicle, build, GeneratedMeshes.Shaded(baseMaterial, color, "Traffic paint " + ColorUtility.ToHtmlStringRGB(color)),
                GeneratedMeshes.Shaded(baseMaterial, Color.white, "Vehicle vertex shade"));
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
