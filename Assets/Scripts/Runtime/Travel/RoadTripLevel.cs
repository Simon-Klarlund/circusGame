using CircusGame.Show;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Travel
{
    /// <summary>
    /// The road trip's roads (#80). The road out of town is a closed strip far away from the Braila yard, along +Z, built on
    /// every machine so the truck's ground probe and bump check work wherever the driver sits. The drive in (#496) needs no
    /// road of its own: the truck starts on the old port's square and drives the town's own streets
    /// (<see cref="BrailaTownLayout.ArrivalRoute"/>) west and then north to the lot's south gate.
    /// </summary>
    public static class RoadTripLevel
    {
        /// <summary>Where the truck starts on the road out of town. Far from the yard, the police cell and everything else.</summary>
        public static readonly Vector3 LeaveStart = new Vector3(4000f, 0.1f, 4000f);

        /// <summary>Where the truck starts the drive into Braila: on the old port's square, at the start of the arrival route.</summary>
        public static readonly Vector3 ArriveStart = new Vector3(BrailaTownLayout.ArrivalRoute[0].X, 0.1f, BrailaTownLayout.ArrivalRoute[0].Z);

        /// <summary>Yaw of the road out: straight along +Z.</summary>
        public const float RoadYaw = 0f;

        /// <summary>The truck's yaw at the start of the drive in: west, down the boulevard.</summary>
        public const float ArriveYaw = 270f;

        const float k_RoadWidth = 14f;
        const float k_KerbHeight = 1.4f;
        const float k_Overrun = 120f;
        const float k_MaxSideDistance = 40f;
        const float k_PostSpacing = 60f;
        const float k_FieldHalfWidth = 200f;
        const float k_FieldBackZ = -120f;

        static readonly Color k_Asphalt = new Color(0.22f, 0.22f, 0.24f);
        static readonly Color k_Grass = new Color(0.30f, 0.38f, 0.22f);
        static readonly Color k_Kerb = new Color(0.55f, 0.52f, 0.46f);
        static readonly Color k_Post = new Color(0.85f, 0.80f, 0.62f);

        static GameObject s_Root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Root = null;

        /// <summary>The truck's start position on a road.</summary>
        public static Vector3 StartPosition(bool arriving) => arriving ? ArriveStart : LeaveStart;

        /// <summary>The truck's start yaw on a road.</summary>
        public static float StartYaw(bool arriving) => arriving ? ArriveYaw : RoadYaw;

        /// <summary>
        /// How far along the road a truck at <paramref name="position"/> has come. False while the truck is not on this
        /// road (still on the way over from the old position), so stale positions never count as progress.
        /// </summary>
        public static bool TryMeasure(bool arriving, Vector3 position, out float meters)
        {
            if (arriving)
            {
                return BrailaTownLayout.TryMeasureArrival(position.x, position.z, k_MaxSideDistance, out meters);
            }

            var start = StartPosition(arriving);
            meters = position.z - start.z;
            return Mathf.Abs(position.x - start.x) <= k_MaxSideDistance && meters > -50f && meters < RoadLength(arriving) + k_Overrun;
        }

        /// <summary>Builds the road out once. Pass the grey-box material (null keeps Unity's default).</summary>
        public static void Build(Material baseMaterial)
        {
            if (s_Root != null)
            {
                return;
            }

            s_Root = new GameObject("Road trip");
            BuildRoad(s_Root.transform, "Road out", LeaveStart, RoadLength(false), baseMaterial);
        }

        static float RoadLength(bool arriving) =>
            arriving ? RoadTripTuning.ArriveRoadMeters + k_Overrun : RoadTripTuning.LeaveRoadMeters + k_Overrun;

        static void BuildRoad(Transform parent, string name, Vector3 start, float length, Material baseMaterial)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(start.x, 0f, start.z);

            var asphalt = GreyboxShapes.Tinted(baseMaterial, k_Asphalt, "Road asphalt");
            var grass = GreyboxShapes.Tinted(baseMaterial, k_Grass, "Road grass");
            var kerb = GreyboxShapes.Tinted(baseMaterial, k_Kerb, "Road kerb");
            var post = GreyboxShapes.Tinted(baseMaterial, k_Post, "Road post");

            // The start is a little behind the first metre, so the truck has road under it from the first frame.
            Span(root, "Verge", 0f, -0.6f, k_FieldBackZ, length + 40f, 2f * k_FieldHalfWidth, 1f, grass);
            Span(root, "Asphalt", 0f, -0.21f, -80f, length, k_RoadWidth, 0.5f, asphalt);

            var side = k_RoadWidth * 0.5f + 0.4f;
            Span(root, "Kerb left", -side, k_KerbHeight * 0.5f, -80f, length, 0.8f, k_KerbHeight, kerb);
            Span(root, "Kerb right", side, k_KerbHeight * 0.5f, -80f, length, 0.8f, k_KerbHeight, kerb);
            GreyboxShapes.Part(PrimitiveType.Cube, "Back wall", root, new Vector3(0f, 2f, -42f), new Vector3(k_RoadWidth + 2f, 4f, 1f), kerb, keepCollider: true);
            GreyboxShapes.Part(PrimitiveType.Cube, "End wall", root, new Vector3(0f, 2f, length - 40f), new Vector3(k_RoadWidth + 2f, 4f, 1f), kerb, keepCollider: true);

            // Posts along both sides so speed can be felt on an otherwise empty strip.
            for (var z = k_PostSpacing; z < length; z += k_PostSpacing)
            {
                GreyboxShapes.Part(PrimitiveType.Cube, "Post", root, new Vector3(-side - 3f, 1.2f, z), new Vector3(0.3f, 2.4f, 0.3f), post);
                GreyboxShapes.Part(PrimitiveType.Cube, "Post", root, new Vector3(side + 3f, 1.2f, z), new Vector3(0.3f, 2.4f, 0.3f), post);
            }

            // Houses, fields, trees, lamp posts, billboards and landmarks along the whole way (AR-9), and traffic (POL-24).
            var sceneryLength = length - k_Overrun;
            RoadsideScenery.Build(root, sceneryLength, baseMaterial, false, 3);
            RoadTraffic.Build(root, sceneryLength, baseMaterial, 3);
        }

        /// <summary>A box along the road (local Z) from <paramref name="fromZ"/> to <paramref name="toZ"/>, with a collider.</summary>
        static void Span(Transform root, string name, float x, float y, float fromZ, float toZ, float width, float height, Material material) =>
            GreyboxShapes.Part(PrimitiveType.Cube, name, root, new Vector3(x, y, (fromZ + toZ) * 0.5f), new Vector3(width, height, toZ - fromZ), material,
                keepCollider: true);
    }
}
