using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Grey-box surroundings for the stage builder test scene: ground, the marked 16 × 16 m stage floor and a few
    /// audience benches. Built in code on every machine, like <c>GreyboxLevel</c>; nothing here is networked.
    /// </summary>
    public static class StageYard
    {
        public static readonly Vector3 SpawnCenter = new Vector3(0f, 0.05f, -10f);
        public static readonly Vector3 OverviewCameraPosition = new Vector3(-14f, 10f, -20f);
        public static readonly Vector3 OverviewCameraTarget = new Vector3(0f, 1f, 0f);

        const float k_GroundSize = 50f;

        static readonly Color k_Ground = new Color(0.50f, 0.49f, 0.46f);
        static readonly Color k_StageFloor = new Color(0.62f, 0.52f, 0.40f);
        static readonly Color k_Edge = new Color(0.80f, 0.30f, 0.26f);
        static readonly Color k_Bench = new Color(0.45f, 0.35f, 0.26f);

        public static GameObject Build(StagePalette palette, StageLimits limits)
        {
            var root = new GameObject("Stage yard");
            Box(root, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(k_GroundSize, 1f, k_GroundSize), palette.Get(k_Ground), true);

            // The stage floor is only paint (no collider), so parts sit exactly at y = 0.
            var size = limits.HalfWidthMeters * 2f;
            var half = limits.HalfWidthMeters;
            Box(root, "Stage floor", new Vector3(0f, 0.005f, 0f), new Vector3(size, 0.01f, size), palette.Get(k_StageFloor), false);
            var edge = palette.Get(k_Edge);
            Box(root, "Edge N", new Vector3(0f, 0.01f, half), new Vector3(size + 0.3f, 0.02f, 0.3f), edge, false);
            Box(root, "Edge S", new Vector3(0f, 0.01f, -half), new Vector3(size + 0.3f, 0.02f, 0.3f), edge, false);
            Box(root, "Edge E", new Vector3(half, 0.01f, 0f), new Vector3(0.3f, 0.02f, size + 0.3f), edge, false);
            Box(root, "Edge W", new Vector3(-half, 0.01f, 0f), new Vector3(0.3f, 0.02f, size + 0.3f), edge, false);

            // Audience benches in front of the stage.
            var bench = palette.Get(k_Bench);
            for (var row = 0; row < 3; row++)
            {
                var z = -half - 6f - row * 1.6f;
                var y = 0.25f + row * 0.3f;
                Box(root, $"Bench {row + 1}", new Vector3(0f, y * 0.5f, z), new Vector3(12f, y, 0.6f), bench, true);
            }

            return root;
        }

        static void Box(GameObject parent, string name, Vector3 position, Vector3 size, Material material, bool collider)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!collider)
            {
                Object.DestroyImmediate(box.GetComponent<Collider>());
            }

            box.name = name;
            box.isStatic = true;
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            if (material != null)
            {
                box.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
    }
}
