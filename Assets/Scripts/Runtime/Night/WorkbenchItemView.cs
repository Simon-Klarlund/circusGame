using System.Collections.Generic;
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
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly List<Renderer> m_Views = new List<Renderer>();
        Material m_BaseMaterial;
        MaterialPropertyBlock m_Block;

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

            m_Block ??= new MaterialPropertyBlock();
            for (var i = 0; i < count; i++)
            {
                var item = factory.Workbench[i];
                var view = m_Views[i];
                var size = new Vector3(0.3f, 0.2f, 0.3f);
                var offset = start + i * spacing;
                var position = new Vector3(bounds.center.x, bounds.max.y + size.y * 0.5f, bounds.center.z) +
                               (alongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset));

                view.transform.SetPositionAndRotation(position, Quaternion.identity);
                view.transform.localScale = size;
                m_Block.SetColor(k_BaseColorId, HeldItemView.ColorOf(item));
                view.SetPropertyBlock(m_Block);
            }
        }

        void OnDestroy()
        {
            foreach (var view in m_Views)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            m_Views.Clear();
        }

        void SetVisibleCount(int count)
        {
            while (m_Views.Count < count)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = $"Workbench item {m_Views.Count}";

                // Visual only: looking at an item must still hit the bench behind it, so the collider goes.
                Destroy(box.GetComponent<Collider>());
                var view = box.GetComponent<Renderer>();
                if (m_BaseMaterial != null)
                {
                    view.sharedMaterial = m_BaseMaterial;
                }

                m_Views.Add(view);
            }

            for (var i = 0; i < m_Views.Count; i++)
            {
                if (m_Views[i] != null)
                {
                    m_Views[i].gameObject.SetActive(i < count);
                }
            }
        }
    }
}
