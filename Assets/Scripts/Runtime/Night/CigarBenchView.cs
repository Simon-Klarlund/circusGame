using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Draws what lies on the cigar bench (#46) as a grey-box shape: a flat leaf that rolls up a little with each wrap
    /// turn, then a cigar that darkens in the press until it is ready. Purely visual and local; it reads the synced
    /// factory state. <see cref="ExpansionView"/> hides the bench itself until the crew has bought it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CigarBenchView : MonoBehaviour
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color k_Leaf = new Color(0.52f, 0.38f, 0.20f);
        static readonly Color k_Pressing = new Color(0.42f, 0.27f, 0.14f);
        static readonly Color k_Ready = new Color(0.30f, 0.18f, 0.09f);

        Renderer m_View;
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

            // The marker is only registered while the bench is active, that is once the crew has bought it.
            if (factory == null || factory.Cigars.IsEmpty || !FactoryTargetMarker.TryGet(FactoryTarget.CigarBench, out var bench))
            {
                SetActive(false);
                return;
            }

            var cigars = factory.Cigars;
            m_View = Ensure();
            var benchTransform = bench.transform;
            Vector3 size;
            Color color;
            if (cigars.State == CigarBenchState.Wrapping)
            {
                // A wide flat leaf that gets narrower and thicker as it is rolled up.
                var rolled = cigars.Turns / (float)CigarTuning.WrapTurns;
                size = new Vector3(0.5f, Mathf.Lerp(0.02f, 0.06f, rolled), Mathf.Lerp(0.35f, 0.1f, rolled));
                color = k_Leaf;
            }
            else
            {
                size = new Vector3(0.45f, 0.06f, 0.06f);
                color = cigars.State == CigarBenchState.Ready
                    ? k_Ready
                    : Color.Lerp(k_Leaf, k_Pressing, cigars.PressPercent / 100f);
            }

            var top = benchTransform.position + Vector3.up * (benchTransform.localScale.y * 0.5f + size.y * 0.5f);
            m_View.transform.SetPositionAndRotation(top, benchTransform.rotation);
            m_View.transform.localScale = size;

            m_Block ??= new MaterialPropertyBlock();
            m_Block.SetColor(k_BaseColorId, color);
            m_View.SetPropertyBlock(m_Block);
            SetActive(true);
        }

        void OnDestroy()
        {
            if (m_View != null)
            {
                Destroy(m_View.gameObject);
                m_View = null;
            }
        }

        Renderer Ensure()
        {
            if (m_View != null)
            {
                return m_View;
            }

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Cigar on the bench";

            // Visual only: looking at the cigar must still hit the bench behind it, so the collider goes.
            Destroy(box.GetComponent<Collider>());
            var renderer = box.GetComponent<Renderer>();
            if (m_BaseMaterial != null)
            {
                renderer.sharedMaterial = m_BaseMaterial;
            }

            return renderer;
        }

        void SetActive(bool active)
        {
            if (m_View != null && m_View.gameObject.activeSelf != active)
            {
                m_View.gameObject.SetActive(active);
            }
        }
    }
}
