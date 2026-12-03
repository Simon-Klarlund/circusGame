using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Grey-box truck built in code: chassis, cab, an open bed with low sides, and four wheels. The solid parts keep
    /// their box colliders so players can't walk through it. Also creates the seat anchors riders are pinned to.
    /// </summary>
    sealed class TruckBody : IDisposable
    {
        static readonly Color k_Paint = new Color(0.62f, 0.38f, 0.22f);
        static readonly Color k_FreshPaint = new Color(0.72f, 0.20f, 0.16f);
        static readonly Color k_Chassis = new Color(0.30f, 0.30f, 0.32f);
        static readonly Color k_Tyre = new Color(0.12f, 0.12f, 0.13f);
        static readonly Color k_Window = new Color(0.55f, 0.70f, 0.75f);
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly List<Material> m_Materials = new List<Material>();
        readonly Material m_Paint;
        readonly GameObject m_LevelTwoParts;
        int m_Level = 1;
        bool m_HasOverride;
        Color m_Override;

        public TruckBody(Transform root, Material baseMaterial)
        {
            var paint = CreateMaterial(baseMaterial, k_Paint, "TruckPaint");
            m_Paint = paint;
            var chassis = CreateMaterial(baseMaterial, k_Chassis, "TruckChassis");
            var tyre = CreateMaterial(baseMaterial, k_Tyre, "TruckTyre");
            var window = CreateMaterial(baseMaterial, k_Window, "TruckWindow");

            var body = new GameObject("Body").transform;
            body.SetParent(root, false);

            Box(body, "Chassis", new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.5f, 8.4f), chassis, true);
            // The cab collides as one solid block, but is drawn as a hollow shell: the driver's eyes are inside it, and
            // the old solid box plus an opaque windscreen filled the whole view while driving (first playtest).
            ColliderOnly(body, "Cab", new Vector3(0f, 1.6f, 3.1f), new Vector3(2.4f, 1.8f, 2.1f));
            Box(body, "Cab Roof", new Vector3(0f, 2.37f, 3.15f), new Vector3(2.4f, 0.06f, 1.9f), paint, false); // a liner just inside the art model's roof (2.45)
            Box(body, "Cab Back", new Vector3(0f, 1.6f, 2.1f), new Vector3(2.4f, 1.8f, 0.1f), paint, false);
            Box(body, "Cab Door Left", new Vector3(-1.15f, 1.1f, 3.1f), new Vector3(0.1f, 0.8f, 2.1f), paint, false);
            Box(body, "Cab Door Right", new Vector3(1.15f, 1.1f, 3.1f), new Vector3(0.1f, 0.8f, 2.1f), paint, false);
            Box(body, "Cab Front", new Vector3(0f, 1.1f, 4.1f), new Vector3(2.4f, 0.8f, 0.1f), paint, false);
            Box(body, "Pillar Front Left", new Vector3(-1.1f, 1.94f, 4.05f), new Vector3(0.1f, 0.88f, 0.1f), paint, false);
            Box(body, "Pillar Front Right", new Vector3(1.1f, 1.94f, 4.05f), new Vector3(0.1f, 0.88f, 0.1f), paint, false);
            Box(body, "Windscreen Frame", new Vector3(0f, 2.31f, 4.05f), new Vector3(2.3f, 0.06f, 0.1f), window, false);
            Box(body, "Dashboard", new Vector3(0f, 1.45f, 3.85f), new Vector3(2.2f, 0.15f, 0.45f), chassis, false);
            BuildCabInterior(body, chassis, tyre, window);
            Box(body, "Bed", new Vector3(0f, 0.8f, -1.2f), new Vector3(2.4f, 0.2f, 5.6f), paint, true);
            Box(body, "Side Left", new Vector3(-1.15f, 1.2f, -1.2f), new Vector3(0.1f, 0.6f, 5.6f), paint, true);
            Box(body, "Side Right", new Vector3(1.15f, 1.2f, -1.2f), new Vector3(0.1f, 0.6f, 5.6f), paint, true);
            Tailgate = Box(body, "Tailgate", new Vector3(0f, 1.2f, -3.95f), new Vector3(2.4f, 0.6f, 0.1f), paint, true)
                .GetComponent<Collider>();

            var axle = TruckLayout.Wheelbase * 0.5f;
            Wheel(body, "Wheel Front Left", new Vector3(-1.1f, 0.45f, axle), tyre);
            Wheel(body, "Wheel Front Right", new Vector3(1.1f, 0.45f, axle), tyre);
            Wheel(body, "Wheel Rear Left", new Vector3(-1.1f, 0.45f, -axle), tyre);
            Wheel(body, "Wheel Rear Right", new Vector3(1.1f, 0.45f, -axle), tyre);

            // Level 2 (#76): taller stake sides on the bed, so the bigger truck reads as bigger at a glance. Looks only;
            // the bed's own sides still collide, so seats and exits stay where they are.
            m_LevelTwoParts = new GameObject("Level 2");
            m_LevelTwoParts.transform.SetParent(body, false);
            var stakes = m_LevelTwoParts.transform;
            Box(stakes, "Stake Side Left", new Vector3(-1.15f, 1.85f, -1.2f), new Vector3(0.08f, 0.7f, 5.6f), paint, false);
            Box(stakes, "Stake Side Right", new Vector3(1.15f, 1.85f, -1.2f), new Vector3(0.08f, 0.7f, 5.6f), paint, false);
            Box(stakes, "Stake Front", new Vector3(0f, 1.85f, 1.55f), new Vector3(2.4f, 0.7f, 0.08f), paint, false);
            m_LevelTwoParts.SetActive(false);

            Seats = new Transform[TruckLayout.SeatCount];
            for (var seat = 0; seat < Seats.Length; seat++)
            {
                var anchor = new GameObject(seat == TruckSeats.DriverSeat ? "Seat Driver" : $"Seat Bed {seat}").transform;
                anchor.SetParent(root, false);
                anchor.localPosition = TruckLayout.SeatPosition(seat);
                anchor.localRotation = Quaternion.identity;
                Seats[seat] = anchor;
            }
        }

        /// <summary>The tailgate. Looking at it and pressing E loads or unloads the hidden crate (#77).</summary>
        public Collider Tailgate { get; }

        /// <summary>The cab's steering wheel (its own pivot, unit scale): the driver's hands grip it and turn it locally.</summary>
        public Transform SteeringWheel { get; private set; }

        /// <summary>The wheel's rest tilt towards the driver; steering spins it about its own axis on top of this.</summary>
        public static readonly Quaternion SteeringWheelTilt = Quaternion.Euler(-55f, 0f, 0f);

        /// <summary>Seat anchors, indexed like <see cref="TruckSeats"/>. A rider's feet go at the anchor, facing its forward.</summary>
        public Transform[] Seats { get; }

        /// <summary>
        /// Rusty brown at level 1; the level 2 truck gets a fresh coat of red and taller stake sides on the bed (#76).
        /// </summary>
        public void ShowLevel(int level)
        {
            if (m_LevelTwoParts != null)
            {
                m_LevelTwoParts.SetActive(level >= 2);
            }

            if (m_Paint == null)
            {
                return;
            }

            m_Level = level;
            ApplyPaint();
        }

        /// <summary>The colour the body wears now: a bought paint job, else the level's coat. The art model follows it (#450).</summary>
        public Color PaintColor => m_HasOverride ? m_Override : m_Level >= 2 ? k_FreshPaint : k_Paint;

        /// <summary>A bought paint job (#79, TR-1) beats the level's own paint; <paramref name="enabled"/> false goes back to it.</summary>
        public void SetPaintOverride(bool enabled, Color color)
        {
            m_HasOverride = enabled;
            m_Override = color;
            ApplyPaint();
        }

        void ApplyPaint()
        {
            if (m_Paint == null)
            {
                return;
            }

            var color = PaintColor;
            if (m_Paint.HasProperty(k_BaseColorId))
            {
                m_Paint.SetColor(k_BaseColorId, color);
            }
            else
            {
                m_Paint.color = color;
            }
        }

        public void Dispose()
        {
            foreach (var material in m_Materials)
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            m_Materials.Clear();
        }

        Material CreateMaterial(Material baseMaterial, Color color, string name)
        {
            if (baseMaterial == null)
            {
                return null;
            }

            var material = new Material(baseMaterial) { name = $"{name} (instance)" };
            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }

            m_Materials.Add(material);
            return material;
        }

        static GameObject Box(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material, bool solid)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!solid)
            {
                Object.DestroyImmediate(box.GetComponent<Collider>());
            }

            Place(box, parent, name, localPosition, Quaternion.identity, size, material);
            return box;
        }

        static void ColliderOnly(Transform parent, string name, Vector3 localPosition, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(box.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(box.GetComponent<MeshFilter>());
            Place(box, parent, name, localPosition, Quaternion.identity, size, null);
        }

        /// <summary>
        /// What the driver sees from the seat: seats, a wheel low enough to look over, gauges, pedals in the footwell, a gear
        /// stick and a mirror. Looks only; the cab's one collider is the "Cab" block.
        /// </summary>
        void BuildCabInterior(Transform body, Material dark, Material black, Material light)
        {
            Box(body, "Driver Seat", new Vector3(-0.5f, 0.95f, 2.5f), new Vector3(0.7f, 0.5f, 0.6f), dark, false);
            Box(body, "Driver Seat Back", new Vector3(-0.5f, 1.5f, 2.22f), new Vector3(0.7f, 0.7f, 0.12f), dark, false);
            Box(body, "Passenger Seat", new Vector3(0.5f, 0.95f, 2.5f), new Vector3(0.7f, 0.5f, 0.6f), dark, false);
            Box(body, "Passenger Seat Back", new Vector3(0.5f, 1.5f, 2.22f), new Vector3(0.7f, 0.7f, 0.12f), dark, false);

            // The wheel sits below the line of sight: look down to see it, look ahead to see the road.
            SteeringWheel = new GameObject("Steering Wheel").transform;
            SteeringWheel.SetParent(body, false);
            SteeringWheel.localPosition = new Vector3(-0.5f, 1.78f, 3.45f); // #494: 26 degrees below the eyes, so the hands fit in a 16:9 view
            SteeringWheel.localRotation = SteeringWheelTilt;
            for (var i = 0; i < 16; i++) // an open ring, so the pedals show through it
            {
                var angle = i * 22.5f;
                var rotation = Quaternion.Euler(0f, angle, 0f);
                Part(PrimitiveType.Cube, SteeringWheel, "Rim", rotation * new Vector3(0f, 0f, 0.17f), rotation, new Vector3(0.07f, 0.03f, 0.03f), black);
            }

            Part(PrimitiveType.Cylinder, SteeringWheel, "Hub", new Vector3(0f, 0.01f, 0f), Quaternion.identity, new Vector3(0.09f, 0.012f, 0.09f), light);
            Part(PrimitiveType.Cube, SteeringWheel, "Spoke", new Vector3(0f, 0.008f, 0f), Quaternion.identity, new Vector3(0.34f, 0.01f, 0.035f), light);
            Part(PrimitiveType.Cylinder, body, "Steering Column", new Vector3(-0.5f, 1.7f, 3.58f), SteeringWheelTilt, new Vector3(0.05f, 0.12f, 0.05f), dark);

            // Gauges on a small hood behind the wheel, facing the driver.
            Part(PrimitiveType.Cube, body, "Gauge Hood", new Vector3(-0.5f, 1.58f, 3.68f), Quaternion.Euler(-25f, 0f, 0f), new Vector3(0.46f, 0.16f, 0.06f), black);
            foreach (var x in new[] { -0.6f, -0.4f })
            {
                Part(PrimitiveType.Cylinder, body, "Gauge", new Vector3(x, 1.59f, 3.645f), Quaternion.Euler(65f, 0f, 0f), new Vector3(0.11f, 0.005f, 0.11f), light);
            }

            // Clutch, brake and throttle on the art model's cab floor (y 1.09), and a gear stick between the seats.
            for (var i = 0; i < 3; i++)
            {
                Part(PrimitiveType.Cube, body, "Pedal", new Vector3(-0.68f + i * 0.17f, 1.17f, 3.72f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.09f, 0.14f, 0.025f), black);
            }

            Part(PrimitiveType.Cylinder, body, "Gear Stick", new Vector3(0f, 1.3f, 3.2f), Quaternion.Euler(-15f, 0f, 0f), new Vector3(0.03f, 0.28f, 0.03f), black);
            Part(PrimitiveType.Sphere, body, "Gear Knob", new Vector3(0f, 1.57f, 3.27f), Quaternion.identity, Vector3.one * 0.07f, dark);
            Part(PrimitiveType.Cube, body, "Mirror", new Vector3(0f, 2.28f, 3.98f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.28f, 0.08f, 0.03f), black);
        }

        static void Part(PrimitiveType type, Transform parent, string name, Vector3 localPosition, Quaternion localRotation, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            Place(part, parent, name, localPosition, localRotation, scale, material);
        }

        static void Wheel(Transform parent, string name, Vector3 localPosition, Material material)
        {
            // The cylinder primitive stands on end; turn it onto its side. Wheels are only looks: the chassis collides.
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(wheel.GetComponent<Collider>());
            Place(wheel, parent, name, localPosition, Quaternion.Euler(0f, 0f, 90f), new Vector3(0.9f, 0.15f, 0.9f), material);
        }

        static void Place(GameObject go, Transform parent, string name, Vector3 localPosition, Quaternion localRotation, Vector3 scale, Material material)
        {
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = scale;
            if (material != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
    }
}
