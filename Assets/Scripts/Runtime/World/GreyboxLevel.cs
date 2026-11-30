using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// Builds the milestone 1 grey-box yard in code: a fenced lot with a tent placeholder, the truck, crates,
    /// a ramp and stairs to jump around on. It is a stand-in until the real Braila scene is built.
    /// Every client builds the same static geometry locally; nothing here is networked.
    /// </summary>
    public static class GreyboxLevel
    {
        /// <summary>Players spawn in a ring around this point.</summary>
        public static readonly Vector3 SpawnCenter = new Vector3(0f, 0.05f, -6f);

        /// <summary>Where the menu camera looks from before you join.</summary>
        public static readonly Vector3 OverviewCameraPosition = new Vector3(-16f, 11f, -24f);
        public static readonly Vector3 OverviewCameraTarget = new Vector3(0f, 1f, 0f);

        const float k_YardSize = 60f;
        const float k_WallHeight = 3f;

        static readonly Color k_Ground = new Color(0.52f, 0.52f, 0.50f);
        static readonly Color k_Wall = new Color(0.40f, 0.40f, 0.42f);
        static readonly Color k_Prop = new Color(0.72f, 0.72f, 0.70f);
        static readonly Color k_Tent = new Color(0.78f, 0.36f, 0.30f);
        static readonly Color k_TentStripe = new Color(0.93f, 0.88f, 0.78f);
        static readonly Color k_Truck = new Color(0.62f, 0.38f, 0.22f);
        static readonly Color k_Crate = new Color(0.66f, 0.55f, 0.40f);

        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        public static GameObject Build(Material baseMaterial)
        {
            var root = new GameObject("Greybox");
            var palette = new Palette(baseMaterial);

            // Ground and fence.
            Box(root, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(k_YardSize, 1f, k_YardSize), palette.Get(k_Ground));
            var half = k_YardSize * 0.5f;
            var wall = palette.Get(k_Wall);
            Box(root, "Wall North", new Vector3(0f, k_WallHeight * 0.5f, half), new Vector3(k_YardSize, k_WallHeight, 1f), wall);
            Box(root, "Wall South", new Vector3(0f, k_WallHeight * 0.5f, -half), new Vector3(k_YardSize, k_WallHeight, 1f), wall);
            Box(root, "Wall East", new Vector3(half, k_WallHeight * 0.5f, 0f), new Vector3(1f, k_WallHeight, k_YardSize), wall);
            Box(root, "Wall West", new Vector3(-half, k_WallHeight * 0.5f, 0f), new Vector3(1f, k_WallHeight, k_YardSize), wall);

            // Big top placeholder: a drum with a striped band and a centre pole.
            var tent = new GameObject("Tent (placeholder)");
            tent.transform.SetParent(root.transform, false);
            tent.transform.localPosition = new Vector3(0f, 0f, 12f);
            Cylinder(tent, "Drum", new Vector3(0f, 2f, 0f), new Vector3(14f, 2f, 14f), palette.Get(k_Tent));
            Cylinder(tent, "Stripe", new Vector3(0f, 4.2f, 0f), new Vector3(14.4f, 0.2f, 14.4f), palette.Get(k_TentStripe));
            Cylinder(tent, "Roof", new Vector3(0f, 5f, 0f), new Vector3(10f, 0.6f, 10f), palette.Get(k_Tent));
            Cylinder(tent, "Pole", new Vector3(0f, 7f, 0f), new Vector3(0.4f, 1.6f, 0.4f), palette.Get(k_Prop));

            // The truck: cargo box and cab.
            var truck = new GameObject("Truck (placeholder)");
            truck.transform.SetParent(root.transform, false);
            truck.transform.localPosition = new Vector3(-12f, 0f, -4f);
            truck.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
            Box(truck, "Cargo", new Vector3(0f, 1.6f, -1f), new Vector3(2.5f, 2.6f, 6f), palette.Get(k_Truck));
            Box(truck, "Cab", new Vector3(0f, 1.2f, 3f), new Vector3(2.4f, 1.9f, 2f), palette.Get(k_Truck));
            Box(truck, "Chassis", new Vector3(0f, 0.25f, 0.2f), new Vector3(2.2f, 0.5f, 8.4f), palette.Get(k_Wall));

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

        static GameObject Box(GameObject parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Place(box, parent, name, localPosition, size, material);
            return box;
        }

        static GameObject Cylinder(GameObject parent, string name, Vector3 localPosition, Vector3 scale, Material material)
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
        sealed class Palette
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
