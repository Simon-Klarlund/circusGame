using CircusGame.Show;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Travel
{
    /// <summary>
    /// The road strips of the road trip (#80). The road out of town is still a closed strip far away from the Braila
    /// yard. The road in (CH-4c, #410, #412) comes north over the fields south of Braila and ends at the gate in the
    /// lot's south fence, so the real town stands ahead the whole drive and nobody is teleported at the end. Every
    /// machine builds them, so the truck's ground probe and bump check work wherever the driver sits. Both roads run
    /// along +Z. Kerb walls keep the truck on the road outside the play area; inside it (CountrysideLevel, the open world) the kerbs are low and there is no field fence.
    /// </summary>
    public static class RoadTripLevel
    {
        /// <summary>Where the truck starts on the road out of town. Far from the yard, the police cell and everything else.</summary>
        public static readonly Vector3 LeaveStart = new Vector3(4000f, 0.1f, 4000f);

        /// <summary>
        /// Where the truck starts on the road into Braila: due south of the lot's gate, placed so the drive's measured
        /// end (<see cref="RoadTripTuning.ArriveRoadMeters"/>) is just short of the field fence.
        /// </summary>
        public static readonly Vector3 ArriveStart = new Vector3(GreyboxLevel.GateX, 0.1f, k_ArriveStopZ - RoadTripTuning.ArriveRoadMeters);

        /// <summary>Yaw of both roads: straight along +Z.</summary>
        public const float RoadYaw = 0f;

        const float k_RoadWidth = 14f;
        const float k_KerbHeight = 1.4f;
        const float k_Overrun = 120f;
        const float k_MaxSideDistance = 40f;
        const float k_PostSpacing = 60f;
        const float k_ArriveStopZ = GreyboxLevel.LaneEndZ - 15f;
        const float k_FieldHalfWidth = 200f;
        const float k_FieldBackZ = -120f;

        static readonly Color k_Asphalt = new Color(0.22f, 0.22f, 0.24f);
        static readonly Color k_Grass = new Color(0.30f, 0.38f, 0.22f);
        static readonly Color k_Kerb = new Color(0.55f, 0.52f, 0.46f);
        static readonly Color k_Post = new Color(0.85f, 0.80f, 0.62f);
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
            BuildRoad(s_Root.transform, "Road in", ArriveStart, GreyboxLevel.SouthFenceZ - ArriveStart.z, baseMaterial, true);
        }

        static float RoadLength(bool arriving) =>
            (arriving ? RoadTripTuning.ArriveRoadMeters : RoadTripTuning.LeaveRoadMeters) + k_Overrun;

        static void BuildRoad(Transform parent, string name, Vector3 start, float length, Material baseMaterial, bool intoBraila)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(start.x, 0f, start.z);

            var asphalt = GreyboxShapes.Tinted(baseMaterial, k_Asphalt, "Road asphalt");
            var grass = GreyboxShapes.Tinted(baseMaterial, k_Grass, "Road grass");
            var kerb = GreyboxShapes.Tinted(baseMaterial, k_Kerb, "Road kerb");
            var post = GreyboxShapes.Tinted(baseMaterial, k_Post, "Road post");

            // The start is a little behind the first metre, so the truck has road under it from the first frame. The road
            // in runs on to the lot's fence (the lane walls take over from the kerbs); its fields stop at the field fence.
            var fieldEnd = intoBraila ? GreyboxLevel.LaneEndZ - start.z : length + 40f;
            var kerbEnd = intoBraila ? fieldEnd : length;
            if (intoBraila)
            {
                // The ground stops at the south channel's far shore and starts again at the island: the causeway between them has only its deck (BrailaWaterLevel).
                Span(root, "Verge (mainland)", 0f, -0.6f, k_FieldBackZ, BrailaWater.CausewayMinZ - start.z, 2f * k_FieldHalfWidth, 1f, grass);
                Span(root, "Verge (island)", 0f, -0.6f, BrailaWater.CausewayMaxZ - start.z, fieldEnd, 2f * k_FieldHalfWidth, 1f, grass);
            }
            else
            {
                Span(root, "Verge", 0f, -0.6f, k_FieldBackZ, fieldEnd, 2f * k_FieldHalfWidth, 1f, grass);
            }

            Span(root, "Asphalt", 0f, -0.21f, -80f, length, k_RoadWidth, 0.5f, asphalt); // top 4 cm above the countryside ground, no z-fighting

            var side = k_RoadWidth * 0.5f + 0.4f;

            // Tall kerbs keep the truck on the road until the causeway ends (the island starts); inside the open world
            // they are low and without colliders, so players cross the road and the truck may leave it.
            var tallEnd = intoBraila ? Mathf.Min(kerbEnd, BrailaWater.CausewayMaxZ - start.z) : kerbEnd;
            Span(root, "Kerb left", -side, k_KerbHeight * 0.5f, -80f, tallEnd, 0.8f, k_KerbHeight, kerb);
            Span(root, "Kerb right", side, k_KerbHeight * 0.5f, -80f, tallEnd, 0.8f, k_KerbHeight, kerb);
            if (intoBraila)
            {
                foreach (var sign in new[] { -1f, 1f })
                {
                    GreyboxShapes.Part(PrimitiveType.Cube, "Kerb (low)", root, new Vector3(sign * side, 0.12f, (tallEnd + kerbEnd) * 0.5f),
                        new Vector3(0.8f, 0.25f, kerbEnd - tallEnd), kerb);
                }
            }

            GreyboxShapes.Part(PrimitiveType.Cube, "Back wall", root, new Vector3(0f, 2f, -42f), new Vector3(k_RoadWidth + 2f, 4f, 1f), kerb, keepCollider: true);
            if (intoBraila)
            {
                Span(root, "Lane ground", 0f, -0.21f, fieldEnd, length, 2f * GreyboxLevel.GateHalfWidth, 0.5f, asphalt); // wall to wall, no gap to fall through
            }
            else
            {
                GreyboxShapes.Part(PrimitiveType.Cube, "End wall", root, new Vector3(0f, 2f, length - 40f), new Vector3(k_RoadWidth + 2f, 4f, 1f), kerb, keepCollider: true);
            }

            // Posts along both sides so speed can be felt on an otherwise empty strip.
            for (var z = k_PostSpacing; z < kerbEnd; z += k_PostSpacing)
            {
                if (intoBraila && BrailaWater.InBridgeBand(start.z + z))
                {
                    continue; // the causeway has its own rail
                }

                GreyboxShapes.Part(PrimitiveType.Cube, "Post", root, new Vector3(-side - 3f, 1.2f, z), new Vector3(0.3f, 2.4f, 0.3f), post);
                GreyboxShapes.Part(PrimitiveType.Cube, "Post", root, new Vector3(side + 3f, 1.2f, z), new Vector3(0.3f, 2.4f, 0.3f), post);
            }

            // Houses, fields, trees, lamp posts, billboards and the AR-6 landmarks along the whole way (AR-9). On the road
            // in they stop short of the field fence; the real town (BrailaBackdrop) takes over from there.
            var sceneryLength = intoBraila ? fieldEnd - 10f : length - k_Overrun;
            RoadsideScenery.Build(root, sceneryLength, baseMaterial, intoBraila, intoBraila ? 7 : 3);
            if (intoBraila)
            {
                HideOverWater(root);
            }

            // Oncoming cars, a tractor, a horse cart and people by the road, so the drive has life (POL-24).
            RoadTraffic.Build(root, sceneryLength, baseMaterial, intoBraila ? 7 : 3);

            if (intoBraila)
            {
                BuildTownEdge(root, fieldEnd - 2f, baseMaterial);
            }
        }

        // The scenery is scattered beside the road all the way; what would stand in the south channel is switched off (it has no colliders).
        static void HideOverWater(Transform root)
        {
            var scenery = root.Find("Roadside scenery");
            if (scenery == null)
            {
                return;
            }

            foreach (var renderer in scenery.GetComponentsInChildren<Renderer>(true))
            {
                var p = renderer.transform.position;
                if (BrailaWater.InBridgeBand(p.z) || (p.z > BrailaWater.CausewayMinZ - 12f && p.z < BrailaWater.CausewayMaxZ + 12f))
                {
                    if (Mathf.Abs(p.x - BrailaTownLayout.RoadInX) > 9f)
                    {
                        renderer.enabled = false;
                    }
                }
            }
        }

        /// <summary>A box along the road (local Z) from <paramref name="fromZ"/> to <paramref name="toZ"/>, with a collider.</summary>
        static void Span(Transform root, string name, float x, float y, float fromZ, float toZ, float width, float height, Material material) =>
            GreyboxShapes.Part(PrimitiveType.Cube, name, root, new Vector3(x, y, (fromZ + toZ) * 0.5f), new Vector3(width, height, toZ - fromZ), material,
                keepCollider: true);

        /// <summary>A gate banner where the road meets the town, so the arrival is something to drive towards.</summary>
        static void BuildTownEdge(Transform root, float gateZ, Material baseMaterial)
        {
            var gate = GreyboxShapes.Tinted(baseMaterial, k_Gate, "Town gate");

            GreyboxShapes.Part(PrimitiveType.Cube, "Gate post left", root, new Vector3(-9f, 3.5f, gateZ), new Vector3(1f, 7f, 1f), gate);
            GreyboxShapes.Part(PrimitiveType.Cube, "Gate post right", root, new Vector3(9f, 3.5f, gateZ), new Vector3(1f, 7f, 1f), gate);
            GreyboxShapes.Part(PrimitiveType.Cube, "Gate banner", root, new Vector3(0f, 7f, gateZ), new Vector3(19f, 1.6f, 0.5f), gate);
        }
    }
}
