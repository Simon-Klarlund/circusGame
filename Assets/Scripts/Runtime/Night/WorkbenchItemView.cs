using System.Collections.Generic;
using CircusGame.Art;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Draws what lies on the workbench as small coloured boxes in a row on its top, so putting something down no
    /// longer looks like it vanished (first playtest). Purely visual and local; it reads the synced factory state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkbenchItemView : MonoBehaviour
    {
        sealed class View
        {
            public GameObject Root;
            public NightItem Item;
        }

        readonly List<View> m_Views = new List<View>();
        Material m_BaseMaterial;

        public void Initialize(Material baseMaterial)
        {
            m_BaseMaterial = baseMaterial;
        }

        void LateUpdate()
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            var count = factory != null ? factory.Workbench.Count : 0;

            if (count == 0 || !FactoryTargetMarker.TryGet(FactoryTarget.Workbench, out var bench) ||
                !bench.TryGetComponent<Collider>(out var benchCollider))
            {
                SetVisibleCount(0);
                return;
            }

            SetVisibleCount(count);

            // Lay the items out left to right along the bench's long side, on its top surface.
            var bounds = benchCollider.bounds;
            var alongX = bounds.size.x >= bounds.size.z;
            var length = alongX ? bounds.size.x : bounds.size.z;
            var spacing = length / (BackRoomFactory.WorkbenchCapacity + 1);
            var start = -length * 0.5f + spacing;

            for (var i = 0; i < count; i++)
            {
                var item = factory.Workbench[i];
                var view = m_Views[i];
                var offset = start + i * spacing;

                // The models are built with their middle at the origin, so lift each by about half its height.
                var position = new Vector3(bounds.center.x, bounds.max.y + RestHeight(item.Kind), bounds.center.z) +
                               (alongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset));

                if (!view.Item.Equals(item) || view.Root.transform.childCount == 0)
                {
                    for (var c = view.Root.transform.childCount - 1; c >= 0; c--)
                    {
                        Destroy(view.Root.transform.GetChild(c).gameObject);
                    }

                    ItemModels.Build(item, view.Root.transform, m_BaseMaterial);
                    view.Item = item;
                }

                view.Root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, alongX ? 90f : 0f, 0f));
                view.Root.transform.localScale = Vector3.one * 1.8f;
            }
        }

        void OnDestroy()
        {
            foreach (var view in m_Views)
            {
                if (view.Root != null)
                {
                    Destroy(view.Root);
                }
            }

            m_Views.Clear();
        }

        static float RestHeight(NightItemKind kind)
        {
            switch (kind)
            {
                case NightItemKind.Pack:
                case NightItemKind.Seed:
                    return 0.13f;
                case NightItemKind.Blend:
                    return 0.11f;
                default:
                    return 0.04f;
            }
        }

        void SetVisibleCount(int count)
        {
            while (m_Views.Count < count)
            {
                m_Views.Add(new View { Root = new GameObject($"Workbench item {m_Views.Count}") });
            }

            for (var i = 0; i < m_Views.Count; i++)
            {
                if (m_Views[i].Root != null)
                {
                    m_Views[i].Root.SetActive(i < count);
                }
            }
        }
    }
}
