using UnityEngine;

namespace CircusGame.Hire
{
    /// <summary>
    /// Draws what Stefan carries into town (LOT-1): a cardboard sign on a stick and a battered suitcase that follow her
    /// while she is on the lot. Stefan herself is the crew view's figure, placed by <see cref="HireNetwork.TryGetStefanSpot"/>.
    /// Grey-box primitives with no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HireView : MonoBehaviour
    {
        Transform m_Root;
        Material m_Material;

        void Update()
        {
            var network = HireNetwork.Current;
            if (network == null || !network.TryGetStefanSpot(out var position, out var yaw) || !network.Hire.StefanVisible)
            {
                if (m_Root != null)
                {
                    m_Root.gameObject.SetActive(false);
                }

                return;
            }

            if (m_Root == null)
            {
                Build();
            }

            m_Root.gameObject.SetActive(true);
            m_Root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            // The sign comes down once she is hired.
            m_Root.Find("Sign").gameObject.SetActive(!network.Hire.IsHired);
        }

        void OnDestroy()
        {
            if (m_Root != null)
            {
                Destroy(m_Root.gameObject);
            }
        }

        void Build()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            m_Material = shader != null ? new Material(shader) : null;
            m_Root = new GameObject("Stefan's belongings").transform;

            var sign = new GameObject("Sign").transform;
            sign.SetParent(m_Root, false);
            Piece(sign, PrimitiveType.Cube, "Stick", new Vector3(0.55f, 1.0f, 0.2f), new Vector3(0.05f, 2f, 0.05f), new Color(0.4f, 0.28f, 0.16f));
            Piece(sign, PrimitiveType.Cube, "Board", new Vector3(0.55f, 1.85f, 0.2f), new Vector3(0.9f, 0.5f, 0.04f), new Color(0.82f, 0.7f, 0.45f));
            Piece(sign, PrimitiveType.Cube, "Scribble", new Vector3(0.55f, 1.85f, 0.17f), new Vector3(0.7f, 0.08f, 0.01f), new Color(0.15f, 0.1f, 0.08f));

            Piece(m_Root, PrimitiveType.Cube, "Suitcase", new Vector3(-0.55f, 0.2f, 0.1f), new Vector3(0.5f, 0.38f, 0.18f), new Color(0.45f, 0.18f, 0.14f));
            Piece(m_Root, PrimitiveType.Cube, "Strap", new Vector3(-0.55f, 0.2f, 0.1f), new Vector3(0.52f, 0.06f, 0.2f), new Color(0.2f, 0.1f, 0.08f));
        }

        void Piece(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
        {
            var piece = GameObject.CreatePrimitive(type);
            piece.name = name;
            Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            var renderer = piece.GetComponent<Renderer>();
            if (m_Material != null)
            {
                renderer.sharedMaterial = m_Material;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
        }
    }
}
