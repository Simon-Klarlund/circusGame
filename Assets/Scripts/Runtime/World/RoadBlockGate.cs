using CircusGame.Travel;
using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// The road block where the road in leaves the play area (south edge, <see cref="BrailaCountryside.RoadBlockZ"/>): a boom gate
    /// across the gap in the ridges, striped in red and white, with a parked police car and cones beside it. The gate is shut
    /// and solid all game, except while the arrival drive runs: then it swings up so the crew's truck can drive in through it
    /// (<see cref="RoadTripNetwork"/> is the same on every machine, so each one opens its own copy). Grey-box, no art needed.
    /// </summary>
    public sealed class RoadBlockGate : MonoBehaviour
    {
        const float k_OpenAngle = 80f;
        const float k_SwingSpeed = 120f;

        static readonly Color k_Red = new Color(0.78f, 0.18f, 0.14f);
        static readonly Color k_White = new Color(0.90f, 0.88f, 0.84f);
        static readonly Color k_Navy = new Color(0.14f, 0.18f, 0.30f);
        static readonly Color k_Dark = new Color(0.10f, 0.10f, 0.11f);
        static readonly Color k_Orange = new Color(0.90f, 0.45f, 0.12f);
        static readonly Color k_Blue = new Color(0.20f, 0.40f, 0.90f);

        Transform m_Arm;
        float m_Angle;

        internal static void Build(GameObject root, GreyboxLevel.Palette palette)
        {
            var z = BrailaCountryside.RoadBlockZ;
            var hingeX = BrailaCountryside.RoadGapMinX - 0.5f;
            var length = BrailaCountryside.RoadGapMaxX - hingeX;
            var parent = new GameObject("Road block");
            parent.transform.SetParent(root.transform, false);

            // The hinge post and the pivot the arm swings on.
            var post = palette.Get(k_Dark);
            GreyboxLevel.Box(parent, "Road block post west", new Vector3(hingeX - 0.4f, 1.75f, z), new Vector3(0.7f, 3.5f, 0.7f), post);
            GreyboxLevel.Box(parent, "Road block post east", new Vector3(BrailaCountryside.RoadGapMaxX + 0.4f, 1.75f, z), new Vector3(0.7f, 3.5f, 0.7f), post);
            var pivot = new GameObject("Road block arm");
            pivot.transform.SetParent(parent.transform, false);
            pivot.transform.localPosition = new Vector3(hingeX, 0f, z);

            // Two striped bars; one tall collider fills the gap between them so nobody jumps over or ducks under.
            var red = palette.Get(k_Red);
            var white = palette.Get(k_White);
            const float segment = 3f;
            var count = Mathf.CeilToInt(length / segment);
            for (var i = 0; i < count; i++)
            {
                var start = i * segment;
                var size = Mathf.Min(segment, length - start);
                foreach (var height in new[] { 1.0f, 1.9f })
                {
                    var bar = GreyboxLevel.Box(parent, "Road block bar", Vector3.zero, new Vector3(size, 0.25f, 0.2f), i % 2 == 0 ? red : white);
                    Object.DestroyImmediate(bar.GetComponent<Collider>());
                    bar.isStatic = false;
                    bar.transform.SetParent(pivot.transform, false);
                    bar.transform.localPosition = new Vector3(start + size * 0.5f, height, 0f);
                }
            }

            var blocker = new GameObject("Road block collider", typeof(BoxCollider)).transform;
            blocker.SetParent(pivot.transform, false);
            blocker.localPosition = new Vector3(length * 0.5f, 1.2f, 0f);
            blocker.GetComponent<BoxCollider>().size = new Vector3(length, 2.4f, 0.4f);

            BuildPoliceCar(parent, palette, new Vector3(BrailaCountryside.RoadGapMaxX - 1.8f, 0f, z - 5f), 25f);
            var cone = palette.Get(k_Orange);
            for (var i = 0; i < 4; i++)
            {
                GreyboxLevel.Box(parent, "Road block cone", new Vector3(hingeX + 3f + i * 1.6f, 0.35f, z - 3f - i * 0.4f), new Vector3(0.4f, 0.7f, 0.4f), cone);
            }

            var gate = parent.AddComponent<RoadBlockGate>();
            gate.m_Arm = pivot.transform;
        }

        // A box police car: dark body, white doors, a cab, wheels and a blue and red light bar.
        static void BuildPoliceCar(GameObject parent, GreyboxLevel.Palette palette, Vector3 position, float yaw)
        {
            var car = new GameObject("Police car");
            car.transform.SetParent(parent.transform, false);
            car.transform.localPosition = position;
            car.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var navy = palette.Get(k_Navy);
            GreyboxLevel.Box(car, "Police car body", new Vector3(0f, 0.75f, 0f), new Vector3(2f, 0.8f, 4.6f), navy);
            GreyboxLevel.Box(car, "Police car cab", new Vector3(0f, 1.45f, -0.2f), new Vector3(1.8f, 0.7f, 2.4f), navy);
            GreyboxLevel.Box(car, "Police car stripe", new Vector3(0f, 0.8f, 0f), new Vector3(2.05f, 0.25f, 2.2f), palette.Get(k_White));
            var wheel = palette.Get(k_Dark);
            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -1.5f, 1.5f })
                {
                    GreyboxLevel.Box(car, "Police car wheel", new Vector3(x * 0.95f, 0.35f, z), new Vector3(0.3f, 0.7f, 0.7f), wheel);
                }
            }

            GreyboxLevel.Box(car, "Police car light", new Vector3(-0.4f, 1.9f, -0.2f), new Vector3(0.7f, 0.2f, 0.4f), palette.Get(k_Blue));
            GreyboxLevel.Box(car, "Police car light", new Vector3(0.4f, 1.9f, -0.2f), new Vector3(0.7f, 0.2f, 0.4f), palette.Get(k_Red));
        }

        void Update()
        {
            var network = RoadTripNetwork.Current;
            var open = network != null && network.Trip.IsRunning && network.Trip.IsArrival;
            var target = open ? k_OpenAngle : 0f;
            if (Mathf.Approximately(m_Angle, target))
            {
                return;
            }

            m_Angle = Mathf.MoveTowards(m_Angle, target, k_SwingSpeed * Time.deltaTime);
            m_Arm.localRotation = Quaternion.Euler(0f, 0f, m_Angle);
        }
    }
}
