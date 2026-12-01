using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Travel
{
    /// <summary>
    /// The grey-box road strips of the road trip (#80): one long straight road out of town and one into the next town,
    /// built in code far away from the Braila yard so the level there is untouched. Every machine builds them, so
    /// the truck's ground probe and bump check work wherever the driver sits. Both roads run along +Z. Low kerb walls
    /// keep the truck on the road; there is no art, only boxes (the real towns come later).
    /// </summary>
    public static class RoadTripLevel
    {
        /// <summary>Where the truck starts on the road out of town. Far from the yard, the police cell and everything else.</summary>
        public static readonly Vector3 LeaveStart = new Vector3(4000f, 0.1f, 4000f);

        /// <summary>Where the truck starts on the road into the next town (300 m to the side of the first road).</summary>
        public static readonly Vector3 ArriveStart = new Vector3(4300f, 0.1f, 4000f);

        /// <summary>Yaw of both roads: straight along +Z.</summary>
        public const float RoadYaw = 0f;

        const float k_RoadWidth = 14f;
        const float k_KerbHeight = 1.4f;
        const float k_Overrun = 120f;
        const float k_MaxSideDistance = 40f;
        const float k_PostSpacing = 60f;

        static readonly Color k_Asphalt = new Color(0.22f, 0.22f, 0.24f);
        static readonly Color k_Grass = new Color(0.30f, 0.38f, 0.22f);
        static readonly Color k_Kerb = new Color(0.55f, 0.52f, 0.46f);
        static readonly Color k_Post = new Color(0.85f, 0.80f, 0.62f);
        static readonly Color k_House = new Color(0.62f, 0.50f, 0.40f);
        static readonly Color k_Gate = new Color(0.86f, 0.30f, 0.20f);

        static GameObject s_Root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Root = null;

        /// <summary>The truck's start position on a road.</summary>
        public static Vector3 StartPosition(bool arriving) => arriving ? ArriveStart : LeaveStart;

        /// <summary>
        /// How far along the road a truck at <paramref name="position"/> has come. False while the truck is not on this
        /// road (still on the way over from the old position), so stale positions never count as progress.
        /// </summary>
        public static bool TryMeasure(bool arriving, Vector3 position, out float meters)
        {
            var start = StartPosition(arriving);
            meters = position.z - start.z;
            return Mathf.Abs(position.x - start.x) <= k_MaxSideDistance && meters > -50f && meters < RoadLength(arriving) + k_Overrun;
        }

        /// <summary>Builds both roads once. Pass the grey-box material (null keeps Unity's default).</summary>
        public static void Build(Material baseMaterial)
        {
            if (s_Root != null)
            {
                return;
            }

            s_Root = new GameObject("Road trip");
            BuildRoad(s_Root.transform, "Road out", LeaveStart, RoadLength(false), baseMaterial, false);
            BuildRoad(s_Root.transform, "Road in", ArriveStart, RoadLength(true), baseMaterial, true);
        }

        static float RoadLength(bool arriving) =>
            (arriving ? RoadTripTuning.ArriveRoadMeters : RoadTripTuning.LeaveRoadMeters) + k_Overrun;

        static void BuildRoad(Transform parent, string name, Vector3 start, float length, Material baseMaterial, bool withTown)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(start.x, 0f, start.z);

            var asphalt = GreyboxShapes.Tinted(baseMaterial, k_Asphalt, "Road asphalt");
            var grass = GreyboxShapes.Tinted(baseMaterial, k_Grass, "Road grass");
            var kerb = GreyboxShapes.Tinted(baseMaterial, k_Kerb, "Road kerb");
            var post = GreyboxShapes.Tinted(baseMaterial, k_Post, "Road post");

            // The start is a little behind the first metre, so the truck has road under it from the first frame.
            var centerZ = length * 0.5f - 40f;
            var runLength = length + 80f;
            GreyboxShapes.Part(PrimitiveType.Cube, "Verge", root, new Vector3(0f, -0.6f, centerZ), new Vector3(400f, 1f, runLength + 80f), grass, keepCollider: true);
            GreyboxShapes.Part(PrimitiveType.Cube, "Asphalt", root, new Vector3(0f, -0.25f, centerZ), new Vector3(k_RoadWidth, 0.5f, runLength), asphalt, keepCollider: true);

            var side = k_RoadWidth * 0.5f + 0.4f;
            GreyboxShapes.Part(PrimitiveType.Cube, "Kerb left", root, new Vector3(-side, k_KerbHeight * 0.5f, centerZ), new Vector3(0.8f, k_KerbHeight, runLength), kerb, keepCollider: true);
            GreyboxShapes.Part(PrimitiveType.Cube, "Kerb right", root, new Vector3(side, k_KerbHeight * 0.5f, centerZ), new Vector3(0.8f, k_KerbHeight, runLength), kerb, keepCollider: true);
            GreyboxShapes.Part(PrimitiveType.Cube, "End wall", root, new Vector3(0f, 2f, length - 40f), new Vector3(k_RoadWidth + 2f, 4f, 1f), kerb, keepCollider: true);
            GreyboxShapes.Part(PrimitiveType.Cube, "Back wall", root, new Vector3(0f, 2f, -42f), new Vector3(k_RoadWidth + 2f, 4f, 1f), kerb, keepCollider: true);

            // Posts along both sides so speed can be felt on an otherwise empty strip.
            for (var z = k_PostSpacing; z < length; z += k_PostSpacing)
            {
                GreyboxShapes.Part(PrimitiveType.Cube, "Post", root, new Vector3(-side - 3f, 1.2f, z), new Vector3(0.3f, 2.4f, 0.3f), post);
                GreyboxShapes.Part(PrimitiveType.Cube, "Post", root, new Vector3(side + 3f, 1.2f, z), new Vector3(0.3f, 2.4f, 0.3f), post);
            }

            if (withTown)
            {
                BuildTownEdge(root, length - k_Overrun, baseMaterial);
            }
        }

        /// <summary>Houses along the last 300 m and a gate banner where the road ends, so the arrival is something to drive towards.</summary>
        static void BuildTownEdge(Transform root, float gateZ, Material baseMaterial)
        {
            var house = GreyboxShapes.Tinted(baseMaterial, k_House, "Town house");
            var gate = GreyboxShapes.Tinted(baseMaterial, k_Gate, "Town gate");

            for (var i = 0; i < 12; i++)
            {
                var z = gateZ - 300f + i * 26f;
                var height = 4f + (i % 3) * 1.5f;
                GreyboxShapes.Part(PrimitiveType.Cube, "House left", root, new Vector3(-16f, height * 0.5f, z), new Vector3(7f, height, 12f), house, keepCollider: true);
                GreyboxShapes.Part(PrimitiveType.Cube, "House right", root, new Vector3(16f, height * 0.5f, z + 9f), new Vector3(7f, height, 12f), house, keepCollider: true);
            }

            GreyboxShapes.Part(PrimitiveType.Cube, "Gate post left", root, new Vector3(-9f, 3.5f, gateZ), new Vector3(1f, 7f, 1f), gate);
            GreyboxShapes.Part(PrimitiveType.Cube, "Gate post right", root, new Vector3(9f, 3.5f, gateZ), new Vector3(1f, 7f, 1f), gate);
            GreyboxShapes.Part(PrimitiveType.Cube, "Gate banner", root, new Vector3(0f, 7f, gateZ), new Vector3(19f, 1.6f, 0.5f), gate);
        }
    }
}
