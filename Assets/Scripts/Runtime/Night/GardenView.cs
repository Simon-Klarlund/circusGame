using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Draws the plants in the plant boxes and the bundles on the drying rack (#37) as grey-box shapes: a green block
    /// that grows with the stage, and hook blocks that turn from green to brown while drying. Purely visual and local;
    /// it reads the synced factory state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GardenView : MonoBehaviour
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color k_Green = new Color(0.30f, 0.62f, 0.22f);
        static readonly Color k_Brown = new Color(0.45f, 0.30f, 0.16f);
        static readonly Color k_Brittle = new Color(0.30f, 0.20f, 0.12f);
        static readonly Color k_Thirsty = new Color(0.62f, 0.64f, 0.26f);

        readonly Renderer[] m_Plants = new Renderer[GrowTuning.PlantBoxCount];
        readonly Renderer[] m_Hooks = new Renderer[ExpansionTuning.BiggerRackHooks];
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
            m_Block ??= new MaterialPropertyBlock();

            for (var i = 0; i < m_Plants.Length; i++)
            {
                var target = (FactoryTarget)((int)FactoryTarget.PlantBox1 + i);
                var visible = factory != null && factory.PlantBoxes[i].State != PlantState.Empty &&
                              FactoryTargetMarker.TryGet(target, out _);
                if (!visible)
                {
                    SetActive(m_Plants[i], false);
                    continue;
                }

                FactoryTargetMarker.TryGet(target, out var marker);
                var box = factory.PlantBoxes[i];
                m_Plants[i] = Ensure(m_Plants[i], $"Plant {i + 1}");

                // Stage 1 to 3: a small sprout, a bush and a full plant on top of the box.
                var height = 0.25f + box.Stage * 0.3f;
                var width = 0.2f + box.Stage * 0.15f;
                var top = marker.transform.position + Vector3.up * (marker.transform.localScale.y * 0.5f + height * 0.5f);
                m_Plants[i].transform.SetPositionAndRotation(top, Quaternion.identity);
                m_Plants[i].transform.localScale = new Vector3(width, height, width);

                // A plant that was never watered looks dry and yellowish.
                var color = box.Water == WaterCare.None ? Color.Lerp(k_Thirsty, k_Green, 0.3f) : k_Green;
                Paint(m_Plants[i], color);
                SetActive(m_Plants[i], true);
            }

            var hasRack = factory != null && FactoryTargetMarker.TryGet(FactoryTarget.DryingRack, out _);
            for (var i = 0; i < m_Hooks.Length; i++)
            {
                if (!hasRack || factory.Rack.StateOf(i) == HookState.Empty)
                {
                    SetActive(m_Hooks[i], false);
                    continue;
                }

                FactoryTargetMarker.TryGet(FactoryTarget.DryingRack, out var rack);
                m_Hooks[i] = Ensure(m_Hooks[i], $"Hanging leaves {i + 1}");

                // Hang the bundles side by side along the rack's front.
                var rackScale = rack.transform.localScale;
                var spacing = rackScale.x / (factory.Rack.HookCount + 1);
                var x = -rackScale.x * 0.5f + spacing * (i + 1);
                var position = rack.transform.position + new Vector3(x, 0.1f, -rackScale.z * 0.5f - 0.1f);
                m_Hooks[i].transform.SetPositionAndRotation(position, Quaternion.identity);
                m_Hooks[i].transform.localScale = new Vector3(0.2f, 0.5f, 0.12f);

                var state = factory.Rack.StateOf(i);
                var color = state == HookState.Crisp
                    ? k_Brittle
                    : Color.Lerp(k_Green, k_Brown, factory.Rack.PercentOf(i) / 100f);
                Paint(m_Hooks[i], color);
                SetActive(m_Hooks[i], true);
            }
        }

        void OnDestroy()
        {
            DestroyAll(m_Plants);
            DestroyAll(m_Hooks);
        }

        static void DestroyAll(Renderer[] views)
        {
            for (var i = 0; i < views.Length; i++)
            {
                if (views[i] != null)
                {
                    Object.Destroy(views[i].gameObject);
                    views[i] = null;
                }
            }
        }

        Renderer Ensure(Renderer view, string name)
        {
            if (view != null)
            {
                return view;
            }

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;

            // Visual only: looking at a plant must still hit the box behind it, so the collider goes.
            Object.Destroy(box.GetComponent<Collider>());
            var renderer = box.GetComponent<Renderer>();
            if (m_BaseMaterial != null)
            {
                renderer.sharedMaterial = m_BaseMaterial;
            }

            return renderer;
        }

        void Paint(Renderer view, Color color)
        {
            m_Block.SetColor(k_BaseColorId, color);
            view.SetPropertyBlock(m_Block);
        }

        static void SetActive(Renderer view, bool active)
        {
            if (view != null && view.gameObject.activeSelf != active)
            {
                view.gameObject.SetActive(active);
            }
        }
    }
}
