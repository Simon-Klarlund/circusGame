using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Paints the edge of the buildable square on the floor while build mode is on, so players can see where the
    /// stage in the show ring ends (SB-10). Local and cosmetic, no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageAreaMarker : MonoBehaviour
    {
        static readonly Color k_Edge = new Color(0.95f, 0.85f, 0.35f);

        StageBuilderTool m_Tool;
        GameObject m_Root;

        public void Initialize(StageBuilderTool tool, StagePalette palette, StageLimits limits)
        {
            m_Tool = tool;
            m_Root = new GameObject("Stage area marker");
            m_Root.transform.position = StageGrid.Origin;

            var size = limits.HalfWidthMeters * 2f;
            var half = limits.HalfWidthMeters;
            var material = palette.Get(k_Edge);
            Strip("Edge N", new Vector3(0f, 0.04f, half), new Vector3(size + 0.1f, 0.01f, 0.1f), material);
            Strip("Edge S", new Vector3(0f, 0.04f, -half), new Vector3(size + 0.1f, 0.01f, 0.1f), material);
            Strip("Edge E", new Vector3(half, 0.04f, 0f), new Vector3(0.1f, 0.01f, size + 0.1f), material);
            Strip("Edge W", new Vector3(-half, 0.04f, 0f), new Vector3(0.1f, 0.01f, size + 0.1f), material);
            m_Root.SetActive(false);
        }

        void Strip(string name, Vector3 localPosition, Vector3 scale, Material material)
        {
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(strip.GetComponent<Collider>());
            strip.name = name;
            strip.transform.SetParent(m_Root.transform, false);
            strip.transform.localPosition = localPosition;
            strip.transform.localScale = scale;
            if (material != null)
            {
                strip.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        void Update()
        {
            if (m_Root != null)
            {
                var show = m_Tool != null && m_Tool.IsActive;
                if (m_Root.activeSelf != show)
                {
                    m_Root.SetActive(show);
                }
            }
        }

        void OnDestroy()
        {
            if (m_Root != null)
            {
                Destroy(m_Root);
            }
        }
    }
}
