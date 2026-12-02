using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// Builds the milestone 1 grey-box yard in code: a fenced lot with crates,
    /// a ramp and stairs to jump around on. The show ring (milestone 2) is added by
    /// CircusGame.Show.ShowArena. It is a stand-in until the real Braila scene is built.
    /// Every client builds the same static geometry locally; nothing here is networked.
    /// </summary>
    public static class GreyboxLevel
    {
        /// <summary>Players spawn in a ring around this point.</summary>
        public static readonly Vector3 SpawnCenter = new Vector3(0f, 0.05f, -6f);

        /// <summary>Where the menu camera looks from before you join.</summary>
        public static readonly Vector3 OverviewCameraPosition = new Vector3(-16f, 11f, -24f);
        public static readonly Vector3 OverviewCameraTarget = new Vector3(0f, 1f, 0f);

        /// <summary>Where the networked truck is parked when a session starts. It's spawned by <c>TruckSpawner</c>, not built here.</summary>
        public static readonly Vector3 TruckPosition = new Vector3(-12f, 0f, -4f);
        public static readonly Quaternion TruckRotation = Quaternion.Euler(0f, 20f, 0f);

        /// <summary>X of the gate in the lot's south fence, where the road in from the fields arrives (CH-4c).</summary>
        public const float GateX = -20f;

        /// <summary>Half the gate's width: wide enough for the road and its kerbs.</summary>
        public const float GateHalfWidth = 8f;

        /// <summary>Z of the lot's south fence.</summary>
        public const float SouthFenceZ = -k_YardSize * 0.5f;

        /// <summary>Z where the fenced lane from the gate meets the field fence and the open road.</summary>
        public const float LaneEndZ = -50f;

        const float k_YardSize = 60f;

        /// <summary>Half the lot's side: the fence is at +-30 m.</summary>
        internal const float YardHalf = k_YardSize * 0.5f;
        const float k_WallHeight = 3f;

        /// <summary>True when <paramref name="position"/> is within <paramref name="margin"/> of the lane from the gate to the fields, so decoration can stay out of it.</summary>
        public static bool InGateLane(Vector3 position, float margin) =>
            Mathf.Abs(position.x - GateX) < GateHalfWidth + margin && position.z < SouthFenceZ + margin && position.z > LaneEndZ - margin;

        internal static readonly Color k_Ground = new Color(0.52f, 0.52f, 0.50f);
        static readonly Color k_Wall = new Color(0.40f, 0.40f, 0.42f);
        static readonly Color k_Prop = new Color(0.72f, 0.72f, 0.70f);
        static readonly Color k_Crate = new Color(0.66f, 0.55f, 0.40f);

        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        public static GameObject Build(Material baseMaterial) => Build(new Palette(baseMaterial));

        internal static GameObject Build(Palette palette)
        {
            var root = new GameObject("Greybox");

            // The town's ground, streets and quay (#405), the open countryside round it, then the lot's fence.
            BrailaTown.Build(root, palette);
            CountrysideLevel.Build(root, palette);
            var half = k_YardSize * 0.5f;
            var wall = palette.Get(k_Wall);
            Box(root, "Wall North", new Vector3(0f, k_WallHeight * 0.5f, half), new Vector3(k_YardSize, k_WallHeight, 1f), wall);
            // The south fence has the gate the road comes in through (CH-4c), with a fenced lane out to the fields.
            var westEnd = GateX - GateHalfWidth;
            var eastEnd = GateX + GateHalfWidth;
            Box(root, "Wall South (west)", new Vector3((-half + westEnd) * 0.5f, k_WallHeight * 0.5f, -half), new Vector3(westEnd + half, k_WallHeight, 1f), wall);
            Box(root, "Wall South (east)", new Vector3((eastEnd + half) * 0.5f, k_WallHeight * 0.5f, -half), new Vector3(half - eastEnd, k_WallHeight, 1f), wall);
            var laneLength = SouthFenceZ - LaneEndZ;
            var laneZ = (SouthFenceZ + LaneEndZ) * 0.5f;
            Box(root, "Wall lane (west)", new Vector3(westEnd, k_WallHeight * 0.5f, laneZ), new Vector3(1f, k_WallHeight, laneLength), wall);
            Box(root, "Wall lane (east)", new Vector3(eastEnd, k_WallHeight * 0.5f, laneZ), new Vector3(1f, k_WallHeight, laneLength), wall);
            // The east fence has the gate to the town (CH-4h): 8 m wide, on the main road.
            var gateSouth = BrailaTownLayout.EastGateZ - BrailaTownLayout.EastGateHalfWidth;
            var gateNorth = BrailaTownLayout.EastGateZ + BrailaTownLayout.EastGateHalfWidth;
            Box(root, "Wall East (south)", new Vector3(half, k_WallHeight * 0.5f, (-half + gateSouth) * 0.5f), new Vector3(1f, k_WallHeight, gateSouth + half), wall);
            Box(root, "Wall East (north)", new Vector3(half, k_WallHeight * 0.5f, (gateNorth + half) * 0.5f), new Vector3(1f, k_WallHeight, half - gateNorth), wall);
            Box(root, "Wall West", new Vector3(-half, k_WallHeight * 0.5f, 0f), new Vector3(1f, k_WallHeight, k_YardSize), wall);

            // The big top and the ring are built by CircusGame.Show.ShowArena (milestone 2).

            // Crates to jump on (1 m cubes, one stacked).
            var crate = palette.Get(k_Crate);
            Box(root, "Crate 1", new Vector3(6f, 0.5f, -10f), Vector3.one, crate);
            Box(root, "Crate 2", new Vector3(7.2f, 0.5f, -10.4f), Vector3.one, crate);
            Box(root, "Crate 3", new Vector3(6.6f, 1.5f, -10.2f), Vector3.one, crate);
            Box(root, "Crate 4", new Vector3(-5f, 0.5f, -12f), Vector3.one, crate);

            // Platform with a ramp on one side and stairs on the other.
            var prop = palette.Get(k_Prop);
            Box(root, "Platform", new Vector3(14f, 0.75f, -6f), new Vector3(4f, 1.5f, 4f), prop);
            var ramp = Box(root, "Ramp", Vector3.zero, new Vector3(2f, 0.2f, 5.4f), prop);
            ramp.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            ramp.transform.localPosition = new Vector3(14f, 0.65f, -10.5f);
            for (var i = 0; i < 5; i++)
            {
                var stepHeight = 0.3f * (i + 1);
                Box(root, $"Step {i + 1}", new Vector3(14f, stepHeight * 0.5f, -3.75f + 0.5f * (4 - i)),
                    new Vector3(2f, stepHeight, 0.5f), prop);
            }

            return root;
        }

        internal static GameObject Box(GameObject parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Place(box, parent, name, localPosition, size, material);
            return box;
        }

        internal static GameObject Cylinder(GameObject parent, string name, Vector3 localPosition, Vector3 scale, Material material)
        {
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            // The primitive comes with a capsule collider, which rounds off wide flat cylinders. Use the mesh instead.
            var capsule = cylinder.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                Object.DestroyImmediate(capsule);
            }

            var meshCollider = cylinder.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = cylinder.GetComponent<MeshFilter>().sharedMesh;

            Place(cylinder, parent, name, localPosition, scale, material);
            return cylinder;
        }

        static void Place(GameObject go, GameObject parent, string name, Vector3 localPosition, Vector3 scale, Material material)
        {
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            if (material != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        /// <summary>One material instance per colour, all made from the grey-box base material.</summary>
        internal sealed class Palette
        {
            readonly Material m_Base;
            readonly System.Collections.Generic.Dictionary<Color, Material> m_Materials =
                new System.Collections.Generic.Dictionary<Color, Material>();

            public Palette(Material baseMaterial)
            {
                m_Base = baseMaterial;
            }

            public Material Get(Color color)
            {
                if (m_Base == null)
                {
                    return null;
                }

                if (!m_Materials.TryGetValue(color, out var material))
                {
                    material = new Material(m_Base) { name = $"Greybox {ColorUtility.ToHtmlStringRGB(color)}" };
                    if (material.HasProperty(k_BaseColorId))
                    {
                        material.SetColor(k_BaseColorId, color);
                    }
                    else
                    {
                        material.color = color;
                    }

                    m_Materials.Add(color, material);
                }

                return material;
            }
        }
    }
}
